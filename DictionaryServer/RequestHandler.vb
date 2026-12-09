Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text

Namespace DictionaryServer

    ''' <summary>
    ''' 请求处理器：解析客户端发来的制表符分隔请求，调用 DataStore，返回响应行集合。
    ''' 协议设计参见《协议与数据格式.md》。
    ''' </summary>
    Public Class RequestHandler

        Private ReadOnly _store As DataStore

        Public Sub New(store As DataStore)
            _store = store
        End Sub

        ''' <summary>
        ''' 处理单行请求。返回的每一行都会原样发送给客户端。
        ''' 采用短连接：一次请求 -> 一次响应 -> 关闭连接。
        ''' </summary>
        Public Function Handle(requestLine As String) As List(Of String)
            Dim response As New List(Of String)()

            If String.IsNullOrWhiteSpace(requestLine) Then
                response.Add("ERR 空请求")
                Return response
            End If

            ' 按制表符拆分：字段 0 为命令，后续为参数。
            Dim parts As String() = requestLine.Split(ControlChars.Tab)
            Dim cmd As String = If(parts.Length > 0, parts(0).Trim().ToUpperInvariant(), "")

            Try
                Select Case cmd
                    Case "REGISTER"
                        ' REGISTER <用户名> <密码>
                        If parts.Length < 3 Then
                            response.Add("ERR 请求格式错误：REGISTER< TAB >用户名< TAB >密码")
                        Else
                            response.Add(_store.Register(parts(1), parts(2)))
                        End If

                    Case "LOGIN"
                        ' LOGIN <用户名> <密码>
                        ' 区分「用户未注册」和「密码错误」，给出可操作的提示。
                        ' 成功后返回账号在用户表里的规范写法：用户名不区分大小写，
                        ' 客户端用它记账，lll / LLL 就不会再变成两个「账号」。
                        If parts.Length < 3 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim canonical As String = _store.FindUserName(parts(1))
                            If canonical.Length = 0 Then
                                response.Add("ERR 该用户名尚未注册，请先点击「注册」")
                            ElseIf _store.Login(canonical, parts(2)) Then
                                response.Add("OK 登录成功" & ControlChars.Tab & canonical)
                            Else
                                response.Add("ERR 密码错误，请重新输入")
                            End If
                        End If

                    Case "QUERY"
                        ' QUERY <用户名> <查询文本> [模式 auto|word|meaning]
                        '   auto（默认）：先按词头精确查，未命中再用中文释义反查 —— 汉译英由此实现
                        '   word        ：只按词头查（旧行为）
                        '   meaning     ：只按释义反查
                        If parts.Length < 3 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim username As String = parts(1)
                            Dim text As String = parts(2)
                            Dim mode As String = If(parts.Length > 3,
                                                    parts(3).Trim().ToLowerInvariant(), "auto")

                            ' 无论查词成功与否，都先更新日志（记的是用户实际输入的文本）。
                            _store.UpdateLog(username, text)

                            Dim qr As QueryResult = If(mode = "meaning",
                                                       New QueryResult(),
                                                       _store.Query(username, text))

                            If qr.Found Then
                                response.Add(FoundLine(qr))
                            ElseIf mode <> "word" Then
                                ' 【汉译英反查】词头没命中时，用中文释义反查英文词头。
                                ' 输入「苹果」→ 命中 apple 的中文释义；输入「放弃」→ 命中 abandon。
                                Dim hits As List(Of ReverseHit) = _store.ReverseLookup(text, 20)
                                If hits.Count = 1 Then
                                    ' 唯一候选直接展开详情，省一次点击
                                    Dim one As New QueryResult With {
                                        .Found = True, .Entry = hits(0).Entry, .Source = "public"}
                                    response.Add(FoundLine(one))
                                ElseIf hits.Count > 1 Then
                                    response.Add("MATCHES" & ControlChars.Tab & text &
                                                 ControlChars.Tab & hits.Count.ToString())
                                    For Each h As ReverseHit In hits
                                        ' 前 4 字段是旧协议（速览），后面附带完整字段，
                                        ' 让客户端在用户点击前就能直接展示第一条候选的释义。
                                        response.Add(String.Join(ControlChars.Tab.ToString(),
                                            "CAND", h.Entry.Word, h.Entry.Phonetic,
                                            h.Entry.Brief(60), h.Entry.Chinese,
                                            h.Entry.English, h.Entry.Phrases, h.Entry.Example))
                                    Next
                                    response.Add("ENDMATCHES")
                                Else
                                    response.Add("NOTFOUND " & text)
                                End If
                            Else
                                response.Add("NOTFOUND " & text)
                            End If
                        End If

                    Case "ADD"
                        ' ADD<TAB>用户名<TAB>单词<TAB>中文<TAB>音标<TAB>英文<TAB>搭配<TAB>例句
                        ' 兼容旧版 4 字段：ADD<TAB>用户名<TAB>单词<TAB>释义
                        If parts.Length < 4 Then
                            response.Add("ERR 请求格式错误")
                        ElseIf parts.Length = 4 Then
                            response.Add(_store.AddPersonalWord(parts(1), parts(2), parts(3)))
                        Else
                            Dim phonetic As String = If(parts.Length > 4, parts(4), "")
                            Dim english As String = If(parts.Length > 5, parts(5), "")
                            Dim phrases As String = If(parts.Length > 6, parts(6), "")
                            Dim example As String = If(parts.Length > 7, parts(7), "")
                            response.Add(_store.AddPersonalWord(parts(1), parts(2), parts(3),
                                                                phonetic, english, phrases,
                                                                example))
                        End If

                    Case "LOG"
                        ' LOG <用户名> —— 返回多行，第一行 LOG，随后每行一条记录，最后 ENDLOG。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim entries As List(Of LogEntry) = _store.GetLogs(parts(1))
                            response.Add("LOG " & parts(1) & " 共 " & entries.Count & " 条")
                            For Each e As LogEntry In entries
                                ' ENTRY 附带音标与释义速览，客户端日志页可直接展示单词信息，
                                ' 无需为每个日志词再发一次 QUERY 请求。
                                response.Add(String.Join(ControlChars.Tab.ToString(),
                                    "ENTRY", e.Word, e.Count.ToString(), e.LastDate,
                                    e.Phonetic, e.Definition))
                            Next
                            response.Add("ENDLOG")
                        End If

                    Case "LISTPUBLIC"
                        ' LISTPUBLIC —— 列出公共词库全部词条，多行响应。
                        Dim words As List(Of WordEntry) = _store.ListPublicWords()
                        response.Add("WORDS public 共 " & words.Count & " 条")
                        For Each w As WordEntry In words
                            response.Add(WordLine(w))
                        Next
                        response.Add("ENDLIST")

                    Case "LISTPERSONAL"
                        ' LISTPERSONAL <用户名> —— 列出该用户个人词库全部词条。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim words As List(Of WordEntry) = _store.ListPersonalWords(parts(1))
                            response.Add("WORDS personal 共 " & words.Count & " 条")
                            For Each w As WordEntry In words
                                response.Add(WordLine(w))
                            Next
                            response.Add("ENDLIST")
                        End If

                    Case "STUDYLIST"
                        ' STUDYLIST <用户名> —— 生词本（个人词库 + 复习进度），ENDSTUDY 结束。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim items As List(Of StudyEntry) = _store.ListStudyWords(parts(1))
                            response.Add("STUDY " & parts(1) & " 共 " & items.Count & " 条")
                            For Each s As StudyEntry In items
                                response.Add(String.Join(ControlChars.Tab.ToString(),
                                    "CARD", s.Word, s.Phonetic, s.Chinese,
                                    s.Box.ToString(), s.DueDate, s.Mastery.ToString(),
                                    s.Correct.ToString(), s.Wrong.ToString()))
                            Next
                            response.Add("ENDSTUDY")
                        End If

                    Case "STUDYREVIEW"
                        ' STUDYREVIEW <用户名> <单词> <1|0> —— 复习打分，更新复习盒与到期日。
                        If parts.Length < 4 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim ok As Boolean = (parts(3) = "1")
                            response.Add(_store.StudyReview(parts(1), parts(2), ok))
                        End If

                    Case "STUDYREMOVE"
                        ' STUDYREMOVE <用户名> <单词> —— 从生词本移除，不影响公共词库。
                        If parts.Length < 3 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            response.Add(_store.StudyRemove(parts(1), parts(2)))
                        End If

                    Case "STATS"
                        ' STATS <用户名> —— 学习统计：汇总行 + TOP 高频词，ENDSTATS 结束。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim st As StatsSummary = _store.GetStats(parts(1))
                            response.Add(String.Join(ControlChars.Tab.ToString(),
                                "STATS", st.TotalQueries.ToString(), st.UniqueWords.ToString(),
                                st.PersonalWords.ToString(), st.TodayQueries.ToString()))
                            For Each le As LogEntry In st.TopWords
                                response.Add(String.Join(ControlChars.Tab.ToString(),
                                    "TOP", le.Word, le.Count.ToString(), le.LastDate))
                            Next
                            response.Add("ENDSTATS")
                        End If

                    Case "BACKUP"
                        ' BACKUP —— 打包四个数据文件（base64），供客户端一键备份。
                        For Each name As String In New String() {
                            "users.txt", "dictionary.txt", "personal_dict.txt", "logs.txt"}
                            Dim path As String = System.IO.Path.Combine(_store.DataDirectory, name)
                            Dim data As Byte() = If(File.Exists(path), File.ReadAllBytes(path), New Byte(-1) {})
                            response.Add(String.Join(ControlChars.Tab.ToString(),
                                "FILE", name, Convert.ToBase64String(data)))
                        Next
                        response.Add("ENDBACKUP")

                    Case "EXAMINFO"
                        ' EXAMINFO <单词> —— 备考标签 / CEFR / 真题来源与例句。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim info As ExamInfo = _store.GetExamInfo(parts(1))
                            If info Is Nothing Then
                                response.Add("NOEXAM")
                            Else
                                response.Add(String.Join(ControlChars.Tab.ToString(),
                                    "EXAM", info.Word, info.Tags, info.Cefr,
                                    info.Source, info.ExampleEn, info.ExampleZh))
                            End If
                        End If

                    Case "EXAMLIST"
                        ' EXAMLIST <类别> —— all / 四级 / 六级 / 考研 / 真题 / 核心 / 高频。
                        Dim category As String = If(parts.Length > 1, parts(1), "all")
                        Dim items As List(Of ExamInfo) = _store.ListExamWords(category, 500)
                        response.Add(String.Join(ControlChars.Tab.ToString(),
                            "EXAMLIST", category, items.Count.ToString()))
                        For Each e As ExamInfo In items
                            Dim cn As String = If(e.Chinese, "").Replace(ControlChars.Tab, " "c).Replace(vbCr, " "c).Replace(vbLf, " "c)
                            Dim ex As String = If(e.ExampleZh, "").Replace(ControlChars.Tab, " "c).Replace(vbCr, " "c).Replace(vbLf, " "c)
                            response.Add(String.Join(ControlChars.Tab.ToString(),
                                "EXAMWORD", e.Word, e.Tags, e.Cefr, cn, ex))
                        Next
                        response.Add("ENDEXAM")

                    Case "STUDYDATES"
                        ' STUDYDATES <用户名> —— 学习打卡日期（升序去重），ENDDATES 结束。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim days As List(Of String) = _store.GetStudyDates(parts(1))
                            For Each d As String In days
                                response.Add("DAY" & ControlChars.Tab & d)
                            Next
                            response.Add("ENDDATES")
                        End If

                    Case "FEEDBACK"
                        ' FEEDBACK<TAB>用户名<TAB>类型<TAB>标题<TAB>base64(正文)<TAB>联系方式
                        ' 站内留言：客户端填完直接发过来，服务端落到 data\feedback.txt。
                        ' 正文用 base64 传输，避免换行和制表符破坏协议分列。
                        If parts.Length < 5 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            Dim body As String = ""
                            Try
                                body = Encoding.UTF8.GetString(Convert.FromBase64String(parts(4)))
                            Catch ex As Exception
                                body = parts(4)
                            End Try
                            Dim contact As String = If(parts.Length > 5, parts(5), "")
                            response.Add(_store.AddFeedback(parts(1), parts(2), parts(3), body, contact))
                        End If

                    Case "FEEDBACKLIST"
                        ' FEEDBACKLIST<TAB>用户名<TAB>最多条数 —— 只给作者账号看。
                        ' 普通用户拿到的是拒绝信息，避免看到别人发的留言。
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        ElseIf Not _store.IsAuthor(parts(1)) Then
                            response.Add("ERR 无权查看留言：留言只有作者账号能读")
                        Else
                            Dim limit As Integer = 50
                            If parts.Length > 2 Then Integer.TryParse(parts(2), limit)
                            If limit <= 0 OrElse limit > 200 Then limit = 50
                            For Each item As String() In _store.ListFeedback(limit)
                                response.Add(String.Join(ControlChars.Tab.ToString(),
                                    "MSG",
                                    B64(item(0)), B64(item(1)), B64(item(2)),
                                    B64(item(3)), B64(item(4)), B64(item(5))))
                            Next
                            response.Add("ENDMSGS")
                        End If

                    Case "WHOAMI"
                        ' WHOAMI<TAB>用户名 —— 告诉客户端「你是不是作者」，用来决定显不显示收件箱入口
                        If parts.Length < 2 Then
                            response.Add("ERR 请求格式错误")
                        Else
                            response.Add("WHOAMI" & ControlChars.Tab &
                                         If(_store.IsAuthor(parts(1)), "1", "0"))
                        End If

                    Case "PING"
                        response.Add("OK PONG")

                    Case "REPOINFO"
                        ' REPOINFO —— 返回社区仓库配置，供客户端生成投稿链接。
                        ' 占位地址时 configured=0，客户端不会打开无效的 404 页面。
                        Dim issueBase As String = CommunityUpdater.IssuesBase()
                        response.Add(String.Join(ControlChars.Tab.ToString(),
                            "REPOINFO",
                            If(CommunityUpdater.IsConfigured(), "1", "0"),
                            issueBase))

                    Case "CHECKUPDATE"
                        ' CHECKUPDATE —— 服务端代客户端检查并应用词库更新。
                        ' 网络错误、占位地址、校验失败都返回明确状态，绝不抛异常。
                        Dim updater As New CommunityUpdater(_store.DataDirectory)
                        response.Add(updater.CheckAndApply().ToProtocolLine())

                    Case Else
                        response.Add("ERR 未知命令：" & cmd)
                End Select

            Catch ex As Exception
                ' 完善的异常捕获：任何内部异常都转成协议错误，不让服务端崩溃。
                response.Add("ERR 服务端内部错误：" & ex.Message)
                Console.WriteLine("[ERROR] 处理请求 {0} 时异常: {1}", cmd, ex.Message)
            End Try

            Return response
        End Function

        ''' <summary>
        ''' FOUND 行序列化：单词 / 音标 / 中文释义 / 英文释义 / 搭配 / 例句 / 来源。
        ''' </summary>
        Private Shared Function FoundLine(qr As QueryResult) As String
            Dim e As WordEntry = qr.Entry
            Return String.Join(ControlChars.Tab.ToString(),
                "FOUND", e.Word, e.Phonetic, e.Chinese, e.English,
                e.Phrases, e.Example, qr.Source)
        End Function

        ''' <summary>UTF-8 文本转 base64，用于承载含换行 / 制表符的内容。</summary>
        Private Shared Function B64(s As String) As String
            If String.IsNullOrEmpty(s) Then Return ""
            Return Convert.ToBase64String(Encoding.UTF8.GetBytes(s))
        End Function

        ''' <summary>
        ''' WORD 行序列化：单词 / 音标 / 中文释义 / 英文释义 / 搭配 / 例句。
        ''' </summary>
        Private Shared Function WordLine(e As WordEntry) As String
            Return String.Join(ControlChars.Tab.ToString(),
                "WORD", e.Word, e.Phonetic, e.Chinese, e.English,
                e.Phrases, e.Example)
        End Function

    End Class

End Namespace
