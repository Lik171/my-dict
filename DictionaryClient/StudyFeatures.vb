Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Speech.Synthesis
Imports System.Text
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 学习增强功能：生词本/间隔复习、单词测验、统计看板、导入导出备份、朗读与轻量动效。
    ''' 作为 frmMain 的 partial class，直接复用既有的 _username、ShowPage、DoQueryInternal。
    ''' 所有控件由代码创建，不改动 Designer 的既有布局。
    ''' </summary>
    Partial Public Class frmMain

        Private navStudy As Button = Nothing
        Private navQuiz As Button = Nothing
        Private navStats As Button = Nothing

        Private pnlStudy As Panel = Nothing
        Private pnlQuiz As Panel = Nothing
        Private pnlStats As Panel = Nothing

        Private dgvStudy As DataGridView = Nothing
        Private _studyRows As New List(Of String())()
        Private lblStudyHint As Label = Nothing
        Private _studyOnlyToday As Boolean = False

        Private lblQuizQuestion As Label = Nothing
        Private lblQuizProgress As Label = Nothing
        Private lblQuizScore As Label = Nothing
        Private lblQuizFeedback As Label = Nothing
        Private _quizOptions(3) As Button
        Private _btnQuizStart As Button = Nothing
        Private _btnQuizNext As Button = Nothing
        Private _btnModeEn2Zh As Button = Nothing
        Private _btnModeZh2En As Button = Nothing
        Private _quizWords As New List(Of String())()
        Private _quizIndex As Integer = 0
        Private _quizScore As Integer = 0
        Private _quizMode As String = "en2zh"
        Private _quizAnswered As Boolean = False
        Private _quizCorrectWord As String = ""

        Private lblStatTotal As Label = Nothing
        Private lblStatUnique As Label = Nothing
        Private lblStatPersonal As Label = Nothing
        Private lblStatToday As Label = Nothing
        Private dgvStats As DataGridView = Nothing
        Private pnlChart As Panel = Nothing
        Private _chartRows As New List(Of String())()

        Private _btnSpeak As Button = Nothing
        Private _btnImport As Button = Nothing
        Private _btnExport As Button = Nothing
        Private _btnBackup As Button = Nothing

        Private _pageAnim As Timer = Nothing
        Private _animPanel As Panel = Nothing
        Private _animStep As Integer = 0
        Private _flashAnim As Timer = Nothing
        Private _flashStep As Integer = 0

        Private ReadOnly Accent As Color = Color.FromArgb(47, 96, 150)
        Private ReadOnly AccentLight As Color = Color.FromArgb(232, 241, 250)
        Private ReadOnly GoodColor As Color = Color.FromArgb(214, 244, 220)
        Private ReadOnly BadColor As Color = Color.FromArgb(250, 222, 214)

        ''' <summary>由 frmMain 构造函数调用，创建全部增强控件。</summary>
        Friend Sub InitStudyFeatures()
            CreateStudyNav()
            CreateStudyPage()
            CreateQuizPage()
            CreateStatsPage()
            CreateUtilityButtons()
            CreateAnimationTimers()
        End Sub

        ' ==================== 导航与页面骨架 ====================

        Private Function MakeNavButton(text As String, y As Integer) As Button
            Dim b As New Button()
            b.Text = text
            b.Size = New Size(180, 48)
            b.Location = New Point(0, y)
            b.Font = New Font("Microsoft YaHei", 11.0!)
            b.ForeColor = NavIdle
            b.BackColor = Color.Transparent
            b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = 0
            b.TextAlign = ContentAlignment.MiddleLeft
            b.UseVisualStyleBackColor = False
            pnlNav.Controls.Add(b)
            AddHandler b.MouseEnter, AddressOf Nav_MouseEnter
            AddHandler b.MouseLeave, AddressOf Nav_MouseLeave
            Return b
        End Function

        Private Sub CreateStudyNav()
            navStudy = MakeNavButton("生词本", 296)
            navQuiz = MakeNavButton("单词测验", 344)
            navStats = MakeNavButton("学习统计", 392)
            AddHandler navStudy.Click, AddressOf navStudy_Click
            AddHandler navQuiz.Click, AddressOf navQuiz_Click
            AddHandler navStats.Click, AddressOf navStats_Click
        End Sub

        Private Function MakePagePanel() As Panel
            Dim p As New Panel()
            p.Location = New Point(0, 72)
            p.Size = New Size(720, 528)
            p.BackColor = Color.White
            p.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                       AnchorStyles.Left Or AnchorStyles.Right
            pnlContent.Controls.Add(p)
            Return p
        End Function

        Private Function MakeButton(text As String, x As Integer, y As Integer,
                                    w As Integer, h As Integer, primary As Boolean) As Button
            Dim b As New Button()
            b.Text = text
            b.Location = New Point(x, y)
            b.Size = New Size(w, h)
            b.Font = New Font("Microsoft YaHei", 9.5!)
            b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = If(primary, 0, 1)
            b.BackColor = If(primary, NavInk, Color.White)
            b.ForeColor = If(primary, Color.White, NavInk)
            b.Cursor = Cursors.Hand
            AddHandler b.MouseEnter, AddressOf Button_MouseEnter
            AddHandler b.MouseLeave, AddressOf Button_MouseLeave
            Return b
        End Function

        ''' <summary>供 frmMain.ShowPage 调用：同步新导航按钮的选中态。</summary>
        Friend Sub HighlightStudyNav(page As String)
            If navStudy Is Nothing Then Return
            Dim sel As Button = If(page = "study", navStudy,
                                   If(page = "quiz", navQuiz,
                                      If(page = "stats", navStats,
                                         If(page = "exam", navExam,
                                            If(page = "goal", navGoal, Nothing)))))
            For Each b As Button In New Button() {navStudy, navQuiz, navStats, navExam, navGoal}
                Dim active As Boolean = (b Is sel)
                b.BackColor = If(active, NavInk, Color.Transparent)
                b.ForeColor = If(active, Color.White, NavIdle)
            Next
        End Sub

        ''' <summary>供 frmMain.ShowPage 调用：切换三个新页面的可见性。</summary>
        Friend Sub SetStudyPageVisibility(page As String)
            If pnlStudy Is Nothing Then Return
            pnlStudy.Visible = (page = "study")
            pnlQuiz.Visible = (page = "quiz")
            pnlStats.Visible = (page = "stats")
            pnlExam.Visible = (page = "exam")
            pnlGoal.Visible = (page = "goal")
        End Sub

        ''' <summary>供 frmMain.ShowPage 调用：进入页面时加载数据并播放轻量动效。</summary>
        Friend Sub LoadStudyPage(page As String)
            Select Case page
                Case "study"
                    LoadStudy()
                Case "quiz"
                    ResetQuiz()
                Case "stats"
                    LoadStats()
                Case "exam"
                    LoadExamList()
                Case "goal"
                    LoadGoal()
            End Select
            AnimatePage(page)
        End Sub

        Private Sub AnimatePage(page As String)
            If _pageAnim Is Nothing Then Return
            Dim target As Panel = If(page = "study", pnlStudy,
                                     If(page = "quiz", pnlQuiz,
                                        If(page = "stats", pnlStats,
                                           If(page = "exam", pnlExam,
                                              If(page = "goal", pnlGoal, Nothing)))))
            If target Is Nothing Then Return
            _animPanel = target
            _animStep = 0
            target.Left = 16
            _pageAnim.Start()
        End Sub

        Private Sub PageAnim_Tick(sender As Object, e As EventArgs)
            _animStep += 1
            If _animPanel IsNot Nothing Then
                Dim offset As Integer = Math.Max(0, 16 - _animStep * 4)
                _animPanel.Left = offset
                Dim t As Integer = Math.Min(255, 235 + _animStep * 5)
                _animPanel.BackColor = Color.FromArgb(255, t, t, t)
            End If
            If _animStep >= 5 Then _pageAnim.Stop()
        End Sub

        Private Sub CreateAnimationTimers()
            _pageAnim = New Timer()
            _pageAnim.Interval = 28
            AddHandler _pageAnim.Tick, AddressOf PageAnim_Tick

            _flashAnim = New Timer()
            _flashAnim.Interval = 45
            AddHandler _flashAnim.Tick, AddressOf FlashAnim_Tick
        End Sub

        Private Sub Nav_MouseEnter(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            If b.BackColor = Color.Transparent Then b.BackColor = Color.FromArgb(38, 68, 110)
        End Sub

        Private Sub Nav_MouseLeave(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            If b.BackColor <> NavInk Then b.BackColor = Color.Transparent
        End Sub

        Private Sub Button_MouseEnter(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            If b.BackColor = NavInk Then
                b.BackColor = Accent
            Else
                b.BackColor = AccentLight
            End If
        End Sub

        Private Sub Button_MouseLeave(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            Dim isPrimary As Boolean = (b Is _btnQuizStart OrElse b Is _btnQuizNext)
            b.BackColor = If(isPrimary, NavInk, Color.White)
        End Sub

        ' ==================== 生词本 / 复习计划 ====================

        Private Sub CreateStudyPage()
            pnlStudy = MakePagePanel()

            Dim title As New Label()
            title.Text = "生词本 · 间隔复习"
            title.Font = New Font("Microsoft YaHei", 16.0!, FontStyle.Bold)
            title.ForeColor = NavInk
            title.Location = New Point(24, 16)
            title.AutoSize = True
            pnlStudy.Controls.Add(title)

            lblStudyHint = New Label()
            lblStudyHint.Text = "查过的词可加入这里，按 1/2/4/7/15/30 天安排复习。"
            lblStudyHint.Font = New Font("Microsoft YaHei", 9.5!)
            lblStudyHint.ForeColor = Muted
            lblStudyHint.Location = New Point(24, 48)
            lblStudyHint.Size = New Size(672, 28)
            pnlStudy.Controls.Add(lblStudyHint)

            Dim bAdd As Button = MakeButton("＋ 加入当前词", 24, 82, 120, 32, True)
            AddHandler bAdd.Click, AddressOf btnStudyAdd_Click
            pnlStudy.Controls.Add(bAdd)

            Dim bToday As Button = MakeButton("只看今日复习", 152, 82, 120, 32, False)
            AddHandler bToday.Click, AddressOf btnStudyToday_Click
            pnlStudy.Controls.Add(bToday)

            Dim bReview As Button = MakeButton("开始复习", 280, 82, 100, 32, False)
            AddHandler bReview.Click, AddressOf btnStudyReview_Click
            pnlStudy.Controls.Add(bReview)

            Dim bRemove As Button = MakeButton("移除选中", 388, 82, 100, 32, False)
            AddHandler bRemove.Click, AddressOf btnStudyRemove_Click
            pnlStudy.Controls.Add(bRemove)

            dgvStudy = New DataGridView()
            dgvStudy.Location = New Point(24, 126)
            dgvStudy.Size = New Size(672, 372)
            dgvStudy.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                              AnchorStyles.Left Or AnchorStyles.Right
            dgvStudy.BackgroundColor = Color.White
            dgvStudy.BorderStyle = BorderStyle.FixedSingle
            dgvStudy.AllowUserToAddRows = False
            dgvStudy.AllowUserToDeleteRows = False
            dgvStudy.ReadOnly = True
            dgvStudy.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            dgvStudy.Font = New Font("Microsoft YaHei", 9.0!)
            For Each col As String In New String() {"单词", "音标", "中文释义", "复习盒", "到期日", "掌握度", "正确", "错误"}
                dgvStudy.Columns.Add(col.Replace(" ", ""), col)
            Next
            dgvStudy.Columns(0).FillWeight = 15
            dgvStudy.Columns(1).FillWeight = 12
            dgvStudy.Columns(2).FillWeight = 37
            dgvStudy.Columns(3).FillWeight = 8
            dgvStudy.Columns(4).FillWeight = 13
            dgvStudy.Columns(5).FillWeight = 8
            dgvStudy.Columns(6).FillWeight = 7
            dgvStudy.Columns(7).FillWeight = 7
            dgvStudy.VirtualMode = True
            AddHandler dgvStudy.CellValueNeeded, AddressOf Study_CellValueNeeded
            pnlStudy.Controls.Add(dgvStudy)
        End Sub

        Private Sub Study_CellValueNeeded(sender As Object, e As DataGridViewCellValueEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _studyRows.Count Then Return
            Dim row As String() = _studyRows(e.RowIndex)
            If e.ColumnIndex >= 0 AndAlso e.ColumnIndex < row.Length Then
                e.Value = row(e.ColumnIndex)
            End If
        End Sub

        Private Sub LoadStudy()
            Dim lines As List(Of String) = TcpHelper.Send("STUDYLIST" & ControlChars.Tab & _username)
            _studyRows.Clear()
            If lines.Count > 0 AndAlso lines(0).StartsWith("ERR", StringComparison.OrdinalIgnoreCase) Then
                lblStudyHint.Text = lines(0)
            Else
                Dim today As String = DateTime.Now.ToString("yyyy-MM-dd")
                For Each line As String In lines
                    If line.StartsWith("CARD" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If _studyOnlyToday AndAlso p.Length > 5 AndAlso String.CompareOrdinal(p(5), today) > 0 Then Continue For
                        Dim box As String = If(p.Length > 4, p(4), "0")
                        Dim stars As String = New String("★"c, Math.Min(5, IntTry(p, 6))) &
                                              New String("☆"c, 5 - Math.Min(5, IntTry(p, 6)))
                        _studyRows.Add(New String() {
                            F(p, 1), F(p, 2), F(p, 3), box, F(p, 5), stars,
                            F(p, 7), F(p, 8)})
                    End If
                Next
                lblStudyHint.Text = If(_studyOnlyToday, "今日待复习 ", "生词本共 ") &
                    _studyRows.Count.ToString() & " 条 · 复习间隔 1/2/4/7/15/30 天 · 答错会回到第 1 天"
            End If
            dgvStudy.CurrentCell = Nothing
            dgvStudy.RowCount = _studyRows.Count
            dgvStudy.Invalidate()
        End Sub

        Private Shared Function F(parts As String(), index As Integer) As String
            If index >= parts.Length Then Return ""
            Dim s As String = parts(index)
            Return If(s = "-", "", s)
        End Function

        Private Shared Function IntTry(parts As String(), index As Integer) As Integer
            Dim n As Integer = 0
            If index < parts.Length Then Integer.TryParse(parts(index), n)
            Return n
        End Function

        Private Sub btnStudyAdd_Click(sender As Object, e As EventArgs)
            Dim word As String = txtWord.Text.Trim()
            If word.Length = 0 Then
                MessageBox.Show("请先在查词页查询一个单词。", "加入生词本",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim v As New EntryView()
            ' 从当前详情区读取已展示的内容，避免重复请求。
            v.Word = word
            v.Phonetic = lblPhonetic.Text.Trim("["c, "]"c)
            v.Chinese = txtChinese.Text.Trim()
            v.English = txtEnglish.Text.Trim()
            v.Phrases = txtPhrases.Text.Trim()
            v.Example = txtExample.Text.Trim()
            If v.Chinese.Length = 0 OrElse v.Chinese.StartsWith("词库中还没有", StringComparison.Ordinal) Then
                MessageBox.Show("当前词条没有可用释义，无法加入生词本。", "加入生词本",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim req As String = String.Join(ControlChars.Tab.ToString(),
                "ADD", _username, v.Word, v.Chinese, v.Phonetic, v.English, v.Phrases, v.Example)
            Dim lines As List(Of String) = TcpHelper.Send(req)
            If lines.Count > 0 Then
                MessageBox.Show(lines(0), "加入生词本", MessageBoxButtons.OK, MessageBoxIcon.Information)
                LoadStudy()
            End If
        End Sub

        Private Sub btnStudyToday_Click(sender As Object, e As EventArgs)
            _studyOnlyToday = Not _studyOnlyToday
            LoadStudy()
        End Sub

        Private Sub btnStudyReview_Click(sender As Object, e As EventArgs)
            If _studyRows.Count = 0 Then
                MessageBox.Show("生词本还是空的，先加入几个词吧。", "开始复习",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            StartQuiz()
        End Sub

        Private Sub btnStudyRemove_Click(sender As Object, e As EventArgs)
            If dgvStudy.CurrentRow Is Nothing Then Return
            Dim idx As Integer = dgvStudy.CurrentRow.Index
            If idx < 0 OrElse idx >= _studyRows.Count Then Return
            Dim word As String = _studyRows(idx)(0)
            Dim lines As List(Of String) = TcpHelper.Send(
                "STUDYREMOVE" & ControlChars.Tab & _username & ControlChars.Tab & word)
            If lines.Count > 0 Then MessageBox.Show(lines(0), "生词本",
                                                    MessageBoxButtons.OK, MessageBoxIcon.Information)
            LoadStudy()
        End Sub

        ' ==================== 单词测验 ====================

        Private Sub CreateQuizPage()
            pnlQuiz = MakePagePanel()

            Dim title As New Label()
            title.Text = "单词测验"
            title.Font = New Font("Microsoft YaHei", 16.0!, FontStyle.Bold)
            title.ForeColor = NavInk
            title.Location = New Point(24, 16)
            title.AutoSize = True
            pnlQuiz.Controls.Add(title)

            _btnModeEn2Zh = MakeButton("英译汉", 24, 58, 90, 30, True)
            _btnModeZh2En = MakeButton("汉译英", 122, 58, 90, 30, False)
            AddHandler _btnModeEn2Zh.Click, AddressOf btnMode_Click
            AddHandler _btnModeZh2En.Click, AddressOf btnMode_Click
            pnlQuiz.Controls.Add(_btnModeEn2Zh)
            pnlQuiz.Controls.Add(_btnModeZh2En)

            lblQuizQuestion = New Label()
            lblQuizQuestion.Text = "点击「开始测验」从生词本抽题"
            lblQuizQuestion.Font = New Font("Microsoft YaHei", 17.0!, FontStyle.Bold)
            lblQuizQuestion.ForeColor = NavInk
            lblQuizQuestion.Location = New Point(24, 108)
            lblQuizQuestion.Size = New Size(672, 64)
            lblQuizQuestion.TextAlign = ContentAlignment.MiddleCenter
            pnlQuiz.Controls.Add(lblQuizQuestion)

            For i As Integer = 0 To 3
                Dim b As Button = MakeButton("", 24 + (i Mod 2) * 342,
                                             190 + (i \ 2) * 62, 330, 50, False)
                b.Font = New Font("Microsoft YaHei", 11.0!)
                b.Tag = i
                AddHandler b.Click, AddressOf QuizOption_Click
                _quizOptions(i) = b
                pnlQuiz.Controls.Add(b)
            Next

            lblQuizFeedback = New Label()
            lblQuizFeedback.Text = ""
            lblQuizFeedback.Font = New Font("Microsoft YaHei", 11.0!)
            lblQuizFeedback.Location = New Point(24, 320)
            lblQuizFeedback.Size = New Size(672, 40)
            lblQuizFeedback.TextAlign = ContentAlignment.MiddleCenter
            pnlQuiz.Controls.Add(lblQuizFeedback)

            lblQuizProgress = New Label()
            lblQuizProgress.Text = "进度 0 / 0"
            lblQuizProgress.Font = New Font("Microsoft YaHei", 9.5!)
            lblQuizProgress.ForeColor = Muted
            lblQuizProgress.Location = New Point(24, 372)
            lblQuizProgress.Size = New Size(300, 26)
            pnlQuiz.Controls.Add(lblQuizProgress)

            lblQuizScore = New Label()
            lblQuizScore.Text = "得分 0"
            lblQuizScore.Font = New Font("Microsoft YaHei", 9.5!)
            lblQuizScore.ForeColor = Muted
            lblQuizScore.Location = New Point(390, 372)
            lblQuizScore.Size = New Size(300, 26)
            lblQuizScore.TextAlign = ContentAlignment.MiddleRight
            pnlQuiz.Controls.Add(lblQuizScore)

            _btnQuizStart = MakeButton("开始测验", 24, 424, 120, 38, True)
            _btnQuizNext = MakeButton("下一题", 152, 424, 100, 38, False)
            AddHandler _btnQuizStart.Click, AddressOf btnQuizStart_Click
            AddHandler _btnQuizNext.Click, AddressOf btnQuizNext_Click
            pnlQuiz.Controls.Add(_btnQuizStart)
            pnlQuiz.Controls.Add(_btnQuizNext)
            _btnQuizNext.Enabled = False
        End Sub

        Private Sub btnMode_Click(sender As Object, e As EventArgs)
            _quizMode = If(sender Is _btnModeZh2En, "zh2en", "en2zh")
            _btnModeEn2Zh.BackColor = If(_quizMode = "en2zh", NavInk, Color.White)
            _btnModeEn2Zh.ForeColor = If(_quizMode = "en2zh", Color.White, NavInk)
            _btnModeZh2En.BackColor = If(_quizMode = "zh2en", NavInk, Color.White)
            _btnModeZh2En.ForeColor = If(_quizMode = "zh2en", Color.White, NavInk)
            ResetQuiz()
        End Sub

        Private Sub ResetQuiz()
            _quizWords.Clear()
            _quizIndex = 0
            _quizScore = 0
            _quizAnswered = False
            lblQuizQuestion.Text = "点击「开始测验」从生词本抽题"
            lblQuizFeedback.Text = ""
            lblQuizFeedback.BackColor = Color.Transparent
            lblQuizProgress.Text = "进度 0 / 0"
            lblQuizScore.Text = "得分 0"
            For Each b As Button In _quizOptions
                b.Text = ""
                b.Enabled = False
            Next
            _btnQuizStart.Enabled = True
            _btnQuizNext.Enabled = False
        End Sub

        Private Sub StartQuiz()
            Dim lines As List(Of String) = TcpHelper.Send("STUDYLIST" & ControlChars.Tab & _username)
            _quizWords.Clear()
            For Each line As String In lines
                If line.StartsWith("CARD" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = line.Split(ControlChars.Tab)
                    Dim cn As String = F(p, 3)
                    If cn.Length > 0 Then _quizWords.Add(New String() {F(p, 1), F(p, 2), cn})
                End If
            Next
            If _quizWords.Count < 4 Then
                MessageBox.Show("至少需要 4 个带中文释义的生词才能测验。", "单词测验",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            ' Fisher-Yates 洗牌，纯本地，不加任何依赖。
            Dim rnd As New Random()
            For i As Integer = _quizWords.Count - 1 To 1 Step -1
                Dim j As Integer = rnd.Next(i + 1)
                Dim tmp As String() = _quizWords(i)
                _quizWords(i) = _quizWords(j)
                _quizWords(j) = tmp
            Next
            If _quizWords.Count > 10 Then _quizWords.RemoveRange(10, _quizWords.Count - 10)

            _quizIndex = 0
            _quizScore = 0
            _btnQuizStart.Enabled = False
            ShowQuizQuestion()
        End Sub

        Private Sub ShowQuizQuestion()
            If _quizIndex >= _quizWords.Count Then
                lblQuizQuestion.Text = "测验完成！得分 " & _quizScore.ToString() & " / " & _quizWords.Count.ToString()
                lblQuizFeedback.Text = "答错的词已回到复习盒第 1 天，明天再见。"
                lblQuizFeedback.BackColor = AccentLight
                For Each b As Button In _quizOptions
                    b.Enabled = False
                    b.Text = ""
                Next
                _btnQuizNext.Enabled = False
                _btnQuizStart.Enabled = True
                Return
            End If

            Dim current As String() = _quizWords(_quizIndex)
            _quizCorrectWord = current(2)
            lblQuizQuestion.Text = If(_quizMode = "en2zh",
                "【" & current(0) & "】的中文释义是？",
                "【" & Truncate(current(2), 18) & "】对应的英文单词是？")

            Dim options As New List(Of String)()
            options.Add(_quizCorrectWord)
            Dim rnd As New Random()
            Dim guard As Integer = 0
            While options.Count < 4 AndAlso guard < 200
                guard += 1
                Dim candidate As String = _quizWords(rnd.Next(_quizWords.Count))(
                    If(_quizMode = "en2zh", 2, 0))
                If candidate <> _quizCorrectWord AndAlso Not options.Contains(candidate) Then
                    options.Add(candidate)
                End If
            End While
            While options.Count < 4
                options.Add("（备选 " & options.Count.ToString() & "）")
            End While
            For i As Integer = options.Count - 1 To 1 Step -1
                Dim j As Integer = rnd.Next(i + 1)
                Dim t As String = options(i)
                options(i) = options(j)
                options(j) = t
            Next

            For i As Integer = 0 To 3
                _quizOptions(i).Text = Truncate(options(i), 26)
                _quizOptions(i).Enabled = True
                _quizOptions(i).BackColor = Color.White
            Next
            lblQuizFeedback.Text = ""
            lblQuizFeedback.BackColor = Color.Transparent
            lblQuizProgress.Text = "进度 " & (_quizIndex + 1).ToString() & " / " & _quizWords.Count.ToString()
            lblQuizScore.Text = "得分 " & _quizScore.ToString()
            _quizAnswered = False
            _btnQuizNext.Enabled = False
        End Sub

        Private Shared Function Truncate(s As String, maxLen As Integer) As String
            If String.IsNullOrEmpty(s) Then Return ""
            Dim plain As String = s.Replace(ControlChars.Tab, " ").Trim()
            If plain.Length > maxLen Then Return plain.Substring(0, maxLen) & "…"
            Return plain
        End Function

        Private Sub QuizOption_Click(sender As Object, e As EventArgs)
            If _quizAnswered Then Return
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            Dim picked As String = b.Text.TrimEnd("…"c)
            Dim correct As Boolean = (picked = Truncate(_quizCorrectWord, 26).TrimEnd("…"c) OrElse
                                      b.Text = Truncate(_quizCorrectWord, 26))
            _quizAnswered = True

            If correct Then _quizScore += 1
            lblQuizScore.Text = "得分 " & _quizScore.ToString()
            lblQuizFeedback.Text = If(correct, "✔ 答对了！复习盒升级", "✘ 答错了，明天再练一次")
            FlashFeedback(correct)

            Dim word As String = _quizWords(_quizIndex)(0)
            TcpHelper.Send("STUDYREVIEW" & ControlChars.Tab & _username & ControlChars.Tab &
                           word & ControlChars.Tab & If(correct, "1", "0"))
            For Each opt As Button In _quizOptions
                opt.Enabled = False
            Next
            _btnQuizNext.Enabled = True
        End Sub

        Private Sub btnQuizStart_Click(sender As Object, e As EventArgs)
            StartQuiz()
        End Sub

        Private Sub btnQuizNext_Click(sender As Object, e As EventArgs)
            _quizIndex += 1
            ShowQuizQuestion()
        End Sub

        Private Sub FlashFeedback(correct As Boolean)
            lblQuizFeedback.BackColor = If(correct, GoodColor, BadColor)
            _flashStep = 0
            _flashAnim.Start()
        End Sub

        Private Sub FlashAnim_Tick(sender As Object, e As EventArgs)
            _flashStep += 1
            If _flashStep >= 8 Then
                _flashAnim.Stop()
                lblQuizFeedback.BackColor = Color.Transparent
                Return
            End If
            Dim alpha As Integer = Math.Max(0, 255 - _flashStep * 30)
            Dim baseColor As Color = If(lblQuizFeedback.Text.StartsWith("✔"), GoodColor, BadColor)
            lblQuizFeedback.BackColor = Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B)
        End Sub

        Private Sub navStudy_Click(sender As Object, e As EventArgs)
            ShowPage("study")
        End Sub

        Private Sub navQuiz_Click(sender As Object, e As EventArgs)
            ShowPage("quiz")
        End Sub

        Private Sub navStats_Click(sender As Object, e As EventArgs)
            ShowPage("stats")
        End Sub

        ' ==================== 统计看板 ====================

        Private Sub CreateStatsPage()
            pnlStats = MakePagePanel()

            ' 顶部四个指标卡（页面标题由主窗体头部统一显示，不再重复）
            lblStatTotal = MakeMetric("累计查询", 24)
            lblStatUnique = MakeMetric("独立词数", 190)
            lblStatPersonal = MakeMetric("生词本", 356)
            lblStatToday = MakeMetric("今日查询", 522)

            ' 左侧：高频词表格，铺满可用宽度的 58%，无老式边框
            dgvStats = New DataGridView()
            dgvStats.Location = New Point(24, 122)
            dgvStats.Size = New Size(390, 320)
            dgvStats.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left
            dgvStats.BackgroundColor = Color.White
            dgvStats.BorderStyle = BorderStyle.None
            dgvStats.AllowUserToAddRows = False
            dgvStats.RowHeadersVisible = False
            dgvStats.ReadOnly = True
            dgvStats.Font = New Font("Microsoft YaHei", 9.5!)
            dgvStats.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            dgvStats.Columns.Add("colTopWord", "高频词")
            dgvStats.Columns.Add("colTopCount", "次数")
            dgvStats.Columns.Add("colTopDate", "最后查询")
            dgvStats.Columns(0).Width = 130
            dgvStats.Columns(1).Width = 80
            dgvStats.Columns(2).AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            pnlStats.Controls.Add(dgvStats)

            ' 右侧：柱状图卡，贴合右边缘
            pnlChart = New Panel()
            pnlChart.Location = New Point(430, 122)
            pnlChart.Size = New Size(266, 320)
            pnlChart.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Right
            pnlChart.BackColor = Color.FromArgb(248, 246, 240)
            AddHandler pnlChart.Paint, AddressOf Chart_Paint
            pnlStats.Controls.Add(pnlChart)

            _btnExport = MakeButton("导出 CSV", 24, 456, 104, 32, False)
            _btnImport = MakeButton("导入词库", 138, 456, 104, 32, False)
            _btnBackup = MakeButton("备份数据", 252, 456, 104, 32, False)
            AddHandler _btnExport.Click, AddressOf btnExport_Click
            AddHandler _btnImport.Click, AddressOf btnImport_Click
            AddHandler _btnBackup.Click, AddressOf btnBackup_Click
            pnlStats.Controls.Add(_btnExport)
            pnlStats.Controls.Add(_btnImport)
            pnlStats.Controls.Add(_btnBackup)
        End Sub

        Private Function MakeMetric(label As String, x As Integer) As Label
            Dim card As New Panel()
            card.Location = New Point(x, 20)
            card.Size = New Size(150, 82)
            card.BackColor = Color.FromArgb(248, 246, 240)
            pnlStats.Controls.Add(card)

            Dim cap As New Label()
            cap.Text = label
            cap.Font = New Font("Microsoft YaHei", 9.5!)
            cap.ForeColor = Muted
            cap.Location = New Point(14, 12)
            cap.AutoSize = True
            card.Controls.Add(cap)

            Dim value As New Label()
            value.Text = "0"
            value.Font = New Font("Microsoft YaHei", 20.0!, FontStyle.Bold)
            value.ForeColor = BrandInk
            value.Location = New Point(14, 36)
            value.AutoSize = True
            card.Controls.Add(value)
            Return value
        End Function

        Private Sub LoadStats()
            Dim lines As List(Of String) = TcpHelper.Send("STATS" & ControlChars.Tab & _username)
            If lines.Count = 0 OrElse lines(0).StartsWith("ERR", StringComparison.OrdinalIgnoreCase) Then
                Return
            End If
            Dim p As String() = lines(0).Split(ControlChars.Tab)
            lblStatTotal.Text = F(p, 1)
            lblStatUnique.Text = F(p, 2)
            lblStatPersonal.Text = F(p, 3)
            lblStatToday.Text = F(p, 4)

            _chartRows.Clear()
            dgvStats.Rows.Clear()
            For Each line As String In lines
                If line.StartsWith("TOP" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                    Dim t As String() = line.Split(ControlChars.Tab)
                    Dim w As String = F(t, 1)
                    Dim c As String = F(t, 2)
                    dgvStats.Rows.Add(w, c, F(t, 3))
                    _chartRows.Add(New String() {w, c})
                End If
            Next
            pnlChart.Invalidate()
        End Sub

        Private Sub Chart_Paint(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.Clear(Color.FromArgb(248, 246, 240))
            Dim titleFont As New Font("Microsoft YaHei", 9.5!)
            g.DrawString("高频词 TOP 10", titleFont, New SolidBrush(BrandInk), 14, 12)
            g.DrawLine(New Pen(BrandLine, 1.0!), 14, 34, 250, 34)
            If _chartRows.Count = 0 Then
                g.DrawString("还没有查询记录，查几个词后这里会显示热词分布",
                             titleFont, New SolidBrush(Muted), 14, 130)
                Return
            End If
            Dim max As Integer = 1
            For Each r As String() In _chartRows
                max = Math.Max(max, IntTry(r, 1))
            Next
            Dim barW As Integer = 18
            Dim gap As Integer = 5
            Dim startX As Integer = 12
            For i As Integer = 0 To _chartRows.Count - 1
                Dim h As Integer = CInt(220 * IntTry(_chartRows(i), 1) / max)
                Dim x As Integer = startX + i * (barW + gap)
                Dim y As Integer = 290 - h
                g.FillRectangle(New SolidBrush(BrandTeal), x, y, barW, h)
                g.DrawString(_chartRows(i)(0), titleFont, New SolidBrush(Muted), x - 2, 294)
            Next
        End Sub

        ' ==================== 导入 / 导出 / 备份 / 朗读 ====================

        Private Sub CreateUtilityButtons()
            _btnSpeak = MakeButton("朗读", 24, 496, 72, 26, False)
            AddHandler _btnSpeak.Click, AddressOf btnSpeak_Click
            pnlResultCard.Controls.Add(_btnSpeak)
            _btnSpeak.BringToFront()
        End Sub

        Private Sub btnSpeak_Click(sender As Object, e As EventArgs)
            Dim word As String = lblWordBig.Text.Trim()
            If word.Length = 0 OrElse word = "—" Then Return
            Try
                Dim synth As New SpeechSynthesizer()
                synth.Rate = -1
                synth.SpeakAsync(word)
            Catch ex As Exception
                MessageBox.Show("朗读失败：" & ex.Message, "发音",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            End Try
        End Sub

        Private Sub btnExport_Click(sender As Object, e As EventArgs)
            Dim dlg As New SaveFileDialog()
            dlg.Filter = "CSV 文件|*.csv|文本文件|*.txt"
            dlg.FileName = "我的词库_" & DateTime.Now.ToString("yyyyMMdd") & ".csv"
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Try
                Dim lines As List(Of String) = TcpHelper.Send("LISTPERSONAL" & ControlChars.Tab & _username)
                Dim sb As New StringBuilder()
                sb.AppendLine("单词,音标,中文释义,英文释义,词组搭配,例句")
                For Each line As String In lines
                    If line.StartsWith("WORD" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                        Dim p As String() = line.Split(ControlChars.Tab)
                        Dim cells As New List(Of String)()
                        For i As Integer = 1 To Math.Min(6, p.Length - 1)
                            cells.Add("""" & p(i).Replace("""", """""") & """")
                        Next
                        sb.AppendLine(String.Join(",", cells))
                    End If
                Next
                File.WriteAllText(dlg.FileName, sb.ToString(), New UTF8Encoding(False))
                MessageBox.Show("已导出到：" & dlg.FileName, "导出成功",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show("导出失败：" & ex.Message, "导出",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Sub btnImport_Click(sender As Object, e As EventArgs)
            Dim dlg As New OpenFileDialog()
            dlg.Filter = "文本/CSV|*.txt;*.csv|所有文件|*.*"
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Try
                Dim raw As String = File.ReadAllText(dlg.FileName)
                Dim rows As String() = raw.Split(New Char() {ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                Dim ok As Integer = 0
                Dim fail As Integer = 0
                For Each row As String In rows
                    Dim cells As String() = If(row.Contains(ControlChars.Tab),
                                              row.Split(ControlChars.Tab),
                                              row.Split(","c))
                    If cells.Length < 2 Then Continue For
                    Dim word As String = cells(0).Trim().Trim(""""c)
                    Dim cn As String = If(cells.Length > 2, cells(2), cells(1)).Trim().Trim(""""c)
                    If word.Length = 0 OrElse cn.Length = 0 OrElse word = "单词" Then Continue For
                    Dim ph As String = If(cells.Length > 2, cells(1), "").Trim().Trim(""""c)
                    Dim en As String = If(cells.Length > 4, cells(3), "").Trim().Trim(""""c)
                    Dim req As String = String.Join(ControlChars.Tab.ToString(),
                        "ADD", _username, word, cn, ph, en, "-", "-")
                    Dim res As List(Of String) = TcpHelper.Send(req)
                    If res.Count > 0 AndAlso res(0).StartsWith("OK", StringComparison.OrdinalIgnoreCase) Then
                        ok += 1
                    Else
                        fail += 1
                    End If
                Next
                MessageBox.Show("导入完成：成功 " & ok.ToString() & " 条，失败 " & fail.ToString() & " 条。",
                                "导入结果", MessageBoxButtons.OK, MessageBoxIcon.Information)
                LoadStudy()
            Catch ex As Exception
                MessageBox.Show("导入失败：" & ex.Message, "导入",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Sub btnBackup_Click(sender As Object, e As EventArgs)
            Dim folder As New FolderBrowserDialog()
            folder.Description = "选择备份文件保存位置"
            If folder.ShowDialog() <> DialogResult.OK Then Return
            Try
                Dim lines As List(Of String) = TcpHelper.Send("BACKUP")
                Dim target As String = Path.Combine(folder.SelectedPath,
                                                    "词典备份_" & DateTime.Now.ToString("yyyyMMdd_HHmm"))
                Directory.CreateDirectory(target)
                Dim count As Integer = 0
                For Each line As String In lines
                    If line.StartsWith("FILE" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If p.Length >= 3 Then
                            File.WriteAllBytes(Path.Combine(target, p(1)), Convert.FromBase64String(p(2)))
                            count += 1
                        End If
                    End If
                Next
                MessageBox.Show("已备份 " & count.ToString() & " 个数据文件到：" & target,
                                "备份完成", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show("备份失败：" & ex.Message, "备份",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

    End Class

End Namespace
