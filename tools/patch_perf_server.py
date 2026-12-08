# -*- coding: utf-8 -*-
"""服务端性能优化补丁（可重复执行前请先确认锚点未被改过）。

三处瓶颈：
1. DataStore.Query 每次 File.ReadAllLines 读 4MB/14085 行并线性扫描 -> 内存索引 O(1)；
2. ListPublicWords 每次全文件读取 + LINQ 排序 -> 复用已排序的内存快照；
3. Server 的 StreamWriter AutoFlush=True，14085 行响应触发 14085 次 socket 写
   -> 改为缓冲写出 + 单次 Flush，并把缓冲区调大。

另外把客户端 StreamReader 缓冲区调大，减少大响应读入时的系统调用次数。
"""
import io
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent


def patch(rel, pairs):
    p = ROOT / rel
    text = io.open(p, encoding="utf-8").read()
    for old, new in pairs:
        if old not in text:
            raise SystemExit("ANCHOR NOT FOUND in %s:\n---\n%s\n---" % (rel, old[:300]))
        text = text.replace(old, new, 1)
    io.open(p, "w", encoding="utf-8", newline="\n").write(text)
    print("patched:", rel)


# ---------------- DataStore.vb ----------------
patch("DictionaryServer/DataStore.vb", [
    # 1) 新增索引字段
    (
        """        ' 统一使用不带 BOM 的 UTF-8，避免首行出现 invisible 字符影响解析。
        Private Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)""",
        """        ' 统一使用不带 BOM 的 UTF-8，避免首行出现 invisible 字符影响解析。
        Private Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)

        ' 公共词库是全局只读数据：启动时一次性载入内存索引，避免每次查词
        ' 都重新读取 4MB 文本文件并做 O(n) 线性扫描。
        ' _publicStamp 记录索引构建时的文件时间戳；外部修改了 dictionary.txt
        ' 会自动触发重建，保证内存中数据与磁盘文件一致。
        Private _publicIndex As Dictionary(Of String, WordEntry) = Nothing
        Private _publicSorted As List(Of WordEntry) = Nothing
        Private _publicStamp As DateTime = DateTime.MinValue""",
    ),
    # 2) 构造函数末尾预热索引
    (
        """            SeedPublicDictionaryIfEmpty()
        End Sub""",
        """            SeedPublicDictionaryIfEmpty()

            ' 预热内存索引：首次查词无需再等待 4MB 文件载入。
            SyncLock _publicLock
                Try
                    EnsurePublicIndex()
                Catch ex As Exception
                    Console.WriteLine("[WARN] 构建公共词库索引失败: {0}", ex.Message)
                End Try
            End SyncLock
        End Sub""",
    ),
    # 3) 插入 EnsurePublicIndex 方法
    (
        """        ' ==================== 查词模块 ====================""",
        """        ''' <summary>
        ''' 确保公共词库内存索引有效（调用方必须已持有 _publicLock）。
        ''' 仅在文件时间戳变化时重建；重建一次约几十毫秒，之后所有查词都是 O(1)。
        ''' </summary>
        Private Sub EnsurePublicIndex()
            Dim stamp As DateTime = DateTime.MinValue
            Try
                stamp = File.GetLastWriteTimeUtc(_publicPath)
            Catch ex As Exception
                ' 文件被占用等异常时沿用旧值，不影响已有索引。
            End Try

            If _publicIndex IsNot Nothing AndAlso stamp = _publicStamp Then Return

            Dim idx As New Dictionary(Of String, WordEntry)(StringComparer.OrdinalIgnoreCase)
            Dim sorted As New List(Of WordEntry)()

            For Each line As String In ReadLines(_publicPath)
                If Not line.Contains(ControlChars.Tab) Then Continue For
                Dim e As WordEntry = WordEntry.Parse(line)
                If String.IsNullOrWhiteSpace(e.Word) Then Continue For
                idx(e.Word) = e
                sorted.Add(e)
            Next

            sorted.Sort(Function(a As WordEntry, b As WordEntry) _
                StringComparer.OrdinalIgnoreCase.Compare(a.Word, b.Word))

            _publicIndex = idx
            _publicSorted = sorted
            _publicStamp = stamp
            Console.WriteLine("[INFO] 公共词库索引已载入：{0} 条词条（查询 O(1)）。", sorted.Count)
        End Sub

        ' ==================== 查词模块 ====================""",
    ),
    # 4) Query 公共库改为索引查找
    (
        """            ' 第一步：检索公共词库（所有用户共享，只读）。
            SyncLock _publicLock
                Try
                    For Each line As String In ReadLines(_publicPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso String.Equals(parts(0), word, StringComparison.OrdinalIgnoreCase) Then
                            result.Found = True
                            result.Entry = WordEntry.Parse(line)
                            result.Entry.Word = word
                            result.Source = "public"
                            Return result
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 查询公共词库失败: {0}", ex.Message)
                End Try
            End SyncLock""",
        """            ' 第一步：检索公共词库内存索引（所有用户共享，只读，O(1)）。
            SyncLock _publicLock
                Try
                    EnsurePublicIndex()
                    Dim e As WordEntry = Nothing
                    If _publicIndex IsNot Nothing AndAlso _publicIndex.TryGetValue(word, e) Then
                        result.Found = True
                        result.Entry = e
                        result.Source = "public"
                        Return result
                    End If
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 查询公共词库失败: {0}", ex.Message)
                End Try
            End SyncLock""",
    ),
    # 5) ListPublicWords 走内存快照
    (
        """        Public Function ListPublicWords() As List(Of WordEntry)
            Dim result As New List(Of WordEntry)()

            SyncLock _publicLock
                Try
                    For Each line As String In ReadLines(_publicPath)
                        If line.Contains(ControlChars.Tab) Then
                            result.Add(WordEntry.Parse(line))
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 列出公共词库失败: {0}", ex.Message)
                End Try
            End SyncLock

            Return result.OrderBy(Function(e) e.Word, StringComparer.OrdinalIgnoreCase).ToList()
        End Function""",
        """        Public Function ListPublicWords() As List(Of WordEntry)
            ' 公共词库只读且已在内存中排好序，直接返回副本，
            ' 不再重复读 4MB 文件 + LINQ 排序。
            SyncLock _publicLock
                Try
                    EnsurePublicIndex()
                    If _publicSorted IsNot Nothing Then
                        Return New List(Of WordEntry)(_publicSorted)
                    End If
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 列出公共词库失败: {0}", ex.Message)
                End Try
            End SyncLock

            Return New List(Of WordEntry)()
        End Function""",
    ),
])


# ---------------- Server.vb ----------------
patch("DictionaryServer/Server.vb", [
    (
        """                    Using reader As New StreamReader(stream, Utf8NoBom, False, 1024, True)
                        Using writer As New StreamWriter(stream, Utf8NoBom, 1024, True) With {.AutoFlush = True, .NewLine = vbLf}
                            Dim requestLine As String = reader.ReadLine()
                            If Not String.IsNullOrWhiteSpace(requestLine) Then
                                Console.WriteLine("[REQ ] {0} -> {1}", remote, Truncate(requestLine, 80))
                                Dim responses As List(Of String) = _handler.Handle(requestLine)
                                For Each line As String In responses
                                    writer.WriteLine(line)
                                Next
                            End If
                        End Using
                    End Using""",
        """                    Using reader As New StreamReader(stream, Utf8NoBom, False, 16384, True)
                        ' AutoFlush 必须为 False：LISTPUBLIC 有 14085 行，
                        ' 逐行刷新会产生 14085 次 socket 写入，是词库页卡顿的主因之一。
                        Using writer As New StreamWriter(stream, Utf8NoBom, 16384, True) With {.AutoFlush = False, .NewLine = vbLf}
                            Dim requestLine As String = reader.ReadLine()
                            If Not String.IsNullOrWhiteSpace(requestLine) Then
                                Console.WriteLine("[REQ ] {0} -> {1}", remote, Truncate(requestLine, 80))
                                Dim responses As List(Of String) = _handler.Handle(requestLine)
                                For Each line As String In responses
                                    writer.WriteLine(line)
                                Next
                                writer.Flush()   ' 全部行写完后一次性刷出
                            End If
                        End Using
                    End Using""",
    ),
])


# ---------------- TcpHelper.vb ----------------
patch("DictionaryClient/TcpHelper.vb", [
    (
        """                    Using writer As New StreamWriter(stream, utf8, 1024, True) With {.AutoFlush = True, .NewLine = vbLf}""",
        """                    Using writer As New StreamWriter(stream, utf8, 4096, True) With {.AutoFlush = True, .NewLine = vbLf}""",
    ),
    (
        """                    Using reader As New StreamReader(stream, utf8, False, 1024, True)""",
        """                    Using reader As New StreamReader(stream, utf8, False, 16384, True)""",
    ),
])

print("ALL SERVER PERF PATCHES APPLIED")
