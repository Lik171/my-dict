Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 品牌与视觉层：系统名「个人词典」。
    ''' 配色用明快的青绿主色 + 珊瑚点缀，深青侧栏，米白底，避免整屏灰调。
    ''' Logo 用 GDI+ 绘制一本摊开的书与一片叶，无外部图片依赖。
    ''' </summary>
    Partial Public Class frmMain

        Friend Const BrandName As String = "个人词典"
        Friend Const BrandCn As String = "ENGLISH · CHINESE"
        Friend Const BrandSlogan As String = "查词 · 积累 · 记忆"
        Friend Const BrandAuthor As String = "Lik171"
        Friend Const RepoUrl As String = "https://github.com/Lik171/my-dict"

        ' 主色：青绿（活泼但不刺眼）+ 珊瑚（强调）+ 琥珀（点亮）
        Friend Shared ReadOnly BrandInk As Color = Color.FromArgb(40, 57, 68)       ' 主文字 墨青
        Friend Shared ReadOnly BrandTeal As Color = Color.FromArgb(18, 150, 139)    ' 主色 青绿
        Friend Shared ReadOnly BrandTealDark As Color = Color.FromArgb(12, 122, 113)
        Friend Shared ReadOnly BrandTealSoft As Color = Color.FromArgb(224, 243, 239)
        Friend Shared ReadOnly BrandCoral As Color = Color.FromArgb(240, 114, 84)   ' 点缀 珊瑚
        Friend Shared ReadOnly BrandCoralSoft As Color = Color.FromArgb(253, 233, 227)
        Friend Shared ReadOnly BrandAmber As Color = Color.FromArgb(245, 170, 60)   ' 高亮 琥珀
        Friend Shared ReadOnly BrandSky As Color = Color.FromArgb(74, 159, 216)     ' 辅助 天空蓝
        Friend Shared ReadOnly BrandPaper As Color = Color.FromArgb(250, 250, 247)  ' 画布
        Friend Shared ReadOnly BrandLine As Color = Color.FromArgb(226, 232, 231)   ' 分隔线

        Friend Shared ReadOnly NavBack As Color = Color.FromArgb(29, 74, 82)        ' 侧栏 深青
        Friend Shared ReadOnly NavBackDark As Color = Color.FromArgb(22, 60, 67)
        Friend Shared ReadOnly NavBackSoft As Color = Color.FromArgb(43, 97, 105)
        Friend Shared ReadOnly NavActiveBack As Color = Color.White
        Friend Shared ReadOnly NavActiveText As Color = Color.FromArgb(16, 96, 90)
        Friend Shared ReadOnly NavText As Color = Color.FromArgb(178, 208, 206)

        ''' <summary>自然风格 Logo：一本摊开的书 + 一片叶。</summary>
        Private Class BrandLogo
            Inherits Control

            Protected Overrides Sub OnPaint(e As PaintEventArgs)
                MyBase.OnPaint(e)
                Dim g As Graphics = e.Graphics
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.Clear(NavBackDark)

                ' 摊开的书：两片柔和的书页
                Using leftBrush As New SolidBrush(Color.FromArgb(247, 252, 250))
                    g.FillPolygon(leftBrush, New Point() {
                        New Point(7, 11), New Point(19, 15), New Point(19, 34), New Point(7, 30)})
                End Using
                Using rightBrush As New SolidBrush(Color.FromArgb(214, 238, 233))
                    g.FillPolygon(rightBrush, New Point() {
                        New Point(20, 15), New Point(32, 11), New Point(32, 30), New Point(20, 34)})
                End Using

                ' 书脊
                Using pen As New Pen(BrandTeal, 1.3F)
                    g.DrawLine(pen, 19.5F, 15, 19.5F, 34)
                End Using

                ' 叶片：珊瑚色，取「生长、积累」之意
                Using leafBrush As New SolidBrush(BrandCoral)
                    Dim path As New GraphicsPath()
                    path.AddBezier(31, 9, 37, 3, 41, 8, 34, 15)
                    path.CloseFigure()
                    g.FillPath(leafBrush, path)
                    path.Dispose()
                End Using
            End Sub
        End Class

        Friend Sub ApplyBrand()
            Try
                lblBrand.Text = BrandName
                lblBrandSub.Text = BrandCn
                Me.Text = BrandName

                pnlHeader.BackColor = Color.White
                lblTitle.ForeColor = BrandInk
                lblTitle.Font = New Font("Microsoft YaHei", 17.0!, FontStyle.Bold)
                lblSubtitle.ForeColor = Color.FromArgb(122, 138, 146)
                lblSubtitle.Font = New Font("Microsoft YaHei", 9.5!)

                AddHeaderAccent()
                AddLogoToSidebar()
                ArrangeNav()
                If Not _navResizeHooked Then
                    _navResizeHooked = True
                    AddHandler pnlNav.Resize, Sub(s1, e1) ArrangeNav()
                End If
                StyleQueryDetails()
                StyleAllGrids()
                BuildQueryLayout()
                BuildAboutPage()
                EnsureBackButton()
            Catch ex As Exception
                System.Diagnostics.Debug.WriteLine("ApplyBrand: " & ex.Message)
            End Try
        End Sub

        ''' <summary>标题栏底部一条青绿细线，给纯白头部一点颜色。</summary>
        Private Sub AddHeaderAccent()
            If pnlHeader Is Nothing Then Return
            For Each c As Control In pnlHeader.Controls
                If c.Name = "headerAccent" Then Return
            Next
            Dim line As New Panel()
            line.Name = "headerAccent"
            line.Height = 3
            line.Dock = DockStyle.Bottom
            line.BackColor = BrandTeal
            pnlHeader.Controls.Add(line)
            line.SendToBack()
        End Sub

        Private Sub AddLogoToSidebar()
            If pnlBrand Is Nothing Then Return
            For Each c As Control In pnlBrand.Controls
                If c.Name = "brandLogo" Then Return
            Next

            Dim logo As New BrandLogo()
            logo.Name = "brandLogo"
            logo.Size = New Size(40, 40)
            logo.Location = New Point(12, 24)
            pnlBrand.Controls.Add(logo)
            logo.BringToFront()

            lblBrand.Location = New Point(58, 22)
            lblBrand.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            lblBrand.ForeColor = Color.FromArgb(248, 252, 251)
            lblBrand.Text = BrandName

            lblBrandSub.Location = New Point(22, 66)
            lblBrandSub.Font = New Font("Segoe UI", 8.0!)
            lblBrandSub.ForeColor = Color.FromArgb(150, 190, 188)
            lblBrandSub.Text = BrandCn
        End Sub

        ''' <summary>
        ''' 八项导航紧凑排布：按钮高 40，间距 42，从 y=100 开始到 394，
        ''' 给底部用户信息（520 起）留出足够空间，彻底消除文字重叠。
        ''' </summary>
        Private Sub ArrangeNav()
            If pnlNav Is Nothing Then Return
            Dim ordered As Control() = New Control() {
                navQuery, navDict, navLog, navExam, navStudy,
                navQuiz, navGoal, navAbout}
            Dim texts As String() = New String() {
                "查词", "词库", "学习日志", "备考词单", "生词本",
                "单词测验", "目标打卡", "关于"}

            ' 按侧栏真实高度均分：品牌区之下、用户栏之上，任何 DPI 都不会压字。
            Dim top As Integer = If(pnlBrand IsNot Nothing, pnlBrand.Bottom, 96) + 6
            Dim footTop As Integer = If(pnlNavFoot IsNot Nothing,
                                        pnlNavFoot.Top, pnlNav.Height - 80)
            Dim navBottom As Integer = Math.Max(top + 8 * 26, footTop - 6)
            Dim gap As Integer = Math.Max(26, (navBottom - top) \ ordered.Length)

            For i As Integer = 0 To ordered.Length - 1
                Dim c As Control = ordered(i)
                If c Is Nothing Then Continue For
                c.Location = New Point(0, top + i * gap)
                c.Size = New Size(pnlNav.Width, Math.Max(24, gap - 4))
                Dim b As Button = TryCast(c, Button)
                If b IsNot Nothing AndAlso i < texts.Length Then
                    b.Text = texts(i)
                    b.Font = New Font("Microsoft YaHei", 10.5!)
                    b.TextAlign = ContentAlignment.MiddleLeft
                    b.Padding = New Padding(Math.Max(16, pnlNav.Width \ 7), 0, 0, 0)
                End If
            Next

            If lblNavUser IsNot Nothing Then
                lblNavUser.Location = New Point(Math.Max(12, pnlNav.Width \ 8), footTop + 14)
                lblNavUser.ForeColor = Color.FromArgb(226, 246, 243)
                lblNavUser.Font = New Font("Microsoft YaHei", 9.5!)
            End If
            If lblNavTip IsNot Nothing Then
                lblNavTip.Location = New Point(Math.Max(12, pnlNav.Width \ 8), footTop + 42)
                lblNavTip.ForeColor = Color.FromArgb(140, 178, 176)
                lblNavTip.Font = New Font("Microsoft YaHei", 8.0!)
                lblNavTip.Text = "本地服务 · 数据自持"
            End If
        End Sub

        ''' <summary>
        ''' 查词页详情样式：四个释义框改为浅色柔和底、无边框，
        ''' 去掉上世纪风格的灰色滚动框；朗读按钮移到单词标题右侧。
        ''' </summary>
        Private Sub StyleQueryDetails()
            Dim soft As Color = Color.FromArgb(246, 249, 248)
            Dim detailFont As New Font("Microsoft YaHei", 10.5!)
            For Each tb As TextBox In New TextBox() {txtChinese, txtEnglish, txtPhrases, txtExample}
                tb.BackColor = soft
                tb.BorderStyle = BorderStyle.None
                tb.Font = detailFont
                tb.ForeColor = BrandInk
            Next

            If lblWordBig IsNot Nothing Then
                lblWordBig.ForeColor = BrandInk
                lblWordBig.Font = New Font("Microsoft YaHei", 25.0!, FontStyle.Bold)
            End If
            If lblPhonetic IsNot Nothing Then lblPhonetic.ForeColor = Color.FromArgb(122, 138, 146)

            For Each lbl As Label In New Label() {
                lblChineseTitle, lblEnglishTitle, lblPhrasesTitle, lblExampleTitle}
                lbl.ForeColor = BrandTeal
                lbl.Font = New Font("Microsoft YaHei", 9.5!, FontStyle.Bold)
            Next

            If btnQuery IsNot Nothing Then
                btnQuery.BackColor = BrandTeal
                btnQuery.ForeColor = Color.White
                btnQuery.FlatAppearance.BorderSize = 0
                btnQuery.FlatAppearance.MouseOverBackColor = BrandTealDark
                btnQuery.Font = New Font("Microsoft YaHei", 10.0!, FontStyle.Bold)
            End If

            If _btnSpeak IsNot Nothing Then
                _btnSpeak.Text = "朗读"
                _btnSpeak.Size = New Size(60, 28)
                _btnSpeak.BackColor = BrandTealSoft
                _btnSpeak.ForeColor = BrandTealDark
                _btnSpeak.FlatAppearance.BorderSize = 0
                _btnSpeak.FlatAppearance.MouseOverBackColor = Color.FromArgb(204, 234, 228)
                _btnSpeak.Font = New Font("Microsoft YaHei", 9.0!)
            End If
        End Sub

        ' ==================== 表格统一样式 ====================

        ''' <summary>给所有数据表格统一成轻盈的现代样式：青绿表头、无竖线、柔和选中色。</summary>
        Private Sub StyleAllGrids()
            StyleGrid(dgvDict, BrandTealSoft)
            StyleGrid(dgvLogs, BrandTealSoft)
            StyleGrid(dgvStudy, BrandTealSoft)
            StyleGrid(dgvExam, BrandTealSoft)
        End Sub

        Friend Sub StyleGrid(g As DataGridView, headerTint As Color)
            If g Is Nothing Then Return
            g.EnableHeadersVisualStyles = False
            g.BackgroundColor = Color.White
            g.BorderStyle = BorderStyle.None
            g.GridColor = Color.FromArgb(237, 242, 241)
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
            g.ColumnHeadersHeight = 38
            g.ColumnHeadersDefaultCellStyle.BackColor = headerTint
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(24, 92, 86)
            g.ColumnHeadersDefaultCellStyle.Font = New Font("Microsoft YaHei", 9.5!, FontStyle.Bold)
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerTint
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(24, 92, 86)
            g.ColumnHeadersDefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
            g.DefaultCellStyle.Font = New Font("Microsoft YaHei", 9.5!)
            g.DefaultCellStyle.ForeColor = BrandInk
            g.DefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 238, 234)
            g.DefaultCellStyle.SelectionForeColor = BrandInk
            g.DefaultCellStyle.BackColor = Color.White
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(251, 252, 251)
            g.RowTemplate.Height = 30
            g.RowHeadersVisible = False
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        End Sub

        ' ==================== 关于页 + 社区交流 ====================

        Private _pnlAboutCommunity As Panel = Nothing
        Private _lblRepoLine As Label = Nothing
        Private _navResizeHooked As Boolean = False

        ''' <summary>
        ''' 关于页：上方项目说明，下方「社区共建 · 与作者交流」卡片。
        ''' 卡片里是真的能点的入口：投稿新词、反馈问题、检查更新、复制仓库地址。
        ''' </summary>
        Private Sub BuildAboutPage()
            If pnlAbout Is Nothing Then Return

            ' 关于页内容比一屏略高（尤其在小屏 / 高 DPI 下），
            ' 允许滚动，保证「社区共建」卡片始终能看到，不会被窗口底边切掉。
            pnlAbout.AutoScroll = True

            lblAboutTitle.Text = BrandName
            lblAboutTitle.Font = New Font("Microsoft YaHei", 22.0!, FontStyle.Bold)
            lblAboutTitle.ForeColor = BrandInk
            lblAboutTitle.Location = New Point(28, 14)

            For Each c As Control In pnlAbout.Controls
                If c.Name = "lblAboutSlogan" Then GoTo SkipSlogan
            Next
            Dim slogan As New Label()
            slogan.Name = "lblAboutSlogan"
            slogan.Text = "轻量级桌面个人词典 · 纯文本数据 · 本地自持"
            slogan.Font = New Font("Microsoft YaHei", 10.0!)
            slogan.ForeColor = BrandTeal
            slogan.AutoSize = True
            slogan.Location = New Point(30, 62)
            pnlAbout.Controls.Add(slogan)
SkipSlogan:

            lblAboutBody.Font = New Font("Microsoft YaHei", 10.0!)
            lblAboutBody.ForeColor = Color.FromArgb(72, 88, 98)
            lblAboutBody.Location = New Point(30, 96)
            lblAboutBody.Size = New Size(pnlAbout.ClientSize.Width - 60, 178)
            lblAboutBody.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            lblAboutBody.Text =
                "这是一个跑在本机的 C/S 架构个人词典：服务端通过 TCP 短连接提供查词、生词本与统计，" &
                "客户端是 WinForms 界面；所有数据都是四个纯文本文件，随时能打开查看、备份和迁移。" & Environment.NewLine &
                Environment.NewLine &
                "公共词库 14,000 余条，另附 5,000 余条四六级 / 考研真题高频词；" &
                "查过的词会进入学习日志，可按 1 / 2 / 4 / 7 / 15 / 30 天安排复习。" & Environment.NewLine &
                Environment.NewLine &
                "技术：VB.NET · .NET Framework 4.8 · 无第三方依赖 · 无数据库"

            BuildCommunityCard()
            LayoutAboutPage()
            AddHandler pnlAbout.Resize, Sub(s2, e2) LayoutAboutPage()
        End Sub

        ''' <summary>关于页按窗口比例分配：上说明、下社区卡片，避免一边挤一边空或压字。</summary>
        ''' <summary>页面切换或窗口变化后重排品牌相关布局，保证按真实尺寸计算。</summary>
        Friend Sub RefreshBrandLayout()
            ArrangeNav()
            LayoutQueryPage()
            LayoutAboutPage()
            LayoutQuizPage()
            LayoutGoalPage()
        End Sub

        ''' <summary>标题栏右上角的「← 返回」：只有从别的页面跳过来时才出现。</summary>
        Private Sub EnsureBackButton()
            If _btnBack IsNot Nothing OrElse pnlHeader Is Nothing Then Return

            _btnBack = New Button()
            _btnBack.Name = "btnBack"
            _btnBack.Text = "← 返回"
            _btnBack.Size = New Size(104, 32)
            _btnBack.FlatStyle = FlatStyle.Flat
            _btnBack.FlatAppearance.BorderSize = 1
            _btnBack.FlatAppearance.BorderColor = BrandLine
            _btnBack.FlatAppearance.MouseOverBackColor = BrandTealSoft
            _btnBack.BackColor = Color.White
            _btnBack.ForeColor = BrandTealDark
            _btnBack.Font = New Font("Microsoft YaHei", 9.5!)
            _btnBack.Cursor = Cursors.Hand
            _btnBack.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            _btnBack.Visible = False
            AddHandler _btnBack.Click, Sub(s, e) GoBack()
            pnlHeader.Controls.Add(_btnBack)
            PositionBackButton()
            AddHandler pnlHeader.Resize, Sub(s, e) PositionBackButton()
        End Sub

        Private Sub PositionBackButton()
            If _btnBack Is Nothing OrElse pnlHeader Is Nothing Then Return
            Dim x As Integer = Math.Max(120, pnlHeader.ClientSize.Width - _btnBack.Width - 24)
            _btnBack.Location = New Point(x, 20)
        End Sub

        Private Sub LayoutAboutPage()
            If pnlAbout Is Nothing Then Return
            Dim w As Integer = pnlAbout.ClientSize.Width
            Dim h As Integer = pnlAbout.ClientSize.Height
            Dim cw As Integer = Math.Min(Math.Max(320, w - 56), 900)
            Dim left As Integer = Math.Max(28, (w - cw) \ 2)

            ' 按说明文字的真实高度决定卡片位置，避免中间空一大片
            Dim th As Integer = TextRenderer.MeasureText(lblAboutBody.Text, lblAboutBody.Font,
                                                         New Size(cw, 4000),
                                                         TextFormatFlags.WordBreak).Height
            ' 卡片紧跟在说明文字下面，不再用「页面高度的百分比」估位置，
            ' 这样无论窗口多高多宽都不会压到正文。
            Dim cardTop As Integer = 96 + th + 22
            lblAboutBody.Height = th

            If lblAboutTitle IsNot Nothing Then lblAboutTitle.Left = left + 2
            For Each c As Control In pnlAbout.Controls
                If c.Name = "lblAboutSlogan" Then c.Left = left + 4
            Next
            lblAboutBody.Left = left + 2
            lblAboutBody.Width = cw

            If _pnlAboutCommunity IsNot Nothing Then
                ' 卡片贴合内容高度，不再拉到页面底部留一大片空白
                _pnlAboutCommunity.SetBounds(left, cardTop, cw, 204)
            End If
        End Sub

        Private Sub BuildCommunityCard()
            If _pnlAboutCommunity IsNot Nothing Then Return

            Dim card As New Panel()
            card.Name = "pnlAboutCommunity"
            card.Location = New Point(28, 292)
            card.Size = New Size(pnlAbout.ClientSize.Width - 56, 204)
            card.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            card.BackColor = Color.White
            AddHandler card.Paint, AddressOf CommunityCard_Paint
            pnlAbout.Controls.Add(card)
            _pnlAboutCommunity = card

            Dim head As New Label()
            head.Text = "社区共建 · 与作者交流"
            head.Font = New Font("Microsoft YaHei", 12.0!, FontStyle.Bold)
            head.ForeColor = BrandInk
            head.AutoSize = True
            head.Location = New Point(20, 14)
            card.Controls.Add(head)

            Dim desc As New Label()
            desc.Text = "不用注册 GitHub，也不用打开邮箱。点「给作者留言」，留言会存到服务端电脑的 " &
                        "data\feedback.txt，作者用作者账号登录后在「查看留言」里读；" &
                        "合并进公共词库后，点「检查词库更新」即可拉到本地。"
            desc.Font = New Font("Microsoft YaHei", 9.5!)
            desc.ForeColor = Color.FromArgb(104, 120, 128)
            desc.Location = New Point(20, 42)
            desc.Size = New Size(card.Width - 40, 48)
            desc.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            card.Controls.Add(desc)

            Dim btnFeedback As Button = MakeFlatButton("给作者留言", 20, 92, 120, 34, True)
            AddHandler btnFeedback.Click, AddressOf btnAboutFeedback_Click
            card.Controls.Add(btnFeedback)

            Dim btnSubmit As Button = MakeFlatButton("投稿新词", 152, 92, 108, 34, False)
            AddHandler btnSubmit.Click, AddressOf btnAboutSubmit_Click
            card.Controls.Add(btnSubmit)

            ' 作者侧：直接在自己的客户端里翻看收到的留言。
            ' 这块只对作者账号显示，普通用户看不到入口。
            _btnInbox = MakeFlatButton("查看留言", 272, 92, 104, 34, False)
            _btnInbox.Visible = _isAuthor
            _btnInbox.Enabled = _isAuthor
            AddHandler _btnInbox.Click, AddressOf btnAboutInbox_Click
            card.Controls.Add(_btnInbox)

            ' 「检查词库更新」靠右放，和左侧几个主动作拉开，卡片两头都不会空。
            If _btnCheckUpdate IsNot Nothing Then
                _btnCheckUpdate.Text = "检查词库更新"
                _btnCheckUpdate.Size = New Size(126, 34)
                _btnCheckUpdate.Location = New Point(Math.Max(388, card.Width - 146), 94)
                _btnCheckUpdate.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                _btnCheckUpdate.BackColor = BrandCoral
                _btnCheckUpdate.ForeColor = Color.White
                _btnCheckUpdate.FlatAppearance.BorderSize = 0
                _btnCheckUpdate.FlatAppearance.MouseOverBackColor = Color.FromArgb(216, 96, 68)
                _btnCheckUpdate.Font = New Font("Microsoft YaHei", 9.0!)
                card.Controls.Add(_btnCheckUpdate)
            End If

            _lblRepoLine = New Label()
            _lblRepoLine.Name = "lblRepoLine"
            _lblRepoLine.Text = "作者 " & BrandAuthor & "　·　项目主页 github.com/Lik171/my-dict"
            _lblRepoLine.Font = New Font("Segoe UI", 9.0!)
            _lblRepoLine.ForeColor = BrandTealDark
            _lblRepoLine.AutoSize = True
            _lblRepoLine.Cursor = Cursors.Hand
            _lblRepoLine.Location = New Point(20, 170)
            AddHandler _lblRepoLine.Click, AddressOf btnAboutRepo_Click
            card.Controls.Add(_lblRepoLine)

            If _lblUpdateStatus IsNot Nothing Then
                _lblUpdateStatus.Location = New Point(20, 138)
                _lblUpdateStatus.Size = New Size(Math.Max(120, card.Width - 40), 22)
                _lblUpdateStatus.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
                _lblUpdateStatus.Text = "断网不影响查词，更新失败会自动降级。"
                card.Controls.Add(_lblUpdateStatus)
            End If
        End Sub

        Private Sub CommunityCard_Paint(sender As Object, e As PaintEventArgs)
            Dim p As Panel = TryCast(sender, Panel)
            If p Is Nothing Then Return
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using pen As New Pen(BrandLine, 1.0F)
                Dim path As GraphicsPath = RoundRect(New Rectangle(0, 0, p.Width - 1, p.Height - 1), 10)
                g.DrawPath(pen, path)
                path.Dispose()
            End Using
            Using accent As New SolidBrush(BrandTeal)
                g.FillRectangle(accent, New Rectangle(0, 14, 4, p.Height - 28))
            End Using
        End Sub

        Friend Shared Function RoundRect(r As Rectangle, radius As Integer) As GraphicsPath
            Dim d As Integer = Math.Max(1, radius * 2)
            Dim path As New GraphicsPath()
            path.AddArc(r.X, r.Y, d, d, 180, 90)
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90)
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
            path.CloseFigure()
            Return path
        End Function

        Friend Function MakeFlatButton(text As String, x As Integer, y As Integer,
                                       w As Integer, h As Integer, primary As Boolean) As Button
            Dim b As New Button()
            b.Text = text
            b.Location = New Point(x, y)
            b.Size = New Size(w, h)
            b.Font = New Font("Microsoft YaHei", 9.0!)
            b.FlatStyle = FlatStyle.Flat
            b.Cursor = Cursors.Hand
            b.UseVisualStyleBackColor = False
            If primary Then
                b.BackColor = BrandTeal
                b.ForeColor = Color.White
                b.FlatAppearance.BorderSize = 0
                b.FlatAppearance.MouseOverBackColor = BrandTealDark
            Else
                b.BackColor = Color.White
                b.ForeColor = BrandInk
                b.FlatAppearance.BorderSize = 1
                b.FlatAppearance.BorderColor = Color.FromArgb(212, 224, 222)
                b.FlatAppearance.MouseOverBackColor = BrandTealSoft
            End If
            Return b
        End Function

        Private Sub OpenExternal(url As String)
            Try
                System.Diagnostics.Process.Start(url)
            Catch ex As Exception
                MessageBox.Show("打开浏览器失败：" & ex.Message & Environment.NewLine & url,
                                "打开链接", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End Try
        End Sub

        ''' <summary>通用留言：类型可选，标题留空由用户自己填。</summary>
        Private Sub btnAboutFeedback_Click(sender As Object, e As EventArgs)
            Using dlg As New frmFeedback(_username, "使用问题", "", "")
                dlg.ShowDialog(Me)
            End Using
        End Sub

        ''' <summary>
        ''' 投稿新词：带上查词页当前的单词，正文预填好模板，
        ''' 用户只需要补释义，点发送就直达作者，全程不离开系统。
        ''' </summary>
        Private Sub btnAboutSubmit_Click(sender As Object, e As EventArgs)
            Dim word As String = txtWord.Text.Trim()
            Dim title As String = If(word.Length > 0, "[词条投稿] " & word, "")
            Dim body As New Text.StringBuilder()
            If word.Length > 0 Then
                body.AppendLine("单词：" & word)
            Else
                body.AppendLine("单词：")
            End If
            body.AppendLine("音标：")
            body.AppendLine("中文释义：")
            body.AppendLine("英文释义：")
            body.AppendLine("例句：")
            body.AppendLine()
            body.AppendLine("（补完上面的空就行，不用管格式）")

            Using dlg As New frmFeedback(_username, "投稿新词", title, body.ToString())
                dlg.ShowDialog(Me)
            End Using
        End Sub

        ''' <summary>项目主页：GitHub 只是作者的作品展示，不是使用系统的必经步骤。</summary>
        Private Sub btnAboutRepo_Click(sender As Object, e As EventArgs)
            OpenExternal(RepoUrl)
        End Sub

        ''' <summary>留言收件箱：留言落在 data\feedback.txt，这里直接读回来展示（仅作者可用）。</summary>
        Private Sub btnAboutInbox_Click(sender As Object, e As EventArgs)
            If Not _isAuthor Then Return
            Using dlg As New frmInbox(_username)
                dlg.ShowDialog(Me)
            End Using
        End Sub

    End Class

End Namespace
