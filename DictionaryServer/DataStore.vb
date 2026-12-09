Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text

Namespace DictionaryServer

    ''' <summary>
    ''' 【词条实体】
    '''
    ''' 当前交付为纯英汉互译版本：界面与协议只暴露 Chinese / English 两个字段。
    ''' 内部仍用 Meanings（语言码 -&gt; 释义文本）字典存储，原因是：
    '''   · 历史数据文件可能存在第 7 列扩展语言包，需要能兼容读取而不解析失败；
    '''   · 反向索引可统一遍历释义，不必为中文单独写一套分支。
    ''' Chinese / English 是映射到 Meanings("zh") / ("en") 的兼容属性，
    ''' 对外序列化的 FOUND / WORD 行只包含英汉字段。
    ''' </summary>
    Public Class WordEntry

        ''' <summary>扩展语言包的分隔符：‖ (U+2016)，不会与释义正文冲突。</summary>
        Public Const LangSep As Char = ChrW(&H2016)

        Public Property Word As String = ""
        Public Property Phonetic As String = ""
        Public Property Meanings As Dictionary(Of String, String) =
            New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Public Property Phrases As String = ""
        Public Property Example As String = ""

        ''' <summary>兼容属性：中文释义（语言码 zh）。</summary>
        Public Property Chinese As String
            Get
                Dim s As String = ""
                If Meanings.TryGetValue("zh", s) Then Return s
                Return ""
            End Get
            Set(value As String)
                Meanings("zh") = If(value, "")
            End Set
        End Property

        ''' <summary>兼容属性：英文释义（语言码 en）。</summary>
        Public Property English As String
            Get
                Dim s As String = ""
                If Meanings.TryGetValue("en", s) Then Return s
                Return ""
            End Get
            Set(value As String)
                Meanings("en") = If(value, "")
            End Set
        End Property

        ''' <summary>把 Meanings 编码成可放进单个 TAB 字段的字符串。</summary>
        Public Function EncodeMeanings() As String
            Dim sb As New StringBuilder()
            For Each code As String In Meanings.Keys.OrderBy(Function(c) c, StringComparer.OrdinalIgnoreCase)
                Dim text As String = If(Meanings(code), "").Trim()
                If text.Length = 0 OrElse text = "-" Then Continue For
                If sb.Length > 0 Then sb.Append(LangSep)
                sb.Append(code).Append("="c).Append(text)
            Next
            Return sb.ToString()
        End Function

        ''' <summary>只编码 zh/en 之外的扩展语言（写入数据文件第 7 列，避免与第 3/4 列重复）。</summary>
        Public Function EncodeExtraMeanings() As String
            Dim sb As New StringBuilder()
            For Each code As String In Meanings.Keys.OrderBy(Function(c) c, StringComparer.OrdinalIgnoreCase)
                If code.Equals("zh", StringComparison.OrdinalIgnoreCase) OrElse
                   code.Equals("en", StringComparison.OrdinalIgnoreCase) Then Continue For
                Dim text As String = If(Meanings(code), "").Trim()
                If text.Length = 0 OrElse text = "-" Then Continue For
                If sb.Length > 0 Then sb.Append(LangSep)
                sb.Append(code).Append("="c).Append(text)
            Next
            Return sb.ToString()
        End Function

        ''' <summary>把一段扩展语言包合并进 Meanings。</summary>
        Public Sub MergeEncodedMeanings(encoded As String)
            If String.IsNullOrWhiteSpace(encoded) Then Return
            For Each seg As String In encoded.Split(LangSep)
                Dim i As Integer = seg.IndexOf("="c)
                If i <= 0 Then Continue For
                Dim code As String = seg.Substring(0, i).Trim()
                Dim text As String = seg.Substring(i + 1).Trim()
                If code.Length > 0 AndAlso text.Length > 0 AndAlso text <> "-" Then
                    Meanings(code) = text
                End If
            Next
        End Sub

        ''' <summary>
        ''' 解析一行 TAB 记录。兼容三种历史格式：
        '''   2 列        ：单词 / 释义（视作 zh）
        '''   6 列（v1）  ：单词 / 音标 / zh / en / 搭配 / 例句
        '''   7 列（v2）  ：以上 + 扩展语言包
        ''' </summary>
        Public Shared Function Parse(line As String) As WordEntry
            Dim parts As String() = line.Split(ControlChars.Tab)
            Dim e As New WordEntry()
            If parts.Length > 0 Then e.Word = parts(0)

            If parts.Length = 2 Then
                e.Chinese = parts(1)
            ElseIf parts.Length >= 3 Then
                e.Phonetic = parts(1)
                e.Chinese = parts(2)
                If parts.Length > 3 Then e.English = parts(3)
                If parts.Length > 4 Then e.Phrases = parts(4)
                If parts.Length > 5 Then e.Example = parts(5)
                If parts.Length > 6 Then e.MergeEncodedMeanings(parts(6))
            End If
            Return e
        End Function

        ''' <summary>序列化为 7 列 TAB 记录（无扩展语言时第 7 列为空，仍兼容 v1）。</summary>
        Public Function ToLine() As String
            Return String.Join(ControlChars.Tab.ToString(),
                Word, Phonetic, Chinese, English, Phrases, Example, EncodeExtraMeanings())
        End Function

        ''' <summary>取第一条非空释义，用作日志/候选列表里的「释义速览」。</summary>
        Public Function Brief(Optional maxLen As Integer = 80) As String
            For Each code As String In New String() {"zh", "en"}
                Dim s As String = ""
                If Meanings.TryGetValue(code, s) AndAlso Not String.IsNullOrWhiteSpace(s) AndAlso s <> "-" Then
                    s = s.Replace(" / ", "；").Trim()
                    If s.Length > maxLen Then s = s.Substring(0, maxLen) & "…"
                    Return s
                End If
            Next
            For Each kv As KeyValuePair(Of String, String) In Meanings
                If Not String.IsNullOrWhiteSpace(kv.Value) AndAlso kv.Value <> "-" Then
                    Dim s As String = kv.Value.Replace(" / ", "；").Trim()
                    If s.Length > maxLen Then s = s.Substring(0, maxLen) & "…"
                    Return s
                End If
            Next
            Return ""
        End Function
    End Class

    ''' <summary>查词结果实体：是否找到、词条详情、来源（public / personal）。</summary>
    Public Class QueryResult
        Public Property Found As Boolean = False
        Public Property Entry As WordEntry = Nothing
        Public Property Source As String = ""

        ' 兼容旧代码对 Definition 的读取（返回中文释义）。
        Public Property Definition As String
            Get
                Return If(Entry IsNot Nothing, Entry.Chinese, "")
            End Get
            Set(value As String)
                If Entry Is Nothing Then Entry = New WordEntry()
                Entry.Chinese = value
            End Set
        End Property
    End Class

    ''' <summary>词条/日志实体：兼顾词库条目（单词+释义）与日志记录（次数+日期）。</summary>
    Public Class LogEntry
        Public Property Word As String = ""
        Public Property Definition As String = ""
        Public Property Phonetic As String = ""
        Public Property Count As Integer = 0
        Public Property LastDate As String = ""
    End Class

    ''' <summary>生词本条目：个人词条 + 复习进度（艾宾浩斯盒子）。</summary>
    Public Class StudyEntry
        Public Property Word As String = ""
        Public Property Phonetic As String = ""
        Public Property Chinese As String = ""
        Public Property Box As Integer = 0
        Public Property DueDate As String = ""
        Public Property Mastery As Integer = 0
        Public Property Correct As Integer = 0
        Public Property Wrong As Integer = 0
        Public Property LastReview As String = ""

        ''' <summary>把掌握度转成 0~5 颗星字符串。</summary>
        Public Function Stars() As String
            Dim n As Integer = Math.Max(0, Math.Min(5, Mastery))
            Return New String("★"c, n) & New String("☆"c, 5 - n)
        End Function
    End Class

    ''' <summary>学习统计汇总：查询总量、独立词数、个人词数、今日查询量与高频词。</summary>
    Public Class StatsSummary
        Public Property TotalQueries As Integer = 0
        Public Property UniqueWords As Integer = 0
        Public Property PersonalWords As Integer = 0
        Public Property TodayQueries As Integer = 0
        Public Property TopWords As New List(Of LogEntry)()
    End Class

    ''' <summary>备考词条：四六级/考研标签、CEFR 等级、真题来源与真题例句。</summary>
    Public Class ExamInfo
        Public Property Word As String = ""
        Public Property Tags As String = ""
        Public Property Cefr As String = ""
        Public Property Source As String = ""
        Public Property ExampleEn As String = ""
        Public Property ExampleZh As String = ""
        Public Property Chinese As String = ""

        Public Function HasTag(tag As String) As Boolean
            If String.IsNullOrEmpty(Tags) Then Return False
            For Each t As String In Tags.Split(","c)
                If String.Equals(t.Trim(), tag, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function
    End Class

    ''' <summary>反向查词命中项：词条 + 命中的语言码 + 匹配的文本。</summary>
    Public Class ReverseHit
        Public Property Entry As WordEntry = Nothing
        Public Property Lang As String = ""
        Public Property Matched As String = ""
    End Class

    ''' <summary>
    ''' 数据存储层：四个制表符分隔的纯文本文件是系统唯一的物理数据模型。
    ''' 每个文件使用独立的 SyncLock 对象，保证多线程并发读写时的数据一致性。
    ''' </summary>
    Public Class DataStore

        Private ReadOnly _dataDir As String
        Private ReadOnly _usersPath As String
        Private ReadOnly _publicPath As String
        Private ReadOnly _personalPath As String
        Private ReadOnly _logsPath As String
        Private ReadOnly _feedbackPath As String
        ' 作者账号：只有这个账号能读留言，避免普通用户看到别人发的内容
        Private ReadOnly _authorPath As String

        ' 每个文件一把锁，减小锁粒度，提高并发性能。
        Private ReadOnly _usersLock As New Object()
        Private ReadOnly _publicLock As New Object()
        Private ReadOnly _personalLock As New Object()
        Private ReadOnly _logsLock As New Object()
        Private ReadOnly _feedbackLock As New Object()
        Private ReadOnly _authorLock As New Object()

        ' 统一使用不带 BOM 的 UTF-8，避免首行出现 invisible 字符影响解析。
        Private Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)

        ' 公共词库是全局只读数据：启动时一次性载入内存索引，避免每次查词
        ' 都重新读取 4MB 文本文件并做 O(n) 线性扫描。
        ' _publicStamp 记录索引构建时的文件时间戳；外部修改了 dictionary.txt
        ' 会自动触发重建，保证内存中数据与磁盘文件一致。
        Private _publicIndex As Dictionary(Of String, WordEntry) = Nothing
        Private _publicSorted As List(Of WordEntry) = Nothing
        Private _publicStamp As DateTime = DateTime.MinValue

        ' 汉译英反向索引：归一化后的中文释义片段 -> 命中的词条列表。
        ' 英译汉按词头查 _publicIndex，汉译英查 _reverseIndex。
        Private _reverseIndex As Dictionary(Of String, List(Of WordEntry)) = Nothing

        ' 备考索引（只读程序资源，不属于四个用户数据文件）：词 -> 四六级/考研标签与真题例句。
        Private _examIndex As Dictionary(Of String, ExamInfo) = Nothing
        Private _examList As List(Of ExamInfo) = Nothing
        Private ReadOnly _examPath As String

        ' 历史兼容：旧数据文件首行可能有 #LANGS 声明，读取后忽略即可。
        Private _languageDecl As Dictionary(Of String, String) = Nothing
        Private _languageOrder As New List(Of String)()

        ''' <summary>数据目录（只读），供社区更新器等组件定位 version.txt / dictionary.txt。</summary>
        Public ReadOnly Property DataDirectory As String
            Get
                Return _dataDir
            End Get
        End Property

        ''' <summary>
        ''' 构造函数：接收数据目录，并确保四个数据文件存在（不存在则创建空文件）。
        ''' </summary>
        Public Sub New(dataDirectory As String)
            _dataDir = dataDirectory
            Directory.CreateDirectory(_dataDir)

            _usersPath = Path.Combine(_dataDir, "users.txt")
            _publicPath = Path.Combine(_dataDir, "dictionary.txt")
            _personalPath = Path.Combine(_dataDir, "personal_dict.txt")
            _logsPath = Path.Combine(_dataDir, "logs.txt")
            _examPath = Path.Combine(_dataDir, "exam_index.txt")
            _feedbackPath = Path.Combine(_dataDir, "feedback.txt")
            _authorPath = Path.Combine(_dataDir, "author.txt")

            EnsureFile(_usersPath)
            EnsureFile(_publicPath)
            EnsureFile(_personalPath)
            EnsureFile(_logsPath)

            ' 账号安全网：users.txt 是运行期数据，可能被误删/回滚。
            ' 启动时先与 users.txt.bak 合并，把备份里有、当前没有的账号补回来。
            MergeUsersBackup()

            ' 全空时写入内置演示账号，保证零配置也能登录。
            SeedUsersIfEmpty()

            ' 零配置可演示：公共词库为空时自动写入内置示例词条，
            ' 用户无需手动复制任何文件即可完成查词/录入/日志全流程演示。
            SeedPublicDictionaryIfEmpty()

            ' 预热内存索引：首次查词无需再等待 4MB 文件载入。
            SyncLock _publicLock
                Try
                    EnsurePublicIndex()
                Catch ex As Exception
                    Console.WriteLine("[WARN] 构建公共词库索引失败: {0}", ex.Message)
                End Try
            End SyncLock

            LoadExamIndex()
        End Sub

        ''' <summary>载入备考索引；文件不存在时功能自动降级为空，不影响查词主流程。</summary>
        Private Sub LoadExamIndex()
            _examIndex = New Dictionary(Of String, ExamInfo)(StringComparer.OrdinalIgnoreCase)
            _examList = New List(Of ExamInfo)()
            If Not File.Exists(_examPath) Then Return

            Try
                For Each raw As String In File.ReadAllLines(_examPath, Utf8NoBom)
                    If String.IsNullOrWhiteSpace(raw) Then Continue For
                    Dim p As String() = raw.Split(ControlChars.Tab)
                    If p.Length < 6 Then Continue For

                    Dim e As New ExamInfo With {
                        .Word = p(0).Trim(),
                        .Tags = p(1).Trim(),
                        .Cefr = p(2).Trim(),
                        .Source = p(3).Trim(),
                        .ExampleEn = p(4).Trim(),
                        .ExampleZh = p(5).Trim()
                    }
                    If e.Word.Length = 0 Then Continue For
                    If Not _examIndex.ContainsKey(e.Word) Then _examIndex(e.Word) = e
                    _examList.Add(e)
                Next
            Catch ex As Exception
                Console.WriteLine("[WARN] 载入备考索引失败: {0}", ex.Message)
            End Try
        End Sub

        Private Sub SeedPublicDictionaryIfEmpty()
            Try
                If File.ReadAllLines(_publicPath, Utf8NoBom).Length > 0 Then
                    Return
                End If

                ' 内置示例词条固定为英汉 6 列，零配置即可演示全流程。
                Dim sep As String = ControlChars.Tab
                Dim seed As String() = New String() {
                    "apple" & sep & "ˈæpl" & sep & "n. 苹果" & sep &
                        "n. a round fruit with crisp flesh" & sep & "-" & sep & "-",
                    "book" & ControlChars.Tab & "书；书籍；预订",
                    "computer" & ControlChars.Tab & "计算机；电脑",
                    "dictionary" & ControlChars.Tab & "词典；字典",
                    "hello" & ControlChars.Tab & "你好；用于打招呼",
                    "world" & ControlChars.Tab & "世界；地球；领域",
                    "love" & ControlChars.Tab & "爱；喜爱；热爱",
                    "friend" & ControlChars.Tab & "朋友；友人",
                    "teacher" & ControlChars.Tab & "教师；老师",
                    "student" & ControlChars.Tab & "学生；学习者",
                    "water" & ControlChars.Tab & "水；浇水",
                    "fire" & ControlChars.Tab & "火；火灾；射击",
                    "happy" & ControlChars.Tab & "快乐的；幸福的",
                    "sad" & ControlChars.Tab & "悲伤的；难过的",
                    "quick" & ControlChars.Tab & "快速的；迅速的",
                    "slow" & ControlChars.Tab & "慢的；缓慢的",
                    "big" & ControlChars.Tab & "大的；巨大的",
                    "small" & ControlChars.Tab & "小的；细微的",
                    "beautiful" & ControlChars.Tab & "美丽的；漂亮的",
                    "important" & ControlChars.Tab & "重要的；重大的",
                    "learn" & ControlChars.Tab & "学习；得知",
                    "read" & ControlChars.Tab & "阅读；读书",
                    "write" & ControlChars.Tab & "写；写作；写信",
                    "speak" & ControlChars.Tab & "说；讲话；发言",
                    "listen" & ControlChars.Tab & "听；倾听",
                    "word" & ControlChars.Tab & "单词；词；话语",
                    "meaning" & ControlChars.Tab & "意义；含义；意思",
                    "sentence" & ControlChars.Tab & "句子；判决",
                    "language" & ControlChars.Tab & "语言；言语",
                    "memory" & ControlChars.Tab & "记忆；存储器",
                    "algorithm" & ControlChars.Tab & "算法；运算法则",
                    "network" & ControlChars.Tab & "网络；联网",
                    "server" & ControlChars.Tab & "服务器；服务端",
                    "client" & ControlChars.Tab & "客户端；客户"
                }

                WriteLines(_publicPath, seed)
                Console.WriteLine("[INFO] 公共词库为空，已自动写入 {0} 条内置示例词条。", seed.Length)
            Catch ex As Exception
                Console.WriteLine("[WARN] 初始化公共词库失败: {0}", ex.Message)
            End Try
        End Sub

        Private Shared Sub EnsureFile(path As String)
            Try
                If Not File.Exists(path) Then
                    File.WriteAllText(path, "", Utf8NoBom)
                End If
            Catch ex As Exception
                Console.WriteLine("[WARN] 无法创建数据文件 {0}: {1}", path, ex.Message)
            End Try
        End Sub

        ' ==================== 用户模块 ====================

        ''' <summary>
        ''' 用户注册：检查用户名唯一性，通过后才写入加盐哈希密码。
        ''' 返回协议字符串：OK ... / ERR ...
        ''' </summary>
        Public Function Register(username As String, password As String) As String
            If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrWhiteSpace(password) Then
                Return "ERR 用户名或密码不能为空"
            End If

            SyncLock _usersLock
                Try
                    Dim lines As List(Of String) = ReadLines(_usersPath)
                    For Each line As String In lines
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 1 AndAlso String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Return "ERR 用户名已存在"
                        End If
                    Next

                    Dim salt As String = SecurityHelper.GenerateSalt()
                    Dim hash As String = SecurityHelper.ComputeHash(password, salt)
                    Dim record As String = String.Join(ControlChars.Tab.ToString(), username, salt, hash)

                    Using sw As New StreamWriter(_usersPath, True, Utf8NoBom)
                        sw.WriteLine(record)
                    End Using
                    BackupUsers()
                    Return "OK 注册成功，欢迎 " & username
                Catch ex As Exception
                    Return "ERR 注册失败：" & ex.Message
                End Try
            End SyncLock
        End Function

        ''' <summary>
        ''' 返回账号在 users.txt 里的规范写法（用户名不区分大小写）。
        ''' 没注册过返回空串。客户端之后一律用这个写法，避免 lll / LLL 记成两份数据。
        ''' </summary>
        Public Function FindUserName(username As String) As String
            If String.IsNullOrWhiteSpace(username) Then Return ""
            SyncLock _usersLock
                Try
                    For Each line As String In ReadLines(_usersPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 1 AndAlso
                           String.Equals(parts(0), username.Trim(), StringComparison.OrdinalIgnoreCase) Then
                            Return parts(0).Trim()
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 查找用户名失败: {0}", ex.Message)
                End Try
            End SyncLock
            Return ""
        End Function

        ''' <summary>
        ''' 判断用户名是否已注册。登录时用它区分「未注册」与「密码错误」。
        ''' </summary>
        Public Function UserExists(username As String) As Boolean
            If String.IsNullOrWhiteSpace(username) Then Return False
            SyncLock _usersLock
                Try
                    For Each line As String In ReadLines(_usersPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 1 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Return True
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 检查用户名失败: {0}", ex.Message)
                End Try
            End SyncLock
            Return False
        End Function

        ''' <summary>
        ''' 用户登录：按用户名查找记录，用保存的 salt 重新计算哈希并比对。
        ''' </summary>
        Public Function Login(username As String, password As String) As Boolean
            If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrWhiteSpace(password) Then
                Return False
            End If

            SyncLock _usersLock
                Try
                    For Each line As String In ReadLines(_usersPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 3 AndAlso String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Return SecurityHelper.Verify(password, parts(1), parts(2))
                        End If
                    Next
                    Return False
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 登录读取用户文件失败: {0}", ex.Message)
                    Return False
                End Try
            End SyncLock
        End Function

        ' ==================== 账号安全网 ====================

        Private ReadOnly Property UsersBackupPath As String
            Get
                Return _usersPath & ".bak"
            End Get
        End Property

        ''' <summary>
        ''' 用 users.txt.bak 做一次自愈：把备份里有、当前文件里没有的账号补回来。
        ''' 运行期数据文件不进版本库，但仍可能被误删或被旧副本覆盖；
        ''' 有这一步，就不会再出现「明明注册过却提示用户不存在」。
        ''' </summary>
        Private Sub MergeUsersBackup()
            SyncLock _usersLock
                Try
                    If Not File.Exists(UsersBackupPath) Then Return

                    Dim current As New List(Of String)(ReadLines(_usersPath))
                    Dim known As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For Each line As String In current
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If p.Length >= 1 AndAlso p(0).Trim().Length > 0 Then known.Add(p(0).Trim())
                    Next

                    Dim restored As Integer = 0
                    For Each line As String In ReadLines(UsersBackupPath)
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If p.Length < 3 Then Continue For
                        Dim name As String = p(0).Trim()
                        If name.Length = 0 OrElse known.Contains(name) Then Continue For
                        current.Add(line)
                        known.Add(name)
                        restored += 1
                    Next

                    If restored > 0 Then
                        File.WriteAllLines(_usersPath, current, Utf8NoBom)
                        Console.WriteLine("[恢复] 已从 users.txt.bak 找回 {0} 个账号", restored)
                    End If
                Catch ex As Exception
                    Console.WriteLine("[WARN] 合并 users.txt.bak 失败: {0}", ex.Message)
                End Try
            End SyncLock
        End Sub

        ''' <summary>写入成功后把 users.txt 复制成 .bak，作为下一次自愈的来源。</summary>
        Private Sub BackupUsers()
            Try
                File.Copy(_usersPath, UsersBackupPath, True)
            Catch ex As Exception
                Console.WriteLine("[WARN] 备份 users.txt 失败: {0}", ex.Message)
            End Try
        End Sub

        ''' <summary>账号文件为空时写入内置演示账号，保证零配置也能登录。</summary>
        Private Sub SeedUsersIfEmpty()
            SyncLock _usersLock
                Try
                    If File.Exists(_usersPath) AndAlso New FileInfo(_usersPath).Length > 0 Then Return
                    Dim salt As String = SecurityHelper.GenerateSalt()
                    Dim hash As String = SecurityHelper.ComputeHash("123456", salt)
                    Dim line As String = String.Join(ControlChars.Tab.ToString(), "demo", salt, hash)
                    File.WriteAllText(_usersPath, line & vbCrLf, Utf8NoBom)
                    Console.WriteLine("[初始化] users.txt 为空，已写入演示账号 demo / 123456")
                Catch ex As Exception
                    Console.WriteLine("[WARN] 写入演示账号失败: {0}", ex.Message)
                End Try
            End SyncLock
        End Sub

        ' ==================== 站内反馈 ====================

        ''' <summary>反馈落盘文件：data\feedback.txt，作者直接打开就能读。</summary>
        Public ReadOnly Property FeedbackPath As String
            Get
                Return _feedbackPath
            End Get
        End Property

        ''' <summary>
        ''' 收下客户端发来的留言，追加到 feedback.txt。
        ''' 整段按「头部 + 正文 + 分隔线」排版，方便作者用记事本直接看，也方便脚本解析。
        ''' </summary>
        Public Function AddFeedback(userName As String, kind As String, title As String,
                                    body As String, contact As String) As String
            Dim u As String = CleanField(userName, 40)
            Dim k As String = CleanField(kind, 20)
            Dim t As String = CleanField(title, 80)
            Dim c As String = CleanField(contact, 60)

            Dim b As String = If(body, "").Trim()
            If b.Length = 0 Then Return "ERR 反馈内容为空"
            If b.Length > 3000 Then b = b.Substring(0, 3000)
            ' 正文保留换行，但把制表符换成空格，避免下游按列解析时错位。
            b = b.Replace(ControlChars.Tab, " "c)

            Dim sb As New StringBuilder()
            sb.AppendLine("[" & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & "] 用户=" & u &
                          "  类型=" & k & If(c.Length > 0, "  联系=" & c, "  （未留联系方式）"))
            sb.AppendLine("标题：" & t)
            sb.AppendLine("正文：")
            sb.AppendLine(b)
            sb.AppendLine("-----")

            SyncLock _feedbackLock
                Try
                    File.AppendAllText(_feedbackPath, sb.ToString(), Utf8NoBom)
                Catch ex As Exception
                    Return "ERR 留言保存失败：" & ex.Message
                End Try
            End SyncLock

            Console.WriteLine("[反馈] {0} 提交了「{1}」：{2}", u, k, t)
            Return "OK 留言已送达作者，感谢反馈"
        End Function

        ''' <summary>
        ''' 读回留言：按写入格式切块，最新的排在最前面。
        ''' 每项为 时间 / 用户 / 类型 / 标题 / 正文 / 联系方式。
        ''' </summary>
        Public Function ListFeedback(maxItems As Integer) As List(Of String())
            Dim result As New List(Of String())()
            If Not File.Exists(_feedbackPath) Then Return result

            Dim lines As String()
            SyncLock _feedbackLock
                Try
                    lines = File.ReadAllLines(_feedbackPath, Encoding.UTF8)
                Catch ex As Exception
                    Return result
                End Try
            End SyncLock

            Dim blocks As New List(Of List(Of String))()
            Dim block As New List(Of String)()
            For Each ln As String In lines
                If ln.Trim() = "-----" Then
                    If block.Count > 0 Then blocks.Add(block)
                    block = New List(Of String)()
                Else
                    block.Add(ln)
                End If
            Next
            If block.Count > 0 Then blocks.Add(block)

            For i As Integer = blocks.Count - 1 To 0 Step -1
                If result.Count >= maxItems Then Exit For
                Dim b As List(Of String) = blocks(i)
                If b.Count < 2 Then Continue For

                Dim time As String = ""
                Dim user As String = ""
                Dim kind As String = ""
                Dim contact As String = ""
                Dim head As String = b(0)
                Dim rest As String = head
                If head.StartsWith("[") Then
                    Dim close As Integer = head.IndexOf("]"c)
                    If close > 1 Then
                        time = head.Substring(1, close - 1)
                        rest = head.Substring(close + 1)
                    End If
                End If
                For Each tk As String In rest.Split(New String() {"  "}, StringSplitOptions.RemoveEmptyEntries)
                    Dim s As String = tk.Trim()
                    If s.StartsWith("用户=") Then user = s.Substring(3).Trim()
                    If s.StartsWith("类型=") Then kind = s.Substring(3).Trim()
                    If s.StartsWith("联系=") Then contact = s.Substring(3).Trim()
                Next

                Dim title As String = b(1)
                If title.StartsWith("标题：") Then title = title.Substring(3).Trim()

                Dim bodyStart As Integer = 2
                If b.Count > 2 AndAlso b(2).StartsWith("正文") Then bodyStart = 3
                Dim body As New StringBuilder()
                For j As Integer = bodyStart To b.Count - 1
                    If body.Length > 0 Then body.AppendLine()
                    body.Append(b(j))
                Next

                result.Add(New String() {time, user, kind, title, body.ToString(), contact})
            Next
            Return result
        End Function

        ' ==================== 作者账号（留言只给作者看） ====================

        ''' <summary>
        ''' 作者用户名，存在 data\author.txt（一行）。
        ''' 只有这个账号能读留言，其他账号请求会被拒绝。
        ''' </summary>
        Public ReadOnly Property AuthorUser As String
            Get
                Return EnsureAuthor()
            End Get
        End Property

        Public Function IsAuthor(userName As String) As Boolean
            Dim u As String = If(userName, "").Trim()
            If u.Length = 0 Then Return False

            ' author.txt 可以写多行，一行一个作者账号；空文件时按规则推断一个
            Dim authors As List(Of String) = ReadAuthors()
            If authors.Count = 0 Then
                Dim first As String = EnsureAuthor()
                If first.Length = 0 Then Return False
                authors.Add(first)
            End If
            For Each a As String In authors
                If String.Equals(a, u, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function

        Private Function ReadAuthors() As List(Of String)
            Dim list As New List(Of String)()
            Try
                If File.Exists(_authorPath) Then
                    For Each ln As String In File.ReadAllLines(_authorPath, Encoding.UTF8)
                        Dim t As String = ln.Trim()
                        If t.Length > 0 AndAlso Not t.StartsWith("#") Then list.Add(t)
                    Next
                End If
            Catch ex As Exception
            End Try
            Return list
        End Function

        ''' <summary>
        ''' 首次运行时推断作者账号：环境变量 DICT_AUTHOR → 日志最多的账号（真正在用的人）
        ''' → 第一个注册账号。结果写入 author.txt，想换人直接改这一行即可。
        ''' </summary>
        Private Function EnsureAuthor() As String
            SyncLock _authorLock
                Try
                    If File.Exists(_authorPath) Then
                        For Each ln As String In File.ReadAllLines(_authorPath, Encoding.UTF8)
                            Dim t As String = ln.Trim()
                            If t.Length > 0 AndAlso Not t.StartsWith("#") Then Return t
                        Next
                    End If

                    Dim picked As String = If(Environment.GetEnvironmentVariable("DICT_AUTHOR"), "").Trim()

                    If picked.Length = 0 AndAlso File.Exists(_logsPath) Then
                        ' 日志按「用户 \t 单词 \t 次数 \t 日期」存，统计谁用得最多
                        Dim usage As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
                        For Each ln As String In File.ReadAllLines(_logsPath, Encoding.UTF8)
                            Dim f As String() = ln.Split(ControlChars.Tab)
                            If f.Length > 0 AndAlso f(0).Trim().Length > 0 Then
                                Dim u As String = f(0).Trim()
                                usage(u) = If(usage.ContainsKey(u), usage(u) + 1, 1)
                            End If
                        Next
                        Dim best As Integer = 0
                        For Each kv As KeyValuePair(Of String, Integer) In usage
                            If kv.Value > best Then
                                best = kv.Value
                                picked = kv.Key
                            End If
                        Next
                    End If

                    If picked.Length = 0 AndAlso File.Exists(_usersPath) Then
                        For Each ln As String In File.ReadAllLines(_usersPath, Encoding.UTF8)
                            Dim f As String() = ln.Split(ControlChars.Tab)
                            If f.Length > 0 AndAlso f(0).Trim().Length > 0 Then
                                picked = f(0).Trim()
                                Exit For
                            End If
                        Next
                    End If

                    If picked.Length > 0 Then
                        File.WriteAllText(_authorPath, picked & Environment.NewLine, Utf8NoBom)
                        Console.WriteLine("[INFO] 作者账号：" & picked &
                                          "（只有这个账号能查看留言；要换人请改 data\author.txt）")
                    End If
                    Return picked
                Catch ex As Exception
                    Return ""
                End Try
            End SyncLock
        End Function

        ''' <summary>去掉会破坏一行的字符（换行、制表符）并截断。</summary>
        Private Shared Function CleanField(value As String, maxLen As Integer) As String
            Dim v As String = If(value, "").Trim()
            v = v.Replace(ControlChars.Tab, " "c).Replace(vbCr, " "c).Replace(vbLf, " "c)
            If v.Length > maxLen Then v = v.Substring(0, maxLen)
            Return v
        End Function

        ''' <summary>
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
            Dim reverse As New Dictionary(Of String, List(Of WordEntry))(StringComparer.OrdinalIgnoreCase)
            Dim decl As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim order As New List(Of String)()

            For Each line As String In ReadLines(_publicPath)
                ' 首行的 #LANGS 声明是元数据，不是词条，跳过并解析。
                If line.StartsWith("#LANGS", StringComparison.OrdinalIgnoreCase) Then
                    ParseLanguageDeclaration(line, decl, order)
                    Continue For
                End If
                If line.StartsWith("#") OrElse Not line.Contains(ControlChars.Tab) Then Continue For

                Dim e As WordEntry = WordEntry.Parse(line)
                If String.IsNullOrWhiteSpace(e.Word) Then Continue For
                idx(e.Word) = e
                sorted.Add(e)
                AddToReverseIndex(reverse, e)
            Next

            sorted.Sort(Function(a As WordEntry, b As WordEntry) _
                StringComparer.OrdinalIgnoreCase.Compare(a.Word, b.Word))

            If decl.Count = 0 Then
                ' 没有声明行时给一个合理默认值，保证旧版词库照样工作。
                decl("zh") = "简体中文"
                decl("en") = "English"
                order.Add("zh")
                order.Add("en")
            End If

            _publicIndex = idx
            _publicSorted = sorted
            _reverseIndex = reverse
            _languageDecl = decl
            _languageOrder = order
            _publicStamp = stamp
            Console.WriteLine("[INFO] 公共词库索引已载入：{0} 条词条，{1} 个释义索引键（查询 O(1)）。",
                              sorted.Count, reverse.Count)
            Console.WriteLine("[INFO] 已启用语言：{0} —— 语言清单由数据文件决定，加语种无需改代码。",
                              String.Join(", ", order.ToArray()))
        End Sub

        ''' <summary>
        ''' 解析首行语言声明：#LANGS &lt;TAB&gt; zh=简体中文 &lt;TAB&gt; en=English &lt;TAB&gt; ja=日本語
        ''' 这是唯一需要「告诉系统有哪些语言」的地方，而且它本身就是数据文件的一行。
        ''' </summary>
        Private Shared Sub ParseLanguageDeclaration(line As String,
                                                    decl As Dictionary(Of String, String),
                                                    order As List(Of String))
            Dim parts As String() = line.Split(ControlChars.Tab)
            For i As Integer = 1 To parts.Length - 1
                Dim seg As String = parts(i).Trim()
                Dim eq As Integer = seg.IndexOf("="c)
                If eq <= 0 Then Continue For
                Dim code As String = seg.Substring(0, eq).Trim()
                Dim name As String = seg.Substring(eq + 1).Trim()
                If code.Length = 0 OrElse decl.ContainsKey(code) Then Continue For
                decl(code) = If(name.Length > 0, name, code)
                order.Add(code)
            Next
        End Sub

        ''' <summary>把一个词条的所有语言释义切成片段，登记到反向索引。</summary>
        Private Shared Sub AddToReverseIndex(reverse As Dictionary(Of String, List(Of WordEntry)),
                                             e As WordEntry)
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each kv As KeyValuePair(Of String, String) In e.Meanings
                Dim text As String = If(kv.Value, "")
                If String.IsNullOrWhiteSpace(text) OrElse text = "-" Then Continue For

                For Each frag As String In SplitMeaning(text)
                    Dim key As String = NormalizeMeaning(frag)
                    If key.Length = 0 OrElse key.Length > 40 Then Continue For
                    If Not seen.Add(key) Then Continue For

                    Dim list As List(Of WordEntry) = Nothing
                    If Not reverse.TryGetValue(key, list) Then
                        list = New List(Of WordEntry)()
                        reverse(key) = list
                    End If
                    ' 常见释义（如「的」「人」）可能关联上千词，限制单键容量避免内存膨胀。
                    If list.Count < 40 Then list.Add(e)
                Next
            Next
        End Sub

        ''' <summary>按中英文常见义项分隔符切分释义。</summary>
        Private Shared Function SplitMeaning(text As String) As String()
            Dim sb As New StringBuilder()
            For Each ch As Char In text
                If ",，;；/、|()（）[]【】<>《》:：".IndexOf(ch) >= 0 Then
                    sb.Append("|"c)
                Else
                    sb.Append(ch)
                End If
            Next
            Return sb.ToString().Split("|"c)
        End Function

        ''' <summary>
        ''' 归一化查询串/释义片段：去空白、转小写、剥离「n. / vt. / [医]」等前缀。
        ''' 这样用户输入「苹果」能匹配到 "n. 苹果, 家伙" 里的义项。
        ''' </summary>
        Private Shared Function NormalizeMeaning(s As String) As String
            If s Is Nothing Then Return ""
            Dim t As String = s.Trim().ToLowerInvariant()

            If t.StartsWith("[") Then
                Dim close As Integer = t.IndexOf("]"c)
                If close > 0 AndAlso close <= 8 Then t = t.Substring(close + 1).TrimStart()
            End If

            Dim dot As Integer = t.IndexOf("."c)
            If dot > 0 AndAlso dot <= 5 Then
                Dim prefixOk As Boolean = True
                For i As Integer = 0 To dot - 1
                    If Not Char.IsLetter(t(i)) Then
                        prefixOk = False
                        Exit For
                    End If
                Next
                If prefixOk Then t = t.Substring(dot + 1).TrimStart()
            End If

            Return t.Trim(" .，,；;：:·-".ToCharArray())
        End Function

        ''' <summary>内置语言显示名回退表：声明行未给出的语言也能正常显示。</summary>
        Private Shared ReadOnly DefaultLangNames As Dictionary(Of String, String) =
            New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
                {"zh", "简体中文"}, {"en", "English"}, {"ja", "日本語"},
                {"fr", "Français"}, {"de", "Deutsch"}, {"es", "Español"},
                {"ko", "한국어"}, {"ru", "Русский"}, {"it", "Italiano"},
                {"pt", "Português"}, {"ar", "العربية"}
            }

        ''' <summary>
        ''' 历史兼容方法：返回词库中出现的语言清单。
        ''' 当前纯英汉版本协议不再调用它，保留仅为兼容旧格式数据的读取逻辑。
        ''' </summary>
        Public Function GetLanguages() As List(Of String())
            SyncLock _publicLock
                EnsurePublicIndex()
                Dim result As New List(Of String())()
                Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                For Each code As String In _languageOrder
                    Dim name As String = ""
                    If _languageDecl.TryGetValue(code, name) Then
                        result.Add(New String() {code, name})
                        seen.Add(code)
                    End If
                Next

                ' 自动发现：数据里有、声明里没写的语言，照样能被查到和显示。
                If _publicSorted IsNot Nothing Then
                    For Each e As WordEntry In _publicSorted
                        For Each code As String In e.Meanings.Keys
                            If seen.Contains(code) Then Continue For
                            Dim name As String = ""
                            If Not _languageDecl.TryGetValue(code, name) Then
                                If Not DefaultLangNames.TryGetValue(code, name) Then name = code
                            End If
                            If String.IsNullOrWhiteSpace(name) Then name = code
                            seen.Add(code)
                            result.Add(New String() {code, name})
                        Next
                    Next
                End If

                If result.Count = 0 Then result.Add(New String() {"zh", "简体中文"})
                Return result
            End SyncLock
        End Function

        ''' <summary>
        ''' 反向查词（汉译英 / 任意语言互查）。
        ''' 先查归一化释义片段的 O(1) 索引，再用子串扫描兜底（支持「苹」「计算」等部分输入）。
        ''' </summary>
        Public Function ReverseLookup(text As String, Optional maxResults As Integer = 20) As List(Of ReverseHit)
            Dim hits As New List(Of ReverseHit)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim key As String = NormalizeMeaning(text)
            If key.Length = 0 Then Return hits

            SyncLock _publicLock
                EnsurePublicIndex()

                ' 第一优先级：精确义项命中
                Dim exact As List(Of WordEntry) = Nothing
                If _reverseIndex IsNot Nothing AndAlso _reverseIndex.TryGetValue(key, exact) Then
                    For Each e As WordEntry In exact
                        If seen.Add(e.Word) Then
                            hits.Add(New ReverseHit With {.Entry = e, .Lang = "", .Matched = key})
                        End If
                        If hits.Count >= maxResults Then Exit For
                    Next
                End If

                ' 第二优先级：子串匹配（部分输入、短语）
                If hits.Count < maxResults AndAlso _publicSorted IsNot Nothing Then
                    For Each e As WordEntry In _publicSorted
                        If seen.Contains(e.Word) Then Continue For
                        Dim matchedLang As String = ""
                        For Each kv As KeyValuePair(Of String, String) In e.Meanings
                            If Not String.IsNullOrWhiteSpace(kv.Value) AndAlso
                               kv.Value.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 Then
                                matchedLang = kv.Key
                                Exit For
                            End If
                        Next
                        If matchedLang.Length = 0 Then Continue For
                        seen.Add(e.Word)
                        hits.Add(New ReverseHit With {.Entry = e, .Lang = matchedLang, .Matched = key})
                        If hits.Count >= maxResults Then Exit For
                    Next
                End If
            End SyncLock

            Return hits
        End Function

        ' ==================== 查词模块 ====================

        ''' <summary>
        ''' 核心查词：先查公共基础词库（只读），再查该用户的个人词库。
        ''' 个人词库按“用户标签”隔离，不会返回其他用户的词条。
        ''' </summary>
        Public Function Query(username As String, word As String) As QueryResult
            Dim result As New QueryResult()

            ' 第一步：检索公共词库内存索引（所有用户共享，只读，O(1)）。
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
            End SyncLock

            ' 第二步：检索该用户的个人词库（带用户标签，互不干扰）。
            SyncLock _personalLock
                Try
                    For Each line As String In ReadLines(_personalPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 3 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(parts(1), word, StringComparison.OrdinalIgnoreCase) Then
                            ' 个人词库格式：用户<TAB>单词<TAB>音标<TAB>中文<TAB>英文<TAB>搭配<TAB>例句
                            result.Found = True
                            result.Entry = New WordEntry()
                            result.Entry.Word = word
                            If parts.Length > 2 Then result.Entry.Phonetic = parts(2)
                            If parts.Length > 3 Then result.Entry.Chinese = parts(3)
                            If parts.Length > 4 Then result.Entry.English = parts(4)
                            If parts.Length > 5 Then result.Entry.Phrases = parts(5)
                            If parts.Length > 6 Then result.Entry.Example = parts(6)
                            ' 历史兼容：旧版个人词库第 8 列可能是扩展语言包，读入但不对外展示
                            If parts.Length > 7 Then result.Entry.MergeEncodedMeanings(parts(7))
                            ' 兼容旧版 3 列格式：用户<TAB>单词<TAB>释义
                            If parts.Length = 3 Then result.Entry.Chinese = parts(2)
                            result.Source = "personal"
                            Return result
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 查询个人词库失败: {0}", ex.Message)
                End Try
            End SyncLock

            Return result
        End Function

        ''' <summary>
        ''' 添加生词：只写入 personal_dict.txt，并带上用户名标签。
        ''' 绝不写入 dictionary.txt，从而保证公共词库不被污染。
        ''' 若该用户已存在同名词条，则更新释义，避免重复。
        ''' </summary>
        Public Function AddPersonalWord(username As String, word As String, definition As String) As String
            Return AddPersonalWord(username, word, definition, "", "", "", "")
        End Function

        ''' <summary>
        ''' 添加富信息生词：只写入 personal_dict.txt，格式为
        ''' 用户 + TAB + 单词 + 音标 + 中文 + 英文 + 搭配 + 例句。
        ''' 绝不写入 dictionary.txt，公共词库永不被污染。
        ''' </summary>
        Public Function AddPersonalWord(username As String, word As String, chinese As String,
                                        phonetic As String, english As String,
                                        phrases As String, example As String,
                                        Optional extraMeanings As String = "") As String
            If String.IsNullOrWhiteSpace(word) OrElse String.IsNullOrWhiteSpace(chinese) Then
                Return "ERR 单词和中文释义不能为空"
            End If

            ' 列 0~6：用户名 / 单词 / 音标 / 中文 / 英文 / 搭配 / 例句
            ' 列 7    ：扩展语言包（保留兼容，本期为空）
            ' 列 8~13：复习盒 / 到期日 / 掌握度 / 正确数 / 错误数 / 上次复习日
            ' extraMeanings 参数仅为兼容旧调用保留，不再写入文件。
            Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")
            Dim studyTail As String = String.Join(ControlChars.Tab.ToString(),
                "0", today, "0", "0", "0", today)

            SyncLock _personalLock
                Try
                    Dim lines As List(Of String) = ReadLines(_personalPath)
                    Dim updated As Boolean = False

                    For i As Integer = 0 To lines.Count - 1
                        Dim parts As String() = lines(i).Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(parts(1), word, StringComparison.OrdinalIgnoreCase) Then
                            ' 更新释义时保留已有复习进度，避免「加入生词本」把掌握度清零。
                            If parts.Length > 13 Then
                                Dim tail As New List(Of String)()
                                For k As Integer = 8 To 13
                                    tail.Add(If(k < parts.Length, parts(k), studyTail.Split(ControlChars.Tab)(k - 8)))
                                Next
                                studyTail = String.Join(ControlChars.Tab.ToString(), tail)
                            End If
                            lines(i) = String.Join(ControlChars.Tab.ToString(),
                                username, word, phonetic, chinese, english, phrases, example,
                                If(parts.Length > 7, parts(7), ""), studyTail)
                            updated = True
                            Exit For
                        End If
                    Next

                    If Not updated Then
                        lines.Add(String.Join(ControlChars.Tab.ToString(),
                            username, word, phonetic, chinese, english, phrases, example,
                            "", studyTail))
                    End If

                    WriteLines(_personalPath, lines)
                    Return "OK 已添加到 " & username & " 的个人词库：" & word
                Catch ex As Exception
                    Return "ERR 添加失败：" & ex.Message
                End Try
            End SyncLock
        End Function

        ''' <summary>
        ''' 列出公共词库全部词条（按单词字母序），供客户端词库浏览器展示。
        ''' 返回 List(Of WordEntry)，每个元素为 单词 + 释义。
        ''' </summary>
        Public Function ListPublicWords() As List(Of WordEntry)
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
        End Function

        ''' <summary>
        ''' 列出指定用户的全部个人词条（按单词字母序），严格按用户标签过滤。
        ''' </summary>
        Public Function ListPersonalWords(username As String) As List(Of WordEntry)
            Dim result As New List(Of WordEntry)()

            SyncLock _personalLock
                Try
                    For Each line As String In ReadLines(_personalPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Dim e As New WordEntry()
                            e.Word = parts(1)
                            ' 新格式：用户<TAB>单词<TAB>音标<TAB>中文<TAB>英文<TAB>搭配<TAB>例句
                            If parts.Length >= 7 Then
                                e.Phonetic = parts(2)
                                e.Chinese = parts(3)
                                e.English = parts(4)
                                e.Phrases = parts(5)
                                e.Example = parts(6)
                                If parts.Length > 7 Then e.MergeEncodedMeanings(parts(7))
                            Else
                                ' 兼容旧格式：用户<TAB>单词<TAB>释义
                                e.Chinese = If(parts.Length > 2, parts(2), "")
                            End If
                            result.Add(e)
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 列出个人词库失败: {0}", ex.Message)
                End Try
            End SyncLock

            Return result.OrderBy(Function(e) e.Word, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ' ==================== 生词本 / 间隔重复复习 ====================

        ''' <summary>复习间隔（天）：盒子 0~5 对应 1/2/4/7/15/30 天。</summary>
        Private Shared ReadOnly ReviewIntervals As Integer() = New Integer() {1, 2, 4, 7, 15, 30}

        Private Shared Function IntAt(parts As String(), index As Integer, Optional fallback As Integer = 0) As Integer
            Dim n As Integer = fallback
            If index < parts.Length Then Integer.TryParse(parts(index), n)
            Return n
        End Function

        ''' <summary>
        ''' 列出用户的生词本（即个人词库 + 复习进度）。
        ''' 兼容早期只有 7 列的记录：复习字段按默认值（盒 0 / 今天到期 / 0 星）处理。
        ''' 到期且今天之前的词排在最前面，方便「今日复习」。
        ''' </summary>
        Public Function ListStudyWords(username As String) As List(Of StudyEntry)
            Dim result As New List(Of StudyEntry)()
            Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")

            SyncLock _personalLock
                Try
                    For Each line As String In ReadLines(_personalPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Dim e As New StudyEntry With {
                                .Word = parts(1),
                                .Phonetic = If(parts.Length > 2, parts(2), ""),
                                .Chinese = If(parts.Length > 3, parts(3), ""),
                                .Box = If(parts.Length > 8, IntAt(parts, 8), 0),
                                .DueDate = If(parts.Length > 9 AndAlso parts(9).Length > 0, parts(9), today),
                                .Mastery = If(parts.Length > 10, IntAt(parts, 10), 0),
                                .Correct = If(parts.Length > 11, IntAt(parts, 11), 0),
                                .Wrong = If(parts.Length > 12, IntAt(parts, 12), 0),
                                .LastReview = If(parts.Length > 13, parts(13), "")
                            }
                            If e.Phonetic = "-" Then e.Phonetic = ""
                            If e.Chinese = "-" Then e.Chinese = ""
                            If parts.Length = 3 Then e.Chinese = parts(2)
                            result.Add(e)
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 读取生词本失败: {0}", ex.Message)
                End Try
            End SyncLock

            Return result.OrderBy(Function(e) e.DueDate).ThenBy(
                Function(e) e.Word, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ''' <summary>
        ''' 复习打分：答对则盒子 +1、掌握度 +1，按新盒子顺延到期日；
        ''' 答错则盒子归 0、掌握度 -1，明天再复习。写回 personal_dict.txt 的复习字段。
        ''' </summary>
        Public Function StudyReview(username As String, word As String, correct As Boolean) As String
            If String.IsNullOrWhiteSpace(word) Then Return "ERR 单词不能为空"

            SyncLock _personalLock
                Try
                    Dim lines As List(Of String) = ReadLines(_personalPath)
                    Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")
                    Dim found As Boolean = False

                    For i As Integer = 0 To lines.Count - 1
                        Dim parts As String() = lines(i).Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(parts(1), word, StringComparison.OrdinalIgnoreCase) Then
                            Dim box As Integer = If(parts.Length > 8, IntAt(parts, 8), 0)
                            Dim mastery As Integer = If(parts.Length > 10, IntAt(parts, 10), 0)
                            Dim ok As Integer = If(parts.Length > 11, IntAt(parts, 11), 0)
                            Dim bad As Integer = If(parts.Length > 12, IntAt(parts, 12), 0)

                            If correct Then
                                box = Math.Min(box + 1, ReviewIntervals.Length - 1)
                                mastery = Math.Min(mastery + 1, 5)
                                ok += 1
                            Else
                                box = 0
                                mastery = Math.Max(mastery - 1, 0)
                                bad += 1
                            End If

                            Dim due As String = DateTime.Now.AddDays(ReviewIntervals(box)).ToString("yyyy-MM-dd")
                            Dim tail As String = String.Join(ControlChars.Tab.ToString(),
                                box.ToString(), due, mastery.ToString(),
                                ok.ToString(), bad.ToString(), today)

                            Dim head As New List(Of String)()
                            For k As Integer = 0 To 7
                                head.Add(If(k < parts.Length, parts(k), ""))
                            Next
                            lines(i) = String.Join(ControlChars.Tab.ToString(), head) &
                                       ControlChars.Tab & tail
                            found = True
                            Exit For
                        End If
                    Next

                    If Not found Then Return "ERR 生词本中没有：" & word
                    WriteLines(_personalPath, lines)
                    Return If(correct, "OK 答对了！复习盒已升级", "OK 答错了，明天再见一次")
                Catch ex As Exception
                    Return "ERR 复习记录失败：" & ex.Message
                End Try
            End SyncLock
        End Function

        ''' <summary>从生词本移除词条（只动个人词库，不影响公共词库）。</summary>
        Public Function StudyRemove(username As String, word As String) As String
            SyncLock _personalLock
                Try
                    Dim lines As List(Of String) = ReadLines(_personalPath)
                    Dim kept As New List(Of String)()
                    Dim removed As Boolean = False
                    For Each line As String In lines
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(parts(1), word, StringComparison.OrdinalIgnoreCase) Then
                            removed = True
                        Else
                            kept.Add(line)
                        End If
                    Next
                    If Not removed Then Return "ERR 生词本中没有：" & word
                    WriteLines(_personalPath, kept)
                    Return "OK 已从生词本移除：" & word
                Catch ex As Exception
                    Return "ERR 移除失败：" & ex.Message
                End Try
            End SyncLock
        End Function

        ' ==================== 学习统计 ====================

        ''' <summary>汇总查询日志与个人词库，生成统计看板所需数据。</summary>
        Public Function GetStats(username As String) As StatsSummary
            Dim s As New StatsSummary()
            Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")

            SyncLock _logsLock
                Try
                    For Each line As String In ReadLines(_logsPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 4 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Dim count As Integer = 0
                            Integer.TryParse(parts(2), count)
                            s.TotalQueries += count
                            s.UniqueWords += 1
                            If parts(3) = today Then s.TodayQueries += count
                            s.TopWords.Add(New LogEntry With {
                                .Word = parts(1), .Count = count, .LastDate = parts(3)})
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 统计日志失败: {0}", ex.Message)
                End Try
            End SyncLock

            SyncLock _personalLock
                Try
                    For Each line As String In ReadLines(_personalPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 2 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            s.PersonalWords += 1
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 统计个人词库失败: {0}", ex.Message)
                End Try
            End SyncLock

            s.TopWords = s.TopWords.OrderByDescending(Function(e) e.Count).Take(10).ToList()
            Return s
        End Function

        ' ==================== 备考与打卡模块 ====================

        ''' <summary>查询某个单词的备考信息（标签 / CEFR / 真题例句）；无索引返回 Nothing。</summary>
        Public Function GetExamInfo(word As String) As ExamInfo
            If _examIndex Is Nothing OrElse String.IsNullOrWhiteSpace(word) Then Return Nothing
            Dim found As ExamInfo = Nothing
            If _examIndex.TryGetValue(word.Trim(), found) Then Return found
            Return Nothing
        End Function

        ''' <summary>常见虚词/功能词：备考价值低，不进入词单展示。</summary>
        Private Shared ReadOnly ExamStopWords As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "the", "a", "an", "to", "of", "and", "in", "is", "it", "you", "that", "he",
            "was", "for", "on", "are", "as", "with", "his", "they", "i", "at", "be",
            "this", "have", "from", "or", "one", "had", "by", "word", "but", "not",
            "what", "all", "were", "we", "when", "your", "can", "said", "there", "use",
            "an", "each", "which", "she", "do", "how", "their", "if", "will", "up",
            "other", "about", "out", "many", "then", "them", "these", "so", "some",
            "her", "would", "make", "like", "him", "into", "time", "has", "look",
            "two", "more", "write", "go", "see", "number", "no", "way", "could",
            "people", "my", "than", "first", "water", "been", "call", "who", "its",
            "now", "find", "long", "down", "day", "did", "get", "come", "made",
            "may", "part", "over", "new", "sound", "take", "only", "little", "work",
            "know", "place", "year", "live", "me", "back", "give", "most", "very",
            "after", "thing", "our", "just", "name", "good", "sentence", "man",
            "think", "say", "great", "where", "help", "through", "much", "before",
            "line", "right", "too", "mean", "old", "any", "same", "tell", "boy",
            "follow", "came", "want", "show", "also", "around", "form", "three",
            "small", "set", "put", "end", "does", "another", "well", "large", "must",
            "big", "even", "such", "because", "turn", "here", "why", "ask", "went",
            "men", "read", "need", "land", "different", "home", "us", "move", "try",
            "kind", "hand", "picture", "again", "change", "off", "play", "spell",
            "air", "away", "animal", "house", "point", "page", "letter", "mother",
            "answer", "found", "study", "still", "learn", "should", "world", "high"
        }

        ''' <summary>按考试类别列出备考词单：过滤虚词，优先真题核心实词，附带中文释义与真题例句。</summary>
        Public Function ListExamWords(category As String, maxCount As Integer) As List(Of ExamInfo)
            Dim result As New List(Of ExamInfo)()
            If _examList Is Nothing Then Return result

            Dim cat As String = If(category, "all").Trim()
            For Each e As ExamInfo In _examList
                If ExamStopWords.Contains(e.Word) Then Continue For
                If cat <> "all" AndAlso Not e.HasTag(cat) Then Continue For

                ' 用公共词库补充中文释义，让词单真正「看得懂、值得背」
                If String.IsNullOrEmpty(e.Chinese) Then
                    Dim entry As WordEntry = Nothing
                    SyncLock _publicLock
                        If _publicIndex IsNot Nothing AndAlso _publicIndex.TryGetValue(e.Word, entry) Then
                            e.Chinese = entry.Brief(46)
                        End If
                    End SyncLock
                End If

                result.Add(e)
                If maxCount > 0 AndAlso result.Count >= maxCount Then Exit For
            Next
            Return result
        End Function

        ''' <summary>返回该用户所有学习日期（升序去重），供连续打卡与学习曲线使用。</summary>
        Public Function GetStudyDates(username As String) As List(Of String)
            Dim days As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            SyncLock _logsLock
                Try
                    For Each line As String In ReadLines(_logsPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 4 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           parts(3).Length > 0 Then
                            days.Add(parts(3).Trim())
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 读取学习日期失败: {0}", ex.Message)
                End Try
            End SyncLock
            Return days.OrderBy(Function(d) d, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ' ==================== 日志模块 ====================

        ''' <summary>
        ''' 更新查询日志：无论查词成功与否都调用。
        ''' 同一用户同一单词：次数 +1，最后查询日期更新为今天；否则新增一条记录。
        ''' </summary>
        Public Sub UpdateLog(username As String, word As String)
            SyncLock _logsLock
                Try
                    Dim lines As List(Of String) = ReadLines(_logsPath)
                    Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")
                    Dim found As Boolean = False

                    For i As Integer = 0 To lines.Count - 1
                        Dim parts As String() = lines(i).Split(ControlChars.Tab)
                        If parts.Length >= 4 AndAlso
                           String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(parts(1), word, StringComparison.OrdinalIgnoreCase) Then
                            Dim count As Integer = 1
                            Integer.TryParse(parts(2), count)
                            lines(i) = String.Join(ControlChars.Tab.ToString(), username, parts(1), (count + 1).ToString(), today)
                            found = True
                            Exit For
                        End If
                    Next

                    If Not found Then
                        lines.Add(String.Join(ControlChars.Tab.ToString(), username, word, "1", today))
                    End If

                    WriteLines(_logsPath, lines)
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 更新日志失败: {0}", ex.Message)
                End Try
            End SyncLock
        End Sub

        ''' <summary>
        ''' 拉取指定用户的查询日志，按查询次数降序排列，帮助定位高频薄弱词汇。
        ''' </summary>
        Public Function GetLogs(username As String) As List(Of LogEntry)
            Dim result As New List(Of LogEntry)()

            SyncLock _logsLock
                Try
                    For Each line As String In ReadLines(_logsPath)
                        Dim parts As String() = line.Split(ControlChars.Tab)
                        If parts.Length >= 4 AndAlso String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) Then
                            Dim count As Integer = 0
                            Integer.TryParse(parts(2), count)
                            result.Add(New LogEntry With {
                                .Word = parts(1),
                                .Count = count,
                                .LastDate = parts(3)
                            })
                        End If
                    Next
                Catch ex As Exception
                    Console.WriteLine("[ERROR] 读取日志失败: {0}", ex.Message)
                End Try
            End SyncLock

            ' 在 _logsLock 释放后再查公共索引，避免锁嵌套；
            ' 让 ENTRY 行直接带上音标与释义速览，客户端日志页无需二次请求。
            For Each le As LogEntry In result
                PopulateLogBrief(le, username)
            Next

            Return result.OrderByDescending(Function(e) e.Count).ToList()
        End Function

        ''' <summary>
        ''' 为一条日志记录补齐音标与释义速览。
        ''' 英文查询走词头 O(1) 索引；中文查询（汉译英）走反向索引，
        ''' 速览里标出「→ 命中词」，让日志同样能回看汉译英结果。
        ''' </summary>
        Private Sub PopulateLogBrief(le As LogEntry, username As String)
            Dim entry As WordEntry = Nothing
            SyncLock _publicLock
                Try
                    EnsurePublicIndex()
                    If _publicIndex IsNot Nothing AndAlso _publicIndex.TryGetValue(le.Word, entry) Then
                        le.Phonetic = If(entry.Phonetic = "-", "", entry.Phonetic)
                        le.Definition = entry.Brief(70)
                    End If
                Catch ex As Exception
                    ' 速览是增强信息，失败不影响日志主流程。
                End Try
            End SyncLock

            If entry IsNot Nothing Then Return

            ' 个人词条优先于公共库的模糊反查，避免 doglike 被误配到 baboon。
            If Not String.IsNullOrWhiteSpace(username) Then
                SyncLock _personalLock
                    Try
                        For Each line As String In ReadLines(_personalPath)
                            Dim parts As String() = line.Split(ControlChars.Tab)
                            If parts.Length >= 3 AndAlso
                               String.Equals(parts(0), username, StringComparison.OrdinalIgnoreCase) AndAlso
                               String.Equals(parts(1), le.Word, StringComparison.OrdinalIgnoreCase) Then
                                entry = New WordEntry()
                                entry.Word = le.Word
                                If parts.Length > 2 Then entry.Phonetic = parts(2)
                                If parts.Length > 3 Then entry.Chinese = parts(3)
                                If parts.Length > 4 Then entry.English = parts(4)
                                If parts.Length > 5 Then entry.Phrases = parts(5)
                                If parts.Length > 6 Then entry.Example = parts(6)
                                If parts.Length = 3 Then entry.Chinese = parts(2)
                                Exit For
                            End If
                        Next
                        If entry IsNot Nothing Then
                            le.Phonetic = If(entry.Phonetic = "-", "", entry.Phonetic)
                            le.Definition = "[我的] " & entry.Brief(70)
                        End If
                    Catch ex As Exception
                        ' 同上，速览失败不影响主流程。
                    End Try
                End SyncLock
            End If
            If entry IsNot Nothing Then Return

            Try
                Dim hits As List(Of ReverseHit) = ReverseLookup(le.Word, 20)
                If hits.Count > 0 Then
                    Dim first As WordEntry = hits(0).Entry
                    le.Phonetic = If(first.Phonetic = "-", "", first.Phonetic)
                    Dim suffix As String = If(hits.Count > 1, " 等 " & hits.Count.ToString() & " 词", "")
                    le.Definition = "→ " & first.Word & suffix & "  " & first.Brief(55)
                End If
            Catch ex As Exception
                ' 汉译英速览同样属于增强信息，失败不影响日志主流程。
            End Try
        End Sub

        ' ==================== 文件读写辅助 ====================

        Private Shared Function ReadLines(path As String) As List(Of String)
            Dim list As New List(Of String)()
            If Not File.Exists(path) Then
                Return list
            End If

            For Each raw As String In File.ReadAllLines(path, Utf8NoBom)
                If Not String.IsNullOrWhiteSpace(raw) Then
                    list.Add(raw)
                End If
            Next
            Return list
        End Function

        Private Shared Sub WriteLines(path As String, lines As IEnumerable(Of String))
            File.WriteAllLines(path, lines, Utf8NoBom)
        End Sub

    End Class

End Namespace
