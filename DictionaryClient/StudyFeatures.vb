Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Speech.Synthesis
Imports System.Text
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 学习增强功能：生词本/间隔复习、单词测验、导入导出备份、朗读与轻量动效。
    ''' 作为 frmMain 的 partial class，直接复用既有的 _username、ShowPage、DoQueryInternal。
    ''' 所有控件由代码创建，不改动 Designer 的既有布局。
    ''' </summary>
    Partial Public Class frmMain

        Private navStudy As Button = Nothing
        Private navQuiz As Button = Nothing

        Private pnlStudy As Panel = Nothing
        Private pnlQuiz As Panel = Nothing
        Private pnlQuizCard As Panel = Nothing
        Private pnlQuizBar As Panel = Nothing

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

        Private _btnSpeak As Button = Nothing
        Private _btnImport As Button = Nothing
        Private _btnExport As Button = Nothing
        Private _btnBackup As Button = Nothing

        Private _pageAnim As Timer = Nothing
        Private _animPanel As Panel = Nothing
        Private _animStep As Integer = 0
        Private _flashAnim As Timer = Nothing
        Private _flashStep As Integer = 0

        Private ReadOnly AccentLight As Color = Color.FromArgb(226, 244, 240)
        Private ReadOnly GoodFill As Color = Color.FromArgb(46, 164, 124)
        Private ReadOnly BadFill As Color = Color.FromArgb(224, 96, 86)
        Private ReadOnly GoodColor As Color = Color.FromArgb(219, 244, 232)
        Private ReadOnly BadColor As Color = Color.FromArgb(252, 226, 221)

        ''' <summary>由 frmMain 构造函数调用，创建全部增强控件。</summary>
        Friend Sub InitStudyFeatures()
            CreateStudyNav()
            CreateStudyPage()
            CreateQuizPage()
            CreateDictTools()
            CreateUtilityButtons()
            CreateAnimationTimers()
        End Sub

        ' ==================== 导航与页面骨架 ====================

        Private Function MakeNavButton(text As String, y As Integer) As Button
            Dim b As New Button()
            b.Text = text
            b.Size = New Size(180, 40)
            b.Location = New Point(0, y)
            b.Font = New Font("Microsoft YaHei", 10.5!)
            b.ForeColor = NavIdle
            b.BackColor = Color.Transparent
            b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = 0
            b.TextAlign = ContentAlignment.MiddleLeft
            b.Padding = New Padding(26, 0, 0, 0)
            b.UseVisualStyleBackColor = False
            pnlNav.Controls.Add(b)
            AddHandler b.MouseEnter, AddressOf Nav_MouseEnter
            AddHandler b.MouseLeave, AddressOf Nav_MouseLeave
            Return b
        End Function

        Private Sub CreateStudyNav()
            navStudy = MakeNavButton("生词本", 292)
            navQuiz = MakeNavButton("单词测验", 334)
            AddHandler navStudy.Click, AddressOf navStudy_Click
            AddHandler navQuiz.Click, AddressOf navQuiz_Click
        End Sub

        Private Function MakePagePanel() As Panel
            Dim p As New Panel()
            ' 用 Dock 填满内容区，任何 DPI / 窗口尺寸下页面都不会超出可视范围
            p.Dock = DockStyle.Fill
            p.BackColor = Color.FromArgb(250, 250, 247)
            p.Visible = False
            pnlContent.Controls.Add(p)
            p.BringToFront()
            Return p
        End Function

        Private Function MakeButton(text As String, x As Integer, y As Integer,
                                    w As Integer, h As Integer, primary As Boolean) As Button
            Dim b As Button = MakeFlatButton(text, x, y, w, h, primary)
            b.Font = New Font("Microsoft YaHei", 9.5!)
            Return b
        End Function

        ''' <summary>供 frmMain.ShowPage 调用：同步新导航按钮的选中态。</summary>
        Friend Sub HighlightStudyNav(page As String)
            If navStudy Is Nothing Then Return
            Dim sel As Button = If(page = "study", navStudy,
                                   If(page = "quiz", navQuiz,
                                      If(page = "exam", navExam,
                                         If(page = "goal", navGoal, Nothing))))
            For Each b As Button In New Button() {navStudy, navQuiz, navExam, navGoal}
                Dim active As Boolean = (b Is sel)
                b.BackColor = If(active, NavActiveBack, Color.Transparent)
                b.ForeColor = If(active, NavActiveText, NavIdle)
            Next
        End Sub

        ''' <summary>供 frmMain.ShowPage 调用：切换新页面的可见性。</summary>
        Friend Sub SetStudyPageVisibility(page As String)
            If pnlStudy Is Nothing Then Return
            pnlStudy.Visible = (page = "study")
            pnlQuiz.Visible = (page = "quiz")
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
                                        If(page = "exam", pnlExam,
                                           If(page = "goal", pnlGoal, Nothing))))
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
            If b.BackColor = Color.Transparent Then b.BackColor = NavBackSoft
        End Sub

        Private Sub Nav_MouseLeave(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            If b.BackColor <> NavActiveBack Then b.BackColor = Color.Transparent
        End Sub

        ' ==================== 生词本 / 复习计划 ====================

        Private Sub CreateStudyPage()
            pnlStudy = MakePagePanel()

            lblStudyHint = New Label()
            lblStudyHint.Text = "查过的词可加入这里，按 1 / 2 / 4 / 7 / 15 / 30 天安排复习。"
            lblStudyHint.Font = New Font("Microsoft YaHei", 10.0!)
            lblStudyHint.ForeColor = Color.FromArgb(104, 120, 128)
            lblStudyHint.Location = New Point(26, 24)
            lblStudyHint.Size = New Size(660, 26)
            lblStudyHint.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            pnlStudy.Controls.Add(lblStudyHint)

            Dim bAdd As Button = MakeButton("加入当前词", 26, 58, 112, 34, True)
            AddHandler bAdd.Click, AddressOf btnStudyAdd_Click
            pnlStudy.Controls.Add(bAdd)

            Dim bToday As Button = MakeButton("只看今日复习", 146, 58, 118, 34, False)
            AddHandler bToday.Click, AddressOf btnStudyToday_Click
            pnlStudy.Controls.Add(bToday)

            Dim bReview As Button = MakeButton("开始复习", 272, 58, 100, 34, False)
            AddHandler bReview.Click, AddressOf btnStudyReview_Click
            pnlStudy.Controls.Add(bReview)

            Dim bRemove As Button = MakeButton("移除选中", 380, 58, 100, 34, False)
            AddHandler bRemove.Click, AddressOf btnStudyRemove_Click
            pnlStudy.Controls.Add(bRemove)

            dgvStudy = New DataGridView()
            dgvStudy.Location = New Point(26, 106)
            dgvStudy.Size = New Size(668, 394)
            dgvStudy.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                              AnchorStyles.Left Or AnchorStyles.Right
            dgvStudy.BackgroundColor = Color.White
            dgvStudy.BorderStyle = BorderStyle.None
            dgvStudy.AllowUserToAddRows = False
            dgvStudy.AllowUserToDeleteRows = False
            dgvStudy.ReadOnly = True
            dgvStudy.SelectionMode = DataGridViewSelectionMode.FullRowSelect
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
                    _studyRows.Count.ToString() & " 条 · 复习间隔 1 / 2 / 4 / 7 / 15 / 30 天 · 答错会回到第 1 天"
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
            ShowPage("quiz")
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

            Dim hint As New Label()
            hint.Text = "从生词本抽 10 个词，四选一作答；答错的词会自动回到复习盒第 1 天。"
            hint.Font = New Font("Microsoft YaHei", 9.5!)
            hint.ForeColor = Color.FromArgb(122, 138, 146)
            hint.Location = New Point(26, 26)
            hint.AutoSize = True
            pnlQuiz.Controls.Add(hint)

            _btnModeEn2Zh = MakeFlatButton("英译汉", 720 - 24 - 176, 20, 84, 32, True)
            _btnModeZh2En = MakeFlatButton("汉译英", 720 - 24 - 88, 20, 84, 32, False)
            _btnModeEn2Zh.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            _btnModeZh2En.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            AddHandler _btnModeEn2Zh.Click, AddressOf btnMode_Click
            AddHandler _btnModeZh2En.Click, AddressOf btnMode_Click
            pnlQuiz.Controls.Add(_btnModeEn2Zh)
            pnlQuiz.Controls.Add(_btnModeZh2En)

            pnlQuizCard = New Panel()
            pnlQuizCard.Location = New Point(24, 66)
            pnlQuizCard.Size = New Size(672, 438)
            pnlQuizCard.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                                 AnchorStyles.Left Or AnchorStyles.Right
            pnlQuizCard.BackColor = Color.White
            AddHandler pnlQuizCard.Paint, AddressOf QuizCard_Paint
            pnlQuiz.Controls.Add(pnlQuizCard)

            Dim tbl As New TableLayoutPanel()
            tbl.Dock = DockStyle.Fill
            tbl.ColumnCount = 1
            tbl.RowCount = 3
            tbl.Padding = New Padding(18, 12, 18, 10)
            tbl.RowStyles.Add(New RowStyle(SizeType.Absolute, 76))
            tbl.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            tbl.RowStyles.Add(New RowStyle(SizeType.Absolute, 96))
            pnlQuizCard.Controls.Add(tbl)

            lblQuizQuestion = New Label()
            lblQuizQuestion.Text = "点击「开始测验」从生词本抽题"
            lblQuizQuestion.Font = New Font("Microsoft YaHei", 17.0!, FontStyle.Bold)
            lblQuizQuestion.ForeColor = BrandInk
            lblQuizQuestion.Dock = DockStyle.Fill
            lblQuizQuestion.TextAlign = ContentAlignment.MiddleCenter
            lblQuizQuestion.Padding = New Padding(10, 0, 10, 0)
            tbl.Controls.Add(lblQuizQuestion, 0, 0)

            Dim optGrid As New TableLayoutPanel()
            optGrid.Dock = DockStyle.Fill
            optGrid.ColumnCount = 2
            optGrid.RowCount = 2
            optGrid.Padding = New Padding(10, 0, 10, 0)
            optGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
            optGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
            optGrid.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
            optGrid.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
            tbl.Controls.Add(optGrid, 0, 1)

            For i As Integer = 0 To 3
                Dim b As Button = MakeFlatButton("", 0, 0, 100, 64, False)
                ' 只横向拉伸、纵向保持 64 高并居中，窗口再大也不会出现巨大的空按钮
                b.Anchor = AnchorStyles.Left Or AnchorStyles.Right
                b.Size = New Size(300, 64)
                b.Margin = New Padding(9, 6, 9, 6)
                b.Font = New Font("Microsoft YaHei", 11.0!)
                b.TextAlign = ContentAlignment.MiddleLeft
                b.Padding = New Padding(18, 0, 0, 0)
                b.Tag = i
                b.Enabled = False
                AddHandler b.Click, AddressOf QuizOption_Click
                _quizOptions(i) = b
                optGrid.Controls.Add(b, i Mod 2, i \ 2)
            Next

            Dim bottom As New Panel()
            bottom.Dock = DockStyle.Fill
            tbl.Controls.Add(bottom, 0, 2)

            lblQuizProgress = New Label()
            lblQuizProgress.Text = "第 0 / 0 题"
            lblQuizProgress.Font = New Font("Microsoft YaHei", 9.0!)
            lblQuizProgress.ForeColor = Color.FromArgb(122, 138, 146)
            lblQuizProgress.AutoSize = True
            lblQuizProgress.Location = New Point(6, 2)
            bottom.Controls.Add(lblQuizProgress)

            lblQuizScore = New Label()
            lblQuizScore.Text = "得分 0"
            lblQuizScore.Font = New Font("Microsoft YaHei", 9.0!, FontStyle.Bold)
            lblQuizScore.ForeColor = BrandTealDark
            lblQuizScore.Size = New Size(120, 22)
            lblQuizScore.TextAlign = ContentAlignment.MiddleRight
            lblQuizScore.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            lblQuizScore.Location = New Point(500, 2)
            bottom.Controls.Add(lblQuizScore)

            pnlQuizBar = New Panel()
            pnlQuizBar.Location = New Point(6, 22)
            pnlQuizBar.Size = New Size(600, 8)
            pnlQuizBar.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            AddHandler pnlQuizBar.Paint, AddressOf QuizBar_Paint
            bottom.Controls.Add(pnlQuizBar)

            lblQuizFeedback = New Label()
            lblQuizFeedback.Text = ""
            lblQuizFeedback.Font = New Font("Microsoft YaHei", 10.0!, FontStyle.Bold)
            lblQuizFeedback.ForeColor = BrandInk
            lblQuizFeedback.Location = New Point(6, 34)
            lblQuizFeedback.Size = New Size(600, 22)
            lblQuizFeedback.TextAlign = ContentAlignment.MiddleCenter
            lblQuizFeedback.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            bottom.Controls.Add(lblQuizFeedback)

            _btnQuizStart = MakeButton("开始测验", 0, 60, 118, 32, True)
            _btnQuizNext = MakeButton("下一题", 0, 60, 100, 32, False)
            AddHandler _btnQuizStart.Click, AddressOf btnQuizStart_Click
            AddHandler _btnQuizNext.Click, AddressOf btnQuizNext_Click
            bottom.Controls.Add(_btnQuizStart)
            bottom.Controls.Add(_btnQuizNext)
            _btnQuizNext.Enabled = False

            AddHandler pnlQuiz.Resize, Sub(s3, e3) LayoutQuizPage()
            LayoutQuizPage()

            AddHandler bottom.Resize, Sub(s, ev)
                                          Dim w As Integer = bottom.Width
                                          lblQuizScore.Left = Math.Max(0, w - lblQuizScore.Width)
                                          pnlQuizBar.Width = Math.Max(60, w - 12)
                                          lblQuizFeedback.Width = Math.Max(60, w - 12)
                                          Dim total As Integer = _btnQuizStart.Width + 10 + _btnQuizNext.Width
                                          Dim startX As Integer = Math.Max(0, (w - total) \ 2)
                                          _btnQuizStart.Location = New Point(startX, 60)
                                          _btnQuizNext.Location = New Point(startX + _btnQuizStart.Width + 10, 60)
                                      End Sub
        End Sub

        ''' <summary>测验卡片跟着窗口走：始终铺满内容区，选项两列等分，不留半屏空白。</summary>
        Private Sub LayoutQuizPage()
            If pnlQuiz Is Nothing OrElse pnlQuizCard Is Nothing Then Return
            Dim w As Integer = pnlQuiz.ClientSize.Width
            Dim h As Integer = pnlQuiz.ClientSize.Height
            ' 内容限制在舒适宽度内并居中：太宽会显得空旷，太窄会挤
            Dim cw As Integer = Math.Min(Math.Max(420, w - 48), 920)
            Dim ch As Integer = Math.Min(Math.Max(250, h - 88), 440)
            Dim left As Integer = Math.Max(24, (w - cw) \ 2)
            Dim top As Integer = Math.Max(56, 62 + (h - 88 - ch) \ 2)
            pnlQuizCard.SetBounds(left, top, cw, ch)
            If _btnModeZh2En IsNot Nothing Then
                _btnModeZh2En.Location = New Point(Math.Max(120, w - 112), 20)
                _btnModeEn2Zh.Location = New Point(Math.Max(20, w - 204), 20)
            End If
        End Sub

        Private Sub QuizCard_Paint(sender As Object, e As PaintEventArgs)
            Dim p As Panel = TryCast(sender, Panel)
            If p Is Nothing Then Return
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using pen As New Pen(BrandLine, 1.0F)
                Dim path As GraphicsPath = RoundRect(New Rectangle(0, 0, p.Width - 1, p.Height - 1), 10)
                g.DrawPath(pen, path)
                path.Dispose()
            End Using
        End Sub

        Private Sub QuizBar_Paint(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim w As Integer = Math.Max(1, pnlQuizBar.Width)
            Dim h As Integer = Math.Max(1, pnlQuizBar.Height)
            Using bg As New SolidBrush(Color.FromArgb(232, 238, 237))
                Dim path As GraphicsPath = RoundRect(New Rectangle(0, 0, w - 1, h - 1), h \ 2)
                g.FillPath(bg, path)
                path.Dispose()
            End Using
            Dim pct As Double = 0
            If _quizWords IsNot Nothing AndAlso _quizWords.Count > 0 Then
                pct = Math.Min(1.0, CDbl(_quizIndex) / _quizWords.Count)
            End If
            If pct > 0 Then
                Dim fw As Integer = Math.Max(h, CInt(w * pct))
                Using fg As New SolidBrush(BrandTeal)
                    Dim path As GraphicsPath = RoundRect(New Rectangle(0, 0, fw - 1, h - 1), h \ 2)
                    g.FillPath(fg, path)
                    path.Dispose()
                End Using
            End If
        End Sub

        Private Sub btnMode_Click(sender As Object, e As EventArgs)
            _quizMode = If(sender Is _btnModeZh2En, "zh2en", "en2zh")
            StyleModeButtons()
            ResetQuiz()
        End Sub

        Private Sub StyleModeButtons()
            Dim idle As Color = Color.FromArgb(246, 248, 247)
            _btnModeEn2Zh.BackColor = If(_quizMode = "en2zh", BrandTeal, idle)
            _btnModeEn2Zh.ForeColor = If(_quizMode = "en2zh", Color.White, BrandInk)
            _btnModeZh2En.BackColor = If(_quizMode = "zh2en", BrandTeal, idle)
            _btnModeZh2En.ForeColor = If(_quizMode = "zh2en", Color.White, BrandInk)
        End Sub

        Private Sub ResetQuiz()
            _quizWords.Clear()
            _quizIndex = 0
            _quizScore = 0
            _quizAnswered = False
            lblQuizQuestion.Text = "点击「开始测验」从生词本抽题"
            lblQuizFeedback.Text = ""
            lblQuizProgress.Text = "第 0 / 0 题"
            lblQuizScore.Text = "得分 0"
            For i As Integer = 0 To 3
                Dim b As Button = _quizOptions(i)
                b.Text = ""
                b.Tag = i
                b.Enabled = False
                b.BackColor = Color.White
                b.ForeColor = BrandInk
            Next
            _btnQuizStart.Enabled = True
            _btnQuizNext.Enabled = False
            If pnlQuizBar IsNot Nothing Then pnlQuizBar.Invalidate()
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
                lblQuizFeedback.BackColor = GoodColor
                For Each b As Button In _quizOptions
                    b.Enabled = False
                    b.Text = ""
                Next
                lblQuizProgress.Text = "第 " & _quizWords.Count.ToString() & " / " & _quizWords.Count.ToString() & " 题"
                _btnQuizNext.Enabled = False
                _btnQuizStart.Enabled = True
                If pnlQuizBar IsNot Nothing Then pnlQuizBar.Invalidate()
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

            Dim letters As String = "ABCD"
            For i As Integer = 0 To 3
                Dim b As Button = _quizOptions(i)
                b.Tag = options(i)
                b.Text = letters(i) & "    " & Truncate(options(i), 30)
                b.Enabled = True
                b.BackColor = Color.White
                b.ForeColor = BrandInk
            Next
            lblQuizFeedback.Text = ""
            lblQuizFeedback.BackColor = Color.White
            lblQuizProgress.Text = "第 " & (_quizIndex + 1).ToString() & " / " & _quizWords.Count.ToString() & " 题"
            lblQuizScore.Text = "得分 " & _quizScore.ToString()
            _quizAnswered = False
            _btnQuizNext.Enabled = False
            If pnlQuizBar IsNot Nothing Then pnlQuizBar.Invalidate()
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
            Dim picked As String = CStr(b.Tag)
            Dim correct As Boolean = (picked = _quizCorrectWord)
            _quizAnswered = True

            If correct Then _quizScore += 1
            lblQuizScore.Text = "得分 " & _quizScore.ToString()
            lblQuizFeedback.Text = If(correct, "答对了，复习盒升级", "答错了，明天再练一次")
            lblQuizFeedback.ForeColor = If(correct, GoodFill, BadFill)
            FlashFeedback(correct)

            For i As Integer = 0 To 3
                Dim opt As Button = _quizOptions(i)
                opt.Enabled = False
                If CStr(opt.Tag) = _quizCorrectWord Then
                    opt.BackColor = GoodFill
                    opt.ForeColor = Color.White
                ElseIf opt Is b Then
                    opt.BackColor = BadFill
                    opt.ForeColor = Color.White
                End If
            Next

            Dim word As String = _quizWords(_quizIndex)(0)
            TcpHelper.Send("STUDYREVIEW" & ControlChars.Tab & _username & ControlChars.Tab &
                           word & ControlChars.Tab & If(correct, "1", "0"))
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
                lblQuizFeedback.BackColor = Color.White
                Return
            End If
            Dim alpha As Integer = Math.Max(0, 255 - _flashStep * 30)
            Dim baseColor As Color = If(lblQuizFeedback.ForeColor = GoodFill, GoodColor, BadColor)
            lblQuizFeedback.BackColor = Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B)
        End Sub

        Private Sub navStudy_Click(sender As Object, e As EventArgs)
            ShowPage("study")
        End Sub

        Private Sub navQuiz_Click(sender As Object, e As EventArgs)
            ShowPage("quiz")
        End Sub

        ' ==================== 词库页工具（导入 / 导出 / 备份） ====================

        ''' <summary>
        ''' 统计页已去掉（学习日志本身就带频次）。原来放在统计页的三个工具按钮，
        ''' 移到词库页底部，跟「我的词库」放在一起更符合直觉。
        ''' </summary>
        Private Sub CreateDictTools()
            If pnlDict Is Nothing Then Return

            lblDictHint.Text = "双击词条查词 · 个人词库仅你可见"
            lblDictHint.Location = New Point(104, 470)

            _btnImport = MakeFlatButton("导入", 348, 464, 78, 30, False)
            _btnImport.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            AddHandler _btnImport.Click, AddressOf btnImport_Click
            pnlDict.Controls.Add(_btnImport)
            _btnImport.BringToFront()

            _btnExport = MakeFlatButton("导出", 434, 464, 78, 30, False)
            _btnExport.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            AddHandler _btnExport.Click, AddressOf btnExport_Click
            pnlDict.Controls.Add(_btnExport)
            _btnExport.BringToFront()

            _btnBackup = MakeFlatButton("备份", 520, 464, 78, 30, False)
            _btnBackup.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            AddHandler _btnBackup.Click, AddressOf btnBackup_Click
            pnlDict.Controls.Add(_btnBackup)
            _btnBackup.BringToFront()
        End Sub

        ' ==================== 朗读 ====================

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

        ' ==================== 导入 / 导出 / 备份 ====================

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
                LoadDict()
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
