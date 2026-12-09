Imports System
Imports System.Collections.Generic
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 主窗体：左侧导航切换「查词 / 词库 / 学习日志 / 关于」四个功能页。
    '''
    ''' 查词页固定展示四个区块：中文释义、英文释义、词组搭配、真题例句，
    ''' 布局简洁；输入中文释义可以反查英文词头，实现英汉互译。
    '''
    ''' 【性能与布局】
    ''' 1. 内容控件设置 Anchor，窗口缩放时自动铺满；
    ''' 2. 词库表格 VirtualMode + CellValueNeeded，14085 条不逐行 Rows.Add；
    ''' 3. 筛选输入 150ms 防抖；4. 大列表后台线程拉取，UI 线程不阻塞。
    ''' </summary>
    Public Class frmMain

        Private ReadOnly _username As String
        Private _allWords As New List(Of String())
        Private _viewWords As New List(Of String())
        Private _filterTimer As System.Windows.Forms.Timer
        Private _dictLoading As Boolean = False
        Private _dictRequestSeq As Integer = 0

        ' 汉译英反查候选
        Private _candidates As New List(Of String())()
        Private _candidateList As ListBox = Nothing

        ' 词库筛选按钮（代码创建，避免改动设计器布局）
        Private _btnFilter As Button = Nothing
        Private _btnClearFilter As Button = Nothing

        ' 社区功能（代码创建）：查词未命中时的投稿按钮、关于页的检查更新按钮
        Private _btnContribute As Button = Nothing
        Private _btnCheckUpdate As Button = Nothing
        Private _btnInbox As Button = Nothing
        Private _isAuthor As Boolean = False
        Private _lblUpdateStatus As Label = Nothing
        Private _repoConfigured As Boolean = False
        Private _issueBase As String = ""

        ' 页面返回栈：从词库 / 日志 / 备考点开单词后，一个按钮回到原来那一页
        Private ReadOnly _navStack As New List(Of String)()
        Private _suppressHistory As Boolean = False
        Private _btnBack As Button = Nothing

        ' 列表浏览位置记忆：从词条详情返回时回到原来那一行，
        ' 而不是把用户扔回列表顶部重新找。
        Private _currentPage As String = ""
        Private _dictTopRow As Integer = 0
        Private _dictSelWord As String = ""
        Private _restoreDictPos As Boolean = False
        Private _logTopRow As Integer = 0
        Private _logSelWord As String = ""
        Private _restoreLogPos As Boolean = False

        ' 莫兰迪色系
        Private ReadOnly NavInk As System.Drawing.Color = BrandInk
        Private ReadOnly NavIdle As System.Drawing.Color = NavText
        Private ReadOnly Gold As System.Drawing.Color = BrandCoral
        Private ReadOnly White As System.Drawing.Color = System.Drawing.Color.White
        Private ReadOnly Muted As System.Drawing.Color = System.Drawing.Color.FromArgb(118, 135, 143)

        ''' <summary>查词结果的轻量视图模型。</summary>
        Private Class EntryView
            Public Property Word As String = ""
            Public Property Phonetic As String = ""
            Public Property Chinese As String = ""
            Public Property English As String = ""
            Public Property Phrases As String = ""
            Public Property Example As String = ""
            Public Property Source As String = ""
        End Class

        Public Sub New(username As String)
            InitializeComponent()
            _username = username

            ApplyResponsiveLayout()
            InitStudyFeatures()
            InitExamPage()
            InitGoalSystem()
            ApplyBrand()

            _filterTimer = New System.Windows.Forms.Timer()
            _filterTimer.Interval = 150
            AddHandler _filterTimer.Tick, AddressOf OnFilterTick

            lblSearchHint.Text = "输入英文单词查中文，或输入中文释义反查英文单词"
        End Sub

        Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            lblNavUser.Text = "◎ " & _username
            ' 允许 Esc 返回上一页；输入框里的 Esc 也走这里，不影响打字
            Me.KeyPreview = True
            LoadRepoInfo()
            ShowPage("query")
        End Sub

        Private Sub frmMain_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.Escape AndAlso _navStack.Count > 0 Then
                GoBack()
                e.SuppressKeyPress = True
            End If
        End Sub

        ''' <summary>
        ''' 向服务端询问社区仓库配置；离线时保持“未配置”，投稿按钮会给出友好提示。
        ''' </summary>
        Private Sub LoadRepoInfo()
            Try
                Dim lines As List(Of String) = TcpHelper.Send("REPOINFO")
                If lines.Count > 0 AndAlso lines(0).StartsWith("REPOINFO", StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = lines(0).Split(ControlChars.Tab)
                    _repoConfigured = (p.Length > 1 AndAlso p(1) = "1")
                    _issueBase = If(p.Length > 2, p(2), "")
                End If
            Catch ex As Exception
                _repoConfigured = False
            End Try

            ' 问一下服务端：当前账号是不是作者。只有作者才显示「查看留言」
            Try
                Dim w As List(Of String) = TcpHelper.Send("WHOAMI" & ControlChars.Tab & _username)
                If w.Count > 0 AndAlso w(0).StartsWith("WHOAMI", StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = w(0).Split(ControlChars.Tab)
                    _isAuthor = (p.Length > 1 AndAlso p(1) = "1")
                End If
            Catch ex As Exception
                _isAuthor = False
            End Try
            ApplyAuthorVisibility()
        End Sub

        ''' <summary>收件箱入口只对作者账号可见，普通用户连按钮都不出现。</summary>
        Private Sub ApplyAuthorVisibility()
            If _btnInbox Is Nothing Then Return
            _btnInbox.Visible = _isAuthor
            _btnInbox.Enabled = _isAuthor
        End Sub

        Private Shared Function CleanField(s As String) As String
            If String.IsNullOrWhiteSpace(s) OrElse s.Trim() = "-" Then Return ""
            Return s.Trim()
        End Function

        ' ==================== 自适应布局 ====================

        Private Sub ApplyResponsiveLayout()
            Dim topL As AnchorStyles = AnchorStyles.Top Or AnchorStyles.Left
            Dim topR As AnchorStyles = AnchorStyles.Top Or AnchorStyles.Right
            Dim topLR As AnchorStyles = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            Dim bottomL As AnchorStyles = AnchorStyles.Bottom Or AnchorStyles.Left
            Dim allSides As AnchorStyles = AnchorStyles.Top Or AnchorStyles.Bottom Or
                                           AnchorStyles.Left Or AnchorStyles.Right

            lblTitle.Anchor = topL
            lblSubtitle.Anchor = topLR

            pnlSearchCard.Anchor = topLR
            txtWord.Width = pnlSearchCard.Width - 24 - 184
            txtWord.Anchor = topLR
            btnQuery.Anchor = topR
            lblSearchHint.Anchor = topLR

            pnlResultCard.Anchor = allSides
            lblWordBig.Anchor = topL
            lblPhonetic.Anchor = topL
            lblSourceBadge.Anchor = topR
            btnAddWord.Anchor = bottomL

            lblDictScope.Anchor = topL
            lblFilterLabel.Anchor = topL
            txtFilter.Anchor = topL
            dgvDict.Anchor = allSides
            lblDictCount.Anchor = bottomL
            lblDictHint.Anchor = bottomL

            ' 筛选按钮：输入框输入后自动筛选（150ms 防抖），也可点按钮或回车立即筛选。
            If _btnFilter Is Nothing Then
                _btnFilter = New Button()
                _btnFilter.Text = "筛选"
                _btnFilter.Size = New System.Drawing.Size(64, 27)
                _btnFilter.Location = New System.Drawing.Point(556, 25)
                _btnFilter.BackColor = BrandTeal
                _btnFilter.ForeColor = White
                _btnFilter.FlatStyle = FlatStyle.Flat
                _btnFilter.FlatAppearance.BorderSize = 0
                _btnFilter.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
                AddHandler _btnFilter.Click, AddressOf btnFilter_Click
                pnlDict.Controls.Add(_btnFilter)

                _btnClearFilter = New Button()
                _btnClearFilter.Text = "清除"
                _btnClearFilter.Size = New System.Drawing.Size(56, 27)
                _btnClearFilter.Location = New System.Drawing.Point(626, 25)
                _btnClearFilter.BackColor = White
                _btnClearFilter.ForeColor = BrandTealDark
                _btnClearFilter.FlatStyle = FlatStyle.Flat
                _btnClearFilter.FlatAppearance.BorderSize = 1
                _btnClearFilter.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
                AddHandler _btnClearFilter.Click, AddressOf btnClearFilter_Click
                pnlDict.Controls.Add(_btnClearFilter)
            End If
            ' 输入框固定宽度，按钮紧随其后，窗口缩放时一起保持在左侧。
            txtFilter.Size = New System.Drawing.Size(180, 27)
            _btnFilter.Anchor = topL
            _btnClearFilter.Anchor = topL

            btnRefreshLog.Anchor = topL
            lblLogHint.Anchor = topLR
            dgvLogs.Anchor = allSides

            lblAboutTitle.Anchor = topL
            lblAboutBody.Anchor = allSides

            CreateCommunityControls()
        End Sub

        ''' <summary>
        ''' 社区功能控件全部由代码创建，不动 Designer：
        '''   · 投稿按钮：紧贴「录入我的词库」右侧，仅在未命中时显示；
        '''   · 检查更新按钮与状态标签：放在关于页说明文字下方。
        ''' </summary>
        Private Sub CreateCommunityControls()
            If _btnContribute Is Nothing Then
                _btnContribute = New Button()
                _btnContribute.Text = "投稿到 GitHub"
                _btnContribute.Size = New System.Drawing.Size(112, 38)
                _btnContribute.Location = New System.Drawing.Point(
                    btnAddWord.Location.X + btnAddWord.Width + 10, btnAddWord.Location.Y)
                _btnContribute.BackColor = White
                _btnContribute.ForeColor = NavInk
                _btnContribute.FlatStyle = FlatStyle.Flat
                _btnContribute.FlatAppearance.BorderSize = 1
                _btnContribute.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
                _btnContribute.Visible = False
                AddHandler _btnContribute.Click, AddressOf btnContribute_Click
                pnlResultCard.Controls.Add(_btnContribute)
                _btnContribute.BringToFront()
            End If

            If _btnCheckUpdate Is Nothing Then
                _btnCheckUpdate = New Button()
                _btnCheckUpdate.Text = "检查词库更新"
                _btnCheckUpdate.Size = New System.Drawing.Size(132, 36)
                _btnCheckUpdate.Location = New System.Drawing.Point(32, 462)
                _btnCheckUpdate.BackColor = NavInk
                _btnCheckUpdate.ForeColor = White
                _btnCheckUpdate.FlatStyle = FlatStyle.Flat
                _btnCheckUpdate.FlatAppearance.BorderSize = 0
                _btnCheckUpdate.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
                AddHandler _btnCheckUpdate.Click, AddressOf btnCheckUpdate_Click
                pnlAbout.Controls.Add(_btnCheckUpdate)

                _lblUpdateStatus = New Label()
                _lblUpdateStatus.AutoSize = False
                _lblUpdateStatus.Location = New System.Drawing.Point(174, 462)
                _lblUpdateStatus.Size = New System.Drawing.Size(470, 46)
                _lblUpdateStatus.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
                _lblUpdateStatus.ForeColor = Muted
                _lblUpdateStatus.Text = "词库版本由 GitHub 仓库统一发布；断网不影响查词。"
                pnlAbout.Controls.Add(_lblUpdateStatus)
            End If
        End Sub

        ' ==================== 导航 ====================

        Private Sub ShowPage(page As String)
            ' 离开列表页前记下滚动位置与当前行，回来时原地复原。
            If page <> _currentPage Then
                ' 记下是从哪一页跳过来的，供「← 返回」使用（返回自身不再入栈）
                If Not _suppressHistory AndAlso _currentPage.Length > 0 Then
                    If _navStack.Count = 0 OrElse _navStack(_navStack.Count - 1) <> _currentPage Then
                        _navStack.Add(_currentPage)
                        If _navStack.Count > 20 Then _navStack.RemoveAt(0)
                    End If
                End If

                If _currentPage = "dict" Then
                    _dictTopRow = CurrentTopRow(dgvDict)
                    _dictSelWord = SelectedWordOfDict()
                    _restoreDictPos = (_dictTopRow > 0 OrElse _dictSelWord.Length > 0)
                ElseIf _currentPage = "log" Then
                    _logTopRow = CurrentTopRow(dgvLogs)
                    _logSelWord = SelectedWordOfLogs()
                    _restoreLogPos = (_logTopRow > 0 OrElse _logSelWord.Length > 0)
                ElseIf _currentPage = "exam" Then
                    _examTopRow = CurrentTopRow(dgvExam)
                    _examSelWord = SelectedWordOfExam()
                    _restoreExamPos = (_examTopRow > 0 OrElse _examSelWord.Length > 0)
                End If
                _currentPage = page
            End If

            navQuery.BackColor = If(page = "query", NavActiveBack, System.Drawing.Color.Transparent)
            navDict.BackColor = If(page = "dict", NavActiveBack, System.Drawing.Color.Transparent)
            navLog.BackColor = If(page = "log", NavActiveBack, System.Drawing.Color.Transparent)
            navAbout.BackColor = If(page = "about", NavActiveBack, System.Drawing.Color.Transparent)
            navQuery.ForeColor = If(page = "query", NavActiveText, NavIdle)
            navDict.ForeColor = If(page = "dict", NavActiveText, NavIdle)
            navLog.ForeColor = If(page = "log", NavActiveText, NavIdle)
            navAbout.ForeColor = If(page = "about", NavActiveText, NavIdle)

            HighlightStudyNav(page)
            pnlQuery.Visible = (page = "query")
            pnlDict.Visible = (page = "dict")
            pnlLog.Visible = (page = "log")
            pnlAbout.Visible = (page = "about")
            pnlExam.Visible = (page = "exam")
            pnlGoal.Visible = (page = "goal")
            SetStudyPageVisibility(page)

            Select Case page
                Case "query"
                    lblTitle.Text = "查词"
                    lblSubtitle.Text = "英译汉 / 汉译英 · 输入英文单词或中文释义均可查询"
                Case "dict"
                    lblTitle.Text = "词库"
                    lblSubtitle.Text = "公共词条与个人词条统一浏览 · 个人词条不会修改公共词库"
                    LoadDict()
                Case "log"
                    lblTitle.Text = "学习日志"
                    lblSubtitle.Text = "点击任意单词即可快速查询详情"
                    LoadLogs()
                Case "about"
                    lblTitle.Text = "关于"
                    lblSubtitle.Text = "关于本系统与技术实现"
                Case "study"
                    lblTitle.Text = "生词本"
                    lblSubtitle.Text = "间隔重复复习 · 按 1/2/4/7/15/30 天安排"
                Case "quiz"
                    lblTitle.Text = "单词测验"
                    lblSubtitle.Text = "从生词本抽题 · 答错自动回到第一轮复习"
                Case "exam"
                    lblTitle.Text = "备考词单"
                    lblSubtitle.Text = "四六级 / 考研 / 真题例句 · 你的专属备考词库"
                Case "goal"
                    lblTitle.Text = "目标打卡"
                    lblSubtitle.Text = "每日目标、连续打卡与成就徽章"
            End Select

            LoadStudyPage(page)
            RefreshBrandLayout()
            UpdateBackButton()
        End Sub

        ''' <summary>返回上一页：恢复上一页的滚动位置与选中行。</summary>
        Friend Sub GoBack()
            If _navStack.Count = 0 Then Return
            Dim prev As String = _navStack(_navStack.Count - 1)
            _navStack.RemoveAt(_navStack.Count - 1)
            _suppressHistory = True
            Try
                ShowPage(prev)
            Finally
                _suppressHistory = False
            End Try
            UpdateBackButton()
        End Sub

        ''' <summary>有历史时才显示「← 返回 xxx」，首页不显示，避免错觉。</summary>
        Private Sub UpdateBackButton()
            If _btnBack Is Nothing Then Return
            If _navStack.Count = 0 Then
                _btnBack.Visible = False
                Return
            End If
            Dim prev As String = _navStack(_navStack.Count - 1)
            _btnBack.Text = "← 返回" & PageLabel(prev)
            Dim need As Integer = TextRenderer.MeasureText(_btnBack.Text, _btnBack.Font).Width + 26
            _btnBack.Width = Math.Max(96, need)
            _btnBack.Visible = True
            _btnBack.BringToFront()
            PositionBackButton()
        End Sub





        Private Shared Function PageLabel(page As String) As String
            Select Case page
                Case "query" : Return "查词"
                Case "dict" : Return "词库"
                Case "log" : Return "学习日志"
                Case "exam" : Return "备考词单"
                Case "study" : Return "生词本"
                Case "quiz" : Return "测验"
                Case "goal" : Return "目标打卡"
                Case "about" : Return "关于"
            End Select
            Return "上一页"
        End Function

        Private Sub navQuery_Click(sender As Object, e As EventArgs) Handles navQuery.Click
            ShowPage("query")
        End Sub
        Private Sub navDict_Click(sender As Object, e As EventArgs) Handles navDict.Click
            ShowPage("dict")
        End Sub
        Private Sub navLog_Click(sender As Object, e As EventArgs) Handles navLog.Click
            ShowPage("log")
        End Sub
        Private Sub navAbout_Click(sender As Object, e As EventArgs) Handles navAbout.Click
            ShowPage("about")
        End Sub

        ' ==================== 查词 ====================

        Private Sub DoQuery()
            DoQueryInternal(txtWord.Text.Trim())
        End Sub

        Private Sub DoQueryInternal(text As String)
            If String.IsNullOrWhiteSpace(text) Then Return
            txtWord.Text = text

            Dim lines As List(Of String) = Nothing
            Try
                lines = TcpHelper.Send(String.Join(ControlChars.Tab.ToString(), "QUERY", _username, text))
            Catch ex As Exception
                ShowMessage("网络请求失败：" & ex.Message, "错误", False)
                Return
            End Try

            If lines Is Nothing OrElse lines.Count = 0 Then
                ShowMessage("服务端无响应", "错误", False)
                Return
            End If

            Dim parts As String() = lines(0).Split(ControlChars.Tab)
            If parts(0).StartsWith("FOUND", StringComparison.OrdinalIgnoreCase) Then
                Dim v As EntryView = ParseEntry(parts)
                ShowEntry(v, True)
                ShowExamBadge(v.Word)
            ElseIf parts(0).Equals("MATCHES", StringComparison.OrdinalIgnoreCase) Then
                ShowCandidates(lines, text)
            ElseIf parts(0).StartsWith("NOTFOUND", StringComparison.OrdinalIgnoreCase) Then
                ShowMessage("词库中还没有【" & text & "】。" & Environment.NewLine & Environment.NewLine &
                            "本次查询已记入日志。点击左下角按钮，把它加入你的个人词库。",
                            "未收录", False)
            Else
                ShowMessage(lines(0), "错误", False)
            End If
        End Sub

        ''' <summary>解析 FOUND 行：单词 / 音标 / 中文 / 英文 / 搭配 / 例句 / 来源。</summary>
        Private Function ParseEntry(parts As String()) As EntryView
            Dim v As New EntryView()
            v.Word = If(parts.Length > 1, parts(1), "")
            v.Phonetic = If(parts.Length > 2, parts(2), "")
            Dim cn As String = If(parts.Length > 3, parts(3), "")
            Dim en As String = If(parts.Length > 4, parts(4), "")
            v.Phrases = If(parts.Length > 5, parts(5), "")
            v.Example = If(parts.Length > 6, parts(6), "")
            v.Source = If(parts.Length > 7, parts(7), "")

            ' 兼容旧版 4 字段：FOUND <单词> <释义> <来源>
            If parts.Length = 4 Then
                cn = parts(2)
                v.Source = parts(3)
            End If
            v.Chinese = CleanField(cn)
            v.English = CleanField(en)
            Return v
        End Function

        Private Sub ShowEntry(v As EntryView, found As Boolean)
            pnlCandidates.Visible = False
            If _btnContribute IsNot Nothing Then _btnContribute.Visible = False
            lblWordBig.Text = v.Word
            lblPhonetic.Text = If(String.IsNullOrWhiteSpace(v.Phonetic) OrElse v.Phonetic = "-",
                                  "", "[" & v.Phonetic & "]")
            Dim badge As String = If(v.Source = "personal", "我的词库", "公共词库")
            lblSourceBadge.Text = badge
            lblSourceBadge.BackColor = System.Drawing.Color.FromArgb(232, 240, 248)
            lblSourceBadge.ForeColor = NavInk
            txtChinese.Text = v.Chinese
            txtEnglish.Text = v.English
            txtPhrases.Text = CleanField(v.Phrases)
            txtExample.Text = CleanField(v.Example)
            LayoutResultHeader()
            LayoutDetailBlocks()
        End Sub

        Private Sub ShowMessage(message As String, badge As String, found As Boolean)
            pnlCandidates.Visible = False
            ' 未命中且查询内容有效时，才显示投稿入口。
            If _btnContribute IsNot Nothing Then
                _btnContribute.Visible = (Not found AndAlso txtWord.Text.Trim().Length > 0)
            End If
            lblWordBig.Text = If(txtWord.Text.Trim().Length > 0, txtWord.Text.Trim(), "—")
            lblPhonetic.Text = ""
            lblSourceBadge.Text = badge
            lblSourceBadge.BackColor = If(found,
                System.Drawing.Color.FromArgb(232, 240, 248),
                System.Drawing.Color.FromArgb(250, 235, 220))
            lblSourceBadge.ForeColor = If(found, NavInk, System.Drawing.Color.FromArgb(150, 90, 40))

            txtChinese.Text = message
            txtEnglish.Text = ""
            txtPhrases.Text = ""
            txtExample.Text = ""
            LayoutResultHeader()
            LayoutDetailBlocks()
        End Sub

        ''' <summary>
        ''' 汉译英反查命中多个词时，在覆盖面板中列出候选供点击。
        ''' 用户点选后用该英文词头重新查询，走正常 FOUND 流程。
        ''' </summary>
        Private Sub ShowCandidates(lines As List(Of String), keyword As String)
            If _btnContribute IsNot Nothing Then _btnContribute.Visible = False
            pnlCandidates.Controls.Clear()
            _candidates.Clear()
            _candidateList = Nothing

            For Each line As String In lines
                If line.StartsWith("CAND" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = line.Split(ControlChars.Tab)
                    Dim word As String = If(p.Length > 1, p(1), "")
                    Dim ph As String = If(p.Length > 2, p(2), "")
                    Dim brief As String = If(p.Length > 3, p(3), "")
                    If ph = "-" Then ph = ""
                    ' 第 5~8 字段为完整释义（服务端新协议）；旧服务端只给 4 字段时留空。
                    Dim cn As String = If(p.Length > 4, p(4), "")
                    Dim en As String = If(p.Length > 5, p(5), "")
                    Dim phrases As String = If(p.Length > 6, p(6), "")
                    Dim example As String = If(p.Length > 7, p(7), "")
                    _candidates.Add(New String() {word, ph, brief, cn, en, phrases, example})
                End If
            Next

            ' 先直接展开第一条候选的完整释义，避免中文查询看起来「没有结果」。
            lblWordBig.Text = keyword
            If _candidates.Count > 0 Then
                Dim first As String() = _candidates(0)
                lblPhonetic.Text = If(first(1).Length > 0, "[" & first(1) & "]", "")
                txtChinese.Text = CleanField(first(3))
                txtEnglish.Text = CleanField(first(4))
                txtPhrases.Text = CleanField(first(5))
                txtExample.Text = CleanField(first(6))
                If txtChinese.Text.Length = 0 AndAlso txtEnglish.Text.Length = 0 Then
                    txtChinese.Text = CleanField(first(2))
                End If
            Else
                lblPhonetic.Text = ""
                txtChinese.Text = ""
                txtEnglish.Text = ""
                txtPhrases.Text = ""
                txtExample.Text = ""
            End If
            lblSourceBadge.Text = "反查候选"
            lblSourceBadge.BackColor = System.Drawing.Color.FromArgb(232, 240, 248)
            lblSourceBadge.ForeColor = NavInk

            Dim w As Integer = Math.Max(280, pnlCandidates.ClientSize.Width - 16)
            Dim tip As New Label()
            tip.Text = "【" & keyword & "】反查到 " & _candidates.Count.ToString() &
                       " 个相关单词，已展开第一条；点击任一条查看完整释义："
            tip.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            tip.ForeColor = NavInk
            tip.AutoSize = False
            tip.Location = New System.Drawing.Point(6, 6)
            tip.Size = New System.Drawing.Size(w, 26)
            tip.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            pnlCandidates.Controls.Add(tip)

            Dim lb As New ListBox()
            lb.Font = New System.Drawing.Font("Microsoft YaHei", 10.5!)
            lb.Location = New System.Drawing.Point(6, 36)
            lb.Size = New System.Drawing.Size(w, Math.Max(120, pnlCandidates.ClientSize.Height - 46))
            lb.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                        AnchorStyles.Left Or AnchorStyles.Right
            lb.BorderStyle = BorderStyle.FixedSingle
            lb.BackColor = White

            For Each c As String() In _candidates
                Dim display As String = c(0)
                If c(1).Length > 0 Then display &= "   [" & c(1) & "]"
                If c(2).Length > 0 Then display &= "   — " & c(2)
                lb.Items.Add(display)
            Next

            AddHandler lb.Click, AddressOf Candidate_Click
            AddHandler lb.KeyDown, AddressOf Candidate_KeyDown
            pnlCandidates.Controls.Add(lb)
            ' 关键修复：候选面板必须置于详情表格之上，否则会被白色详情区完全盖住。
            pnlCandidates.BringToFront()
            pnlCandidates.Visible = True
            _candidateList = lb
            If lb.Items.Count > 0 Then lb.SelectedIndex = 0
            LayoutResultHeader()
            LayoutDetailBlocks()
        End Sub

        Private Sub PickCandidate()
            If _candidateList Is Nothing Then Return
            Dim i As Integer = _candidateList.SelectedIndex
            If i < 0 OrElse i >= _candidates.Count Then Return
            Dim word As String = _candidates(i)(0)
            txtWord.Text = word
            ' 延后到事件返回后再重建候选面板，避免在事件处理中销毁自身控件
            Me.BeginInvoke(Sub() DoQueryInternal(word))
        End Sub

        Private Sub Candidate_Click(sender As Object, e As EventArgs)
            PickCandidate()
        End Sub

        Private Sub Candidate_KeyDown(sender As Object, e As KeyEventArgs)
            If e.KeyCode = Keys.Enter Then PickCandidate()
        End Sub

        Private Sub btnQuery_Click(sender As Object, e As EventArgs) Handles btnQuery.Click
            DoQuery()
        End Sub

        Private Sub txtWord_KeyDown(sender As Object, e As KeyEventArgs) Handles txtWord.KeyDown
            If e.KeyCode = Keys.Enter Then DoQuery()
        End Sub

        Private Sub btnAddWord_Click(sender As Object, e As EventArgs) Handles btnAddWord.Click
            Dim word As String = txtWord.Text.Trim()
            Dim dlg As New frmAddWord(_username, word)
            If dlg.ShowDialog() = DialogResult.OK Then
                MessageBox.Show("已保存到你的个人词库。", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information)
                DoQuery()
            End If
        End Sub

        ' ==================== 站内反馈 ====================

        ''' <summary>
        ''' 查不到词时的投稿入口：直接在系统里填表发给作者，不再跳 GitHub。
        ''' 大部分人没有 GitHub 账号，这一步不该成为使用门槛。
        ''' </summary>
        Private Sub btnContribute_Click(sender As Object, e As EventArgs)
            Dim word As String = txtWord.Text.Trim()
            Dim title As String = If(word.Length > 0, "[词条投稿] " & word, "")
            Dim body As New System.Text.StringBuilder()
            body.AppendLine("单词：" & word)
            body.AppendLine("音标：")
            body.AppendLine("中文释义：")
            body.AppendLine("英文释义：")
            body.AppendLine("例句：")
            body.AppendLine()
            body.AppendLine("（系统里没查到 " & word & "，补完上面的空点发送就行，不用管格式）")

            Using dlg As New frmFeedback(_username, "投稿新词", title, body.ToString())
                dlg.ShowDialog(Me)
            End Using
        End Sub

        ''' <summary>
        ''' 检查更新：后台调用服务端 CHECKUPDATE，避免网络等待卡住界面。
        ''' </summary>
        Private Sub btnCheckUpdate_Click(sender As Object, e As EventArgs)
            If _btnCheckUpdate.Enabled = False Then Return
            _btnCheckUpdate.Enabled = False
            _lblUpdateStatus.Text = "正在检查 GitHub 词库版本…"

            System.Threading.Tasks.Task.Run(
                Sub()
                    Dim lines As List(Of String) = Nothing
                    Dim err As String = ""
                    Try
                        lines = TcpHelper.Send("CHECKUPDATE")
                    Catch ex As Exception
                        err = "网络请求失败：" & ex.Message
                    End Try

                    Dim result As String = ""
                    If Not String.IsNullOrEmpty(err) Then
                        result = err
                    ElseIf lines.Count = 0 Then
                        result = "服务端无响应"
                    Else
                        Dim p As String() = lines(0).Split(ControlChars.Tab)
                        result = If(p.Length > 4, p(4), lines(0))
                    End If

                    Dim text As String = result
                    If Me.IsHandleCreated AndAlso Not Me.IsDisposed Then
                        Try
                            Me.BeginInvoke(New Action(
                                Sub()
                                    _lblUpdateStatus.Text = text
                                    _btnCheckUpdate.Enabled = True
                                    If text.StartsWith("词库已从", StringComparison.Ordinal) Then
                                        LoadDict()
                                    End If
                                End Sub))
                        Catch ex As Exception
                            _btnCheckUpdate.Enabled = True
                        End Try
                    Else
                        _btnCheckUpdate.Enabled = True
                    End If
                End Sub)
        End Sub

        ' ==================== 词库浏览（虚拟模式） ====================

        Private Sub LoadDict()
            If _dictLoading Then Return
            _dictLoading = True
            _dictRequestSeq += 1
            Dim seq As Integer = _dictRequestSeq

            InitDictGrid()
            dgvDict.CurrentCell = Nothing
            dgvDict.RowCount = 0
            _viewWords = New List(Of String())()
            lblDictCount.Text = "正在加载词库…"
            lblDictHint.Text = "正在从服务端读取，请稍候"

            System.Threading.Tasks.Task.Run(
                Sub()
                    Dim words As New List(Of String())()
                    Dim failed As Boolean = False
                    Dim errText As String = ""

                    ' 界面只有一个词库：公共词条作为基础，再叠加当前用户的个人词条。
                    ' 两份数据在服务端仍是两个独立文件，个人词条不会写回公共词库。
                    Dim cmds As New List(Of String)()
                    cmds.Add("LISTPUBLIC")
                    cmds.Add("LISTPERSONAL" & ControlChars.Tab & _username)

                    For Each cmd As String In cmds
                        Dim rows As List(Of String) = Nothing
                        Try
                            rows = TcpHelper.Send(cmd)
                        Catch ex As Exception
                            failed = True
                            errText = "网络请求失败：" & ex.Message
                            Exit For
                        End Try
                        If rows.Count = 0 OrElse
                           rows(0).StartsWith("ERR", StringComparison.OrdinalIgnoreCase) Then
                            failed = True
                            errText = If(rows.Count > 0, rows(0), "服务端无响应")
                            Exit For
                        End If
                        Dim source As String = If(cmd.StartsWith("LISTPERSONAL", StringComparison.OrdinalIgnoreCase),
                                                 "我的", "公共")
                        For Each line As String In rows
                            If line.StartsWith("WORD" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                                words.Add(ParseWordRowOnWorker(line, source))
                            End If
                        Next
                    Next

                    If Not failed Then
                        words.Sort(Function(a As String(), b As String())
                                       Dim c As Integer = StringComparer.OrdinalIgnoreCase.Compare(a(0), b(0))
                                       If c <> 0 Then Return c
                                       ' 同名词条：公共排在前面，个人词条跟在后面，两者互不覆盖
                                       Return StringComparer.Ordinal.Compare(a(4), b(4))
                                   End Function)
                    End If

                    Dim apply As Action =
                        Sub()
                            If seq <> _dictRequestSeq Then Return
                            _dictLoading = False
                            If failed Then
                                lblDictCount.Text = "加载失败"
                                lblDictHint.Text = errText
                                Return
                            End If
                            _allWords = words
                            ApplyFilter()
                        End Sub

                    If Me.IsHandleCreated AndAlso Not Me.IsDisposed Then
                        Try
                            Me.BeginInvoke(apply)
                        Catch ex As Exception
                            _dictLoading = False
                        End Try
                    Else
                        _dictLoading = False
                    End If
                End Sub)
        End Sub

        ''' <summary>
        ''' 解析 WORD 行：单词 / 音标 / 中文释义 / 英文释义 / 来源。
        ''' 在后台线程执行，不访问任何 UI 控件。
        ''' </summary>
        Private Function ParseWordRowOnWorker(line As String, source As String) As String()
            Dim parts As String() = line.Split(ControlChars.Tab)
            Dim word As String = If(parts.Length > 1, parts(1), "")
            Dim phonetic As String = If(parts.Length > 2, parts(2), "")
            Dim cn As String = If(parts.Length > 3, parts(3), "")
            Dim en As String = If(parts.Length > 4, parts(4), "")
            If parts.Length = 3 Then
                cn = parts(2)
                phonetic = ""
                en = ""
            End If
            If phonetic = "-" Then phonetic = ""
            If cn = "-" Then cn = ""
            If en = "-" Then en = ""
            Return New String() {word, phonetic, cn, en, source}
        End Function

        ''' <summary>固定五列：单词 / 音标 / 中文释义 / 英文释义 / 来源。</summary>
        Private Sub InitDictGrid()
            If dgvDict.Columns.Count > 0 Then Return
            dgvDict.Columns.Add("colWord", "单词")
            dgvDict.Columns.Add("colPhonetic", "音标")
            dgvDict.Columns.Add("colChinese", "中文释义")
            dgvDict.Columns.Add("colEnglish", "英文释义")
            dgvDict.Columns.Add("colSource", "来源")
            dgvDict.Columns(0).FillWeight = 18
            dgvDict.Columns(1).FillWeight = 14
            dgvDict.Columns(2).FillWeight = 32
            dgvDict.Columns(3).FillWeight = 28
            dgvDict.Columns(4).FillWeight = 8
            dgvDict.VirtualMode = True
            AddHandler dgvDict.CellValueNeeded, AddressOf dgvDict_CellValueNeeded
        End Sub

        Private Sub dgvDict_CellValueNeeded(sender As Object, e As DataGridViewCellValueEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _viewWords.Count Then Return
            Dim item As String() = _viewWords(e.RowIndex)
            If e.ColumnIndex >= 0 AndAlso e.ColumnIndex < item.Length Then
                e.Value = item(e.ColumnIndex)
            End If
        End Sub

        ''' <summary>
        ''' 词库筛选：
        ''' 1) 输入英文/字母时优先按「单词开头」匹配（p → p、page、panda…）；
        ''' 2) 前缀无命中（如输入中文释义「苹果」）时，退化为所有列包含匹配。
        ''' 这样既符合「输入 p 看 p 开头的词」的直觉，又保留中文释义反查能力。
        ''' </summary>
        Private Sub ApplyFilter()
            Dim keyword As String = txtFilter.Text.Trim()
            Dim hasKw As Boolean = Not String.IsNullOrWhiteSpace(keyword)
            Dim view As New List(Of String())()
            Dim prefixMode As Boolean = False

            If Not hasKw Then
                view.AddRange(_allWords)
            Else
                ' 第一优先级：单词列前缀匹配
                For Each item As String() In _allWords
                    If item.Length > 0 AndAlso item(0) IsNot Nothing AndAlso
                       item(0).StartsWith(keyword, StringComparison.OrdinalIgnoreCase) Then
                        view.Add(item)
                    End If
                Next
                prefixMode = (view.Count > 0)

                ' 第二优先级：前缀无命中时，退化为所有列包含匹配（中文释义、英文释义等）
                If Not prefixMode Then
                    For Each item As String() In _allWords
                        For Each cell As String In item
                            If cell IsNot Nothing AndAlso
                               cell.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 Then
                                view.Add(item)
                                Exit For
                            End If
                        Next
                    Next
                End If
            End If

            _viewWords = view
            dgvDict.CurrentCell = Nothing
            dgvDict.RowCount = _viewWords.Count
            ' 虚拟模式下 RowCount 变化后强制回到顶部并重绘，确保筛选结果立即呈现。
            Try
                If _viewWords.Count > 0 Then dgvDict.FirstDisplayedScrollingRowIndex = 0
            Catch ex As Exception
            End Try
            dgvDict.Invalidate()
            lblDictCount.Text = "显示 " & _viewWords.Count.ToString() & " / " & _allWords.Count.ToString() & " 条"
            If hasKw Then
                Dim modeText As String = If(prefixMode, "按单词开头", "按释义内容")
                lblDictHint.Text = modeText & "筛选「" & keyword & "」命中 " & _viewWords.Count.ToString() &
                                   " 条 · 双击词条带到查词页"
            Else
                lblDictHint.Text = "全部公共词条（只读）+ 你的个人词条 · 个人词条不会修改公共词库 · 双击词条带到查词页"
            End If

            ' 从词条详情返回时把列表滚回原位，别让用户从头再找一遍。
            If _restoreDictPos Then
                _restoreDictPos = False
                RestoreDictPosition()
            End If
        End Sub

        Private Sub txtFilter_TextChanged(sender As Object, e As EventArgs) Handles txtFilter.TextChanged
            ' 筛选条件变了，之前的滚动位置就失效了，回到顶部重新看。
            _restoreDictPos = False
            _dictTopRow = 0
            _dictSelWord = ""
            _filterTimer.Stop()
            _filterTimer.Start()
        End Sub

        Private Sub OnFilterTick(sender As Object, e As EventArgs)
            _filterTimer.Stop()
            ApplyFilter()
        End Sub

        Private Sub btnFilter_Click(sender As Object, e As EventArgs)
            _filterTimer.Stop()
            ApplyFilter()
        End Sub

        Private Sub btnClearFilter_Click(sender As Object, e As EventArgs)
            _filterTimer.Stop()
            txtFilter.Text = ""
            ApplyFilter()
        End Sub

        Private Sub txtFilter_KeyDown(sender As Object, e As KeyEventArgs) Handles txtFilter.KeyDown
            If e.KeyCode = Keys.Enter Then
                _filterTimer.Stop()
                ApplyFilter()
                e.SuppressKeyPress = True
            End If
        End Sub

        ' ==================== 浏览位置记忆 ====================

        Private Shared Function CurrentTopRow(grid As DataGridView) As Integer
            If grid Is Nothing Then Return 0
            Try
                Return Math.Max(0, grid.FirstDisplayedScrollingRowIndex)
            Catch ex As Exception
                Return 0
            End Try
        End Function

        Private Function SelectedWordOfDict() As String
            Try
                Dim row As DataGridViewRow = dgvDict.CurrentRow
                If row IsNot Nothing AndAlso row.Index >= 0 AndAlso row.Index < _viewWords.Count Then
                    Return _viewWords(row.Index)(0)
                End If
            Catch ex As Exception
            End Try
            Return ""
        End Function

        Private Function SelectedWordOfLogs() As String
            Try
                Dim row As DataGridViewRow = dgvLogs.CurrentRow
                If row IsNot Nothing AndAlso row.Index >= 0 AndAlso row.Cells.Count > 0 Then
                    Return Convert.ToString(row.Cells(0).Value)
                End If
            Catch ex As Exception
            End Try
            Return ""
        End Function

        ''' <summary>把词库表格滚回离开时那一行，并重新选中当时的词。</summary>
        Private Sub RestoreDictPosition()
            Try
                If _viewWords.Count = 0 Then Return
                Dim top As Integer = Math.Min(Math.Max(0, _dictTopRow), _viewWords.Count - 1)
                If _dictSelWord.Length > 0 Then
                    For i As Integer = 0 To _viewWords.Count - 1
                        If String.Equals(_viewWords(i)(0), _dictSelWord, StringComparison.OrdinalIgnoreCase) Then
                            dgvDict.CurrentCell = dgvDict.Rows(i).Cells(0)
                            Exit For
                        End If
                    Next
                End If
                dgvDict.FirstDisplayedScrollingRowIndex = top
            Catch ex As Exception
            End Try
        End Sub

        ''' <summary>把学习日志表格滚回离开时那一行，并重新选中当时的词。</summary>
        Private Sub RestoreLogPosition()
            Try
                If dgvLogs.Rows.Count = 0 Then Return
                Dim top As Integer = Math.Min(Math.Max(0, _logTopRow), dgvLogs.Rows.Count - 1)
                If _logSelWord.Length > 0 Then
                    For Each row As DataGridViewRow In dgvLogs.Rows
                        If row.Cells.Count > 0 AndAlso
                           String.Equals(Convert.ToString(row.Cells(0).Value), _logSelWord,
                                         StringComparison.OrdinalIgnoreCase) Then
                            dgvLogs.CurrentCell = row.Cells(0)
                            Exit For
                        End If
                    Next
                End If
                dgvLogs.FirstDisplayedScrollingRowIndex = top
            Catch ex As Exception
            End Try
        End Sub

        Private Sub dgvDict_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvDict.CellDoubleClick
            If e.RowIndex < 0 OrElse e.RowIndex >= _viewWords.Count Then Return
            Dim word As String = _viewWords(e.RowIndex)(0)
            If String.IsNullOrWhiteSpace(word) Then Return
            txtWord.Text = word
            ShowPage("query")
            DoQueryInternal(word)
        End Sub

        ' ==================== 学习日志（点击即查 + 释义速览） ====================

        Private Sub LoadLogs()
            Dim req As String = String.Join(ControlChars.Tab.ToString(), "LOG", _username)
            Dim lines As List(Of String) = TcpHelper.Send(req)

            InitLogGrid()
            dgvLogs.Rows.Clear()
            If lines.Count = 0 OrElse lines(0).StartsWith("ERR", StringComparison.OrdinalIgnoreCase) Then
                lblLogHint.Text = If(lines.Count > 0, lines(0), "服务端无响应")
                Return
            End If

            For Each line As String In lines
                If line.StartsWith("ENTRY" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = line.Split(ControlChars.Tab)
                    If p.Length >= 4 Then
                        ' 新协议 6 列：ENTRY 单词 次数 日期 音标 释义速览
                        Dim ph As String = If(p.Length > 4, p(4), "")
                        Dim brief As String = If(p.Length > 5, p(5), "")
                        If ph = "-" Then ph = ""
                        dgvLogs.Rows.Add(p(1), ph, brief, p(2), p(3))
                    End If
                End If
            Next

            lblLogHint.Text = If(dgvLogs.Rows.Count = 0,
                "暂无日志，先查几个词试试吧。",
                "共 " & dgvLogs.Rows.Count.ToString() &
                " 条记录 · 按查询次数降序 · 点击任意单词即可查看完整释义")

            ' 点开某个词看完详情再回来，回到原来那一行。
            If _restoreLogPos Then
                _restoreLogPos = False
                RestoreLogPosition()
            End If
        End Sub

        Private Sub InitLogGrid()
            If dgvLogs.Columns.Count > 0 Then Return
            dgvLogs.Columns.Add("colWord", "单词")
            dgvLogs.Columns.Add("colPhonetic", "音标")
            dgvLogs.Columns.Add("colBrief", "释义速览")
            dgvLogs.Columns.Add("colCount", "查询次数")
            dgvLogs.Columns.Add("colDate", "最后查询日期")

            dgvLogs.Columns(0).FillWeight = 22
            dgvLogs.Columns(1).FillWeight = 18
            dgvLogs.Columns(2).FillWeight = 40
            dgvLogs.Columns(3).FillWeight = 12
            dgvLogs.Columns(4).FillWeight = 18
            dgvLogs.Columns(3).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            dgvLogs.Columns(4).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        End Sub

        ''' <summary>日志页点击单词：自动切到查词页并查询（含汉译英反查）。</summary>
        Private Sub dgvLogs_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvLogs.CellClick
            If e.RowIndex < 0 OrElse e.RowIndex >= dgvLogs.Rows.Count Then Return
            Dim cell As Object = dgvLogs.Rows(e.RowIndex).Cells(0).Value
            If cell Is Nothing Then Return
            Dim word As String = cell.ToString().Trim()
            If String.IsNullOrWhiteSpace(word) Then Return
            txtWord.Text = word
            ShowPage("query")
            DoQueryInternal(word)
        End Sub

        Private Sub btnRefreshLog_Click(sender As Object, e As EventArgs) Handles btnRefreshLog.Click
            LoadLogs()
        End Sub

    End Class

End Namespace
