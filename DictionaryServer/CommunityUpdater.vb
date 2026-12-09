Imports System
Imports System.IO
Imports System.Net
Imports System.Text

Namespace DictionaryServer

    ''' <summary>
    ''' 社区词库更新器（一期 MVP）：
    '''   1. 从 GitHub raw 读取 version.txt，与本地版本比对；
    '''   2. 发现新版本时下载 dictionary.txt 到临时文件；
    '''   3. 校验 UTF-8 / 6 列 TAB / 非空单词后原子替换；
    '''   4. 用 hosted 文件的版本覆盖本地 version.txt。
    '''
    ''' 【设计约束】
    '''   · 只用 .NET Framework 自带的 HttpWebRequest，无第三方依赖；
    '''   · 默认仓库地址是占位符，检测为占位时直接返回 unconfigured，不发任何网络请求；
    '''   · 任何网络失败都在 8 秒内降级返回 offline，绝不阻塞查词主流程；
    '''   · 下载文件先落临时文件并完整校验，通过后才替换，坏数据不会污染公共词库；
    '''   · 替换后 DataStore 的 EnsurePublicIndex() 会按文件时间戳自动重建内存索引。
    '''
    ''' 【配置项】环境变量
    '''   DICT_REPO_RAW    例如 https://raw.githubusercontent.com/Lik171/my-dict/main/github-repo
    '''   DICT_REPO_ISSUES 例如 https://github.com/Lik171/my-dict/issues/new
    ''' 两个都不设时使用占位地址，功能处于“未配置但安全”状态。
    ''' </summary>
    Public NotInheritable Class CommunityUpdater

        ' 整个检查+下载过程加静态锁，避免多个客户端同时触发重复下载。
        Private Shared ReadOnly UpdateLock As New Object()

        ' 占位符只用于判断「有没有真的配过仓库地址」；默认值直接指向作者仓库，
        ' 避免界面上出现 YOUR_NAME/PersonalDictionary 这种必然 404 的链接。
        Private Const PlaceholderOwner As String = "YOUR_NAME"
        Private Const DefaultOwner As String = "Lik171"
        Private Const DefaultRepo As String = "my-dict"
        Private Const DefaultRawBase As String = "https://raw.githubusercontent.com/" &
                                                 DefaultOwner & "/" & DefaultRepo & "/main/github-repo"
        Private Const DefaultIssuesBase As String = "https://github.com/" &
                                                    DefaultOwner & "/" & DefaultRepo & "/issues/new"
        Private Const TimeoutMs As Integer = 8000

        Private Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)

        Private ReadOnly _dataDir As String
        Private ReadOnly _versionPath As String
        Private ReadOnly _dictPath As String

        ''' <summary>更新检查的结果，映射为协议 UPDATE 行。</summary>
        Public Class UpdateResult
            Public Property Status As String = ""
            Public Property LocalVersion As String = ""
            Public Property RemoteVersion As String = ""
            Public Property Message As String = ""

            Public Function ToProtocolLine() As String
                Return String.Join(ControlChars.Tab.ToString(),
                    "UPDATE", Status, LocalVersion, RemoteVersion, Message)
            End Function
        End Class

        Public Sub New(dataDirectory As String)
            _dataDir = dataDirectory
            _versionPath = Path.Combine(_dataDir, "version.txt")
            _dictPath = Path.Combine(_dataDir, "dictionary.txt")
        End Sub

        ''' <summary>raw 基址：环境变量可覆盖，默认占位。</summary>
        Public Shared Function RawBase() As String
            Dim v As String = Environment.GetEnvironmentVariable("DICT_REPO_RAW")
            If String.IsNullOrWhiteSpace(v) Then Return DefaultRawBase
            Return v.Trim().TrimEnd("/"c)
        End Function

        ''' <summary>投稿链接基址：环境变量可覆盖，默认占位。</summary>
        Public Shared Function IssuesBase() As String
            Dim v As String = Environment.GetEnvironmentVariable("DICT_REPO_ISSUES")
            If String.IsNullOrWhiteSpace(v) Then Return DefaultIssuesBase
            Return v.Trim().TrimEnd("/"c)
        End Function

        ''' <summary>是否已配置真实仓库地址（占位符视为未配置）。</summary>
        Public Shared Function IsConfigured() As Boolean
            Return Not RawBase().Contains(PlaceholderOwner)
        End Function

        ''' <summary>
        ''' 检查并执行更新。返回协议行，永不抛异常到调用方。
        ''' </summary>
        Public Function CheckAndApply() As UpdateResult
            SyncLock UpdateLock
                Dim localVer As String = ReadLocalVersion()
                Dim r As New UpdateResult With {.LocalVersion = localVer}

                If Not IsConfigured() Then
                    r.Status = "unconfigured"
                    r.Message = "仓库地址未配置（当前为占位符），词库保持离线可用"
                    Return r
                End If

                Dim remoteVer As String = ""
                Try
                    remoteVer = FetchText(RawBase() & "/version.txt")
                Catch ex As Exception
                    r.Status = "offline"
                    r.Message = "检查更新失败：" & SafeMessage(ex)
                    Return r
                End Try

                remoteVer = remoteVer.Trim()
                If remoteVer.Length = 0 Then
                    r.Status = "invalid"
                    r.Message = "远端版本号为空，已跳过更新"
                    Return r
                End If
                r.RemoteVersion = remoteVer

                If String.Equals(remoteVer, localVer, StringComparison.Ordinal) Then
                    r.Status = "current"
                    r.Message = "词库已是最新版本 " & localVer
                    Return r
                End If

                Dim body As String = ""
                Try
                    body = FetchText(RawBase() & "/dictionary.txt")
                Catch ex As Exception
                    r.Status = "offline"
                    r.Message = "下载词库失败：" & SafeMessage(ex)
                    Return r
                End Try

                Dim reason As String = ""
                If Not ValidateDictionary(body, reason) Then
                    r.Status = "invalid"
                    r.Message = "远端词库校验失败：" & reason & "；本地词库未改动"
                    Return r
                End If

                Try
                    Dim tmpDict As String = _dictPath & ".update.tmp"
                    File.WriteAllText(tmpDict, body, Utf8NoBom)
                    ' 同盘原子替换；保留 .bak 以便人工回滚。
                    If File.Exists(_dictPath) Then
                        File.Replace(tmpDict, _dictPath, _dictPath & ".bak")
                    Else
                        File.Move(tmpDict, _dictPath)
                    End If
                    File.WriteAllText(_versionPath, remoteVer, Utf8NoBom)
                Catch ex As Exception
                    r.Status = "error"
                    r.Message = "写入词库失败：" & SafeMessage(ex)
                    Return r
                End Try

                r.Status = "updated"
                r.Message = "词库已从 " & localVer & " 更新到 " & remoteVer & "，下次查词自动生效"
                Return r
            End SyncLock
        End Function

        ''' <summary>校验词库文本：非空、无 BOM、每行至少 6 列且单词非空。</summary>
        Public Shared Function ValidateDictionary(text As String, ByRef reason As String) As Boolean
            reason = ""
            If String.IsNullOrEmpty(text) Then
                reason = "内容为空"
                Return False
            End If
            If AscW(text(0)) = &HFEFF Then
                reason = "文件带 BOM，请保存为 UTF-8 无 BOM"
                Return False
            End If

            Dim lines As String() = text.Replace(ControlChars.Cr, "").Split(ControlChars.Lf)
            Dim valid As Integer = 0
            For Each line As String In lines
                If String.IsNullOrWhiteSpace(line) Then Continue For
                Dim parts As String() = line.Split(ControlChars.Tab)
                If parts.Length < 6 Then
                    reason = "存在少于 6 列的行"
                    Return False
                End If
                If String.IsNullOrWhiteSpace(parts(0)) Then
                    reason = "存在空单词的行"
                    Return False
                End If
                valid += 1
            Next

            If valid < 1 Then
                reason = "没有有效词条"
                Return False
            End If
            Return True
        End Function

        Private Function ReadLocalVersion() As String
            Try
                If File.Exists(_versionPath) Then
                    Return File.ReadAllText(_versionPath, Utf8NoBom).Trim()
                End If
            Catch ex As Exception
                Console.WriteLine("[WARN] 读取本地版本号失败: {0}", ex.Message)
            End Try
            Return "0"
        End Function

        ''' <summary>用 Framework 自带 HttpWebRequest 拉取 UTF-8 文本，带超时与 TLS 1.2。</summary>
        Private Shared Function FetchText(url As String) As String
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 Or
                                                   SecurityProtocolType.Tls11 Or
                                                   SecurityProtocolType.Tls
            Dim req As HttpWebRequest = DirectCast(WebRequest.Create(url), HttpWebRequest)
            req.Method = "GET"
            req.Timeout = TimeoutMs
            req.ReadWriteTimeout = TimeoutMs
            req.UserAgent = "PersonalDictionary/1.0 (.NET Framework 4.8)"
            req.Accept = "text/plain, text/*;q=0.9, */*;q=0.1"
            req.Headers.Add("Cache-Control", "no-cache")

            Using resp As HttpWebResponse = DirectCast(req.GetResponse(), HttpWebResponse)
                Using stream As Stream = resp.GetResponseStream()
                    Using reader As New StreamReader(stream, New UTF8Encoding(False), True)
                        Return reader.ReadToEnd()
                    End Using
                End Using
            End Using
        End Function

        Private Shared Function SafeMessage(ex As Exception) As String
            Dim m As String = ex.Message
            If m.Length > 80 Then m = m.Substring(0, 80) & "…"
            Return m.Replace(ControlChars.Tab, " "c).Replace(ControlChars.Lf, " "c)
        End Function

    End Class

End Namespace
