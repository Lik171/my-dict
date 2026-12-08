Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 品牌与视觉层：系统名「个人词典」，莫兰迪低饱和配色。
    ''' Logo 用 GDI+ 绘制一本摊开的书与一片柔和的叶，自然克制，无外部图片依赖。
    ''' 同时统一九项导航的紧凑布局，避免与底部用户信息栏重叠。
    ''' </summary>
    Partial Public Class frmMain

        Friend Const BrandName As String = "个人词典"
        Friend Const BrandCn As String = "ENGLISH · CHINESE"
        Friend Const BrandSlogan As String = "查词 · 积累 · 记忆"
        Friend Const BrandAuthor As String = "Lik171"

        ' 莫兰迪色系：低饱和、灰调、柔和
        Friend Shared ReadOnly BrandInk As Color = Color.FromArgb(74, 79, 82)      ' 石墨灰
        Friend Shared ReadOnly BrandTeal As Color = Color.FromArgb(126, 150, 145)  ' 莫兰迪绿
        Friend Shared ReadOnly BrandGold As Color = Color.FromArgb(185, 159, 151)  ' 莫兰迪藕粉
        Friend Shared ReadOnly BrandPaper As Color = Color.FromArgb(244, 241, 235) ' 米白
        Friend Shared ReadOnly BrandLine As Color = Color.FromArgb(223, 220, 212)  ' 浅灰边

        ''' <summary>自然风格 Logo：一本摊开的书 + 一片叶。</summary>
        Private Class BrandLogo
            Inherits Control

            Protected Overrides Sub OnPaint(e As PaintEventArgs)
                MyBase.OnPaint(e)
                Dim g As Graphics = e.Graphics
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.Clear(Color.FromArgb(101, 117, 125))

                ' 摊开的书：两片柔和的浅色书页
                Using leftBrush As New SolidBrush(Color.FromArgb(232, 228, 216))
                    g.FillPolygon(leftBrush, New Point() {
                        New Point(8, 12), New Point(19, 15), New Point(19, 33), New Point(8, 30)})
                End Using
                Using rightBrush As New SolidBrush(Color.FromArgb(218, 214, 201))
                    g.FillPolygon(rightBrush, New Point() {
                        New Point(20, 15), New Point(31, 12), New Point(31, 30), New Point(20, 33)})
                End Using

                ' 书脊
                Using pen As New Pen(Color.FromArgb(150, 165, 170), 1.2!)
                    g.DrawLine(pen, 19, 15, 19, 33)
                End Using

                ' 叶片：温和的灰绿，取「成长、积累」之意
                Using leafBrush As New SolidBrush(Color.FromArgb(168, 190, 176))
                    Dim path As New GraphicsPath()
                    path.AddBezier(31, 10, 36, 4, 40, 8, 34, 15)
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
                lblSubtitle.ForeColor = Muted

                AddLogoToSidebar()
                ArrangeNav()
                StyleQueryDetails()
                ApplyAboutSignature()
            Catch ex As Exception
                System.Diagnostics.Debug.WriteLine("ApplyBrand: " & ex.Message)
            End Try
        End Sub

        Private Sub AddLogoToSidebar()
            If pnlBrand Is Nothing Then Return
            For Each c As Control In pnlBrand.Controls
                If c.Name = "brandLogo" Then Return
            Next

            Dim logo As New BrandLogo()
            logo.Name = "brandLogo"
            logo.Size = New Size(40, 40)
            logo.Location = New Point(12, 26)
            pnlBrand.Controls.Add(logo)
            logo.BringToFront()

            lblBrand.Location = New Point(58, 24)
            lblBrand.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            lblBrand.ForeColor = Color.FromArgb(244, 241, 235)
            lblBrand.Text = BrandName

            lblBrandSub.Location = New Point(22, 68)
            lblBrandSub.Font = New Font("Segoe UI", 8.0!)
            lblBrandSub.ForeColor = Color.FromArgb(206, 199, 186)
            lblBrandSub.Text = BrandCn
        End Sub

        ''' <summary>
        ''' 九项导航紧凑排布：按钮高 40，间距 42，从 y=100 开始到 448，
        ''' 给底部用户信息（520 起）留出足够空间，彻底消除文字重叠。
        ''' </summary>
        Private Sub ArrangeNav()
            Dim ordered As Control() = New Control() {
                navQuery, navDict, navLog, navExam, navStudy,
                navQuiz, navStats, navGoal, navAbout}
            Dim texts As String() = New String() {
                "查词", "词库", "学习日志", "备考词单", "生词本",
                "单词测验", "学习统计", "目标打卡", "关于"}

            For i As Integer = 0 To ordered.Length - 1
                Dim c As Control = ordered(i)
                If c Is Nothing Then Continue For
                c.Size = New Size(180, 40)
                c.Location = New Point(0, 100 + i * 42)
                Dim b As Button = TryCast(c, Button)
                If b IsNot Nothing AndAlso i < texts.Length Then
                    b.Text = texts(i)
                    b.Font = New Font("Microsoft YaHei", 10.5!)
                    b.TextAlign = ContentAlignment.MiddleLeft
                    b.Padding = New Padding(24, 0, 0, 0)
                End If
            Next

            ' 底部用户信息与提示归位到窗口底部
            If lblNavUser IsNot Nothing Then
                lblNavUser.Location = New Point(20, 528)
                lblNavUser.ForeColor = Color.FromArgb(222, 216, 205)
                lblNavUser.Font = New Font("Microsoft YaHei", 9.5!)
            End If
            If lblNavTip IsNot Nothing Then
                lblNavTip.Location = New Point(20, 558)
                lblNavTip.ForeColor = Color.FromArgb(176, 188, 190)
                lblNavTip.Font = New Font("Microsoft YaHei", 8.0!)
                lblNavTip.Text = "本地服务 · 数据自持"
            End If
        End Sub

        ''' <summary>
        ''' 查词页详情样式：四个释义框改为浅米色柔和底、无边框、宽松内边距，
        ''' 去掉上世纪风格的灰色滚动框；朗读按钮移到单词标题右侧。
        ''' </summary>
        Private Sub StyleQueryDetails()
            Dim soft As Color = Color.FromArgb(248, 246, 240)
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
            If lblPhonetic IsNot Nothing Then lblPhonetic.ForeColor = Muted

            ' 四个区块标题统一为莫兰迪绿，去掉刺眼金黄色
            For Each lbl As Label In New Label() {
                lblChineseTitle, lblEnglishTitle, lblPhrasesTitle, lblExampleTitle}
                lbl.ForeColor = BrandTeal
                lbl.Font = New Font("Microsoft YaHei", 9.5!, FontStyle.Bold)
            Next

            If btnQuery IsNot Nothing Then
                btnQuery.BackColor = BrandTeal
                btnQuery.Text = "查询"
            End If

            ' 朗读按钮：移到单词标题右侧，与单词放在一起
            If _btnSpeak IsNot Nothing Then
                _btnSpeak.Text = "朗读"
                _btnSpeak.Location = New Point(lblWordBig.Left + 210, 30)
                _btnSpeak.Size = New Size(72, 28)
                _btnSpeak.BackColor = soft
                _btnSpeak.ForeColor = BrandTeal
                _btnSpeak.FlatAppearance.BorderColor = BrandLine
                _btnSpeak.Font = New Font("Microsoft YaHei", 9.0!)
            End If
        End Sub

        Private Sub ApplyAboutSignature()
            If pnlAbout Is Nothing Then Return
            For Each c As Control In pnlAbout.Controls
                If c.Name = "lblBrandSignature" Then Return
            Next

            Dim lbl As New Label()
            lbl.Name = "lblBrandSignature"
            lbl.Text = BrandName & "    by " & BrandAuthor
            lbl.Font = New Font("Microsoft YaHei", 9.0!)
            lbl.ForeColor = BrandInk
            lbl.AutoSize = True
            lbl.Location = New Point(28, 420)
            pnlAbout.Controls.Add(lbl)
        End Sub

    End Class

End Namespace
