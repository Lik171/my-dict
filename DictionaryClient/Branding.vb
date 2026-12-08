Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 个人品牌层：LikWord · 上岸词典。
    ''' 由用户 ID 与备考目标（四六级 / 考研上岸）共同构成，
    ''' 统一品牌名、Logo、配色与导航顺序，保持简洁精致的视觉风格。
    ''' </summary>
    Partial Public Class frmMain

        ''' <summary>品牌名（英文标识）。</summary>
        Friend Const BrandName As String = "LikWord"
        ''' <summary>中文名与定位。</summary>
        Friend Const BrandCn As String = "上岸词典"
        ''' <summary>品牌标语。</summary>
        Friend Const BrandSlogan As String = "四六级 · 考研，一词一岸"
        ''' <summary>个人署名。</summary>
        Friend Const BrandAuthor As String = "Lik171"

        ''' <summary>简洁精致配色：深墨蓝 + 青绿点缀 + 暖金辅助。</summary>
        Friend Shared ReadOnly BrandInk As Color = Color.FromArgb(28, 50, 74)
        Friend Shared ReadOnly BrandTeal As Color = Color.FromArgb(42, 157, 143)
        Friend Shared ReadOnly BrandGold As Color = Color.FromArgb(201, 169, 97)
        Friend Shared ReadOnly BrandPaper As Color = Color.FromArgb(247, 249, 252)

        ''' <summary>品牌 Logo 控件，由 GDI+ 绘制，无外部图片依赖。</summary>
        Private Class BrandLogo
            Inherits Control

            Protected Overrides Sub OnPaint(e As PaintEventArgs)
                MyBase.OnPaint(e)
                Dim g As Graphics = e.Graphics
                g.SmoothingMode = SmoothingMode.AntiAlias

                Dim r As New Rectangle(2, 2, 38, 38)
                Using path As New GraphicsPath()
                    path.AddArc(r, 225, 90)
                    path.AddArc(New Rectangle(r.Right - 14, r.Top, 14, 14), 270, 90)
                    path.AddArc(New Rectangle(r.Right - 14, r.Bottom - 14, 14, 14), 0, 90)
                    path.AddArc(New Rectangle(r.Left, r.Bottom - 14, 14, 14), 90, 90)
                    path.CloseFigure()
                    Using brush As New SolidBrush(BrandTeal)
                        g.FillPath(brush, path)
                    End Using
                End Using

                Using f As New Font("Segoe UI", 17.0!, FontStyle.Bold)
                    Using brush As New SolidBrush(Color.White)
                        g.DrawString("L", f, brush, 10, 6)
                    End Using
                End Using

                ' 底部波浪线：寓意「上岸」
                Using pen As New Pen(BrandGold, 2.0!)
                    g.DrawCurve(pen, New Point() {
                        New Point(9, 29), New Point(16, 26), New Point(23, 30),
                        New Point(30, 26), New Point(36, 29)})
                End Using
            End Sub
        End Class

        ''' <summary>由 frmMain 构造函数在 InitStudyFeatures 之后调用。</summary>
        Friend Sub ApplyBrand()
            Try
                ' 品牌文案
                lblBrand.Text = BrandName
                lblBrandSub.Text = BrandCn & "   " & BrandSlogan
                Me.Text = BrandName & " · " & BrandCn

                ' 标题栏与内容区配色
                pnlHeader.BackColor = BrandPaper
                lblTitle.ForeColor = BrandInk
                lblSubtitle.ForeColor = Muted

                ' 侧栏顶部 Logo（若设计器已有旧 Logo 则替换）
                AddLogoToSidebar()

                ' 统一导航顺序：查词 → 词库 → 日志 → 备考 → 生词 → 测验 → 统计 → 目标 → 关于
                ArrangeNav()

                ' 关于页署名
                ApplyAboutSignature()
            Catch ex As Exception
                ' 品牌化失败不能影响主程序启动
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
            logo.Size = New Size(42, 42)
            logo.Location = New Point(10, 24)
            pnlBrand.Controls.Add(logo)
            logo.BringToFront()

            lblBrand.Location = New Point(58, 18)
            lblBrand.Font = New Font("Segoe UI", 16.0!, FontStyle.Bold)
            lblBrand.ForeColor = Color.White
            lblBrand.Text = BrandName

            lblBrandSub.Location = New Point(22, 66)
            lblBrandSub.Font = New Font("Microsoft YaHei", 8.0!)
            lblBrandSub.ForeColor = BrandGold
            lblBrandSub.Text = BrandCn & "  ·  " & BrandSlogan
        End Sub

        Private Sub ArrangeNav()
            Dim y As Integer = 104
            Dim gapY As Integer = 48
            Dim ordered As Control() = New Control() {
                navQuery, navDict, navLog, navExam, navStudy,
                navQuiz, navStats, navGoal, navAbout}

            For Each c As Control In ordered
                If c Is Nothing Then Continue For
                c.Location = New Point(0, y)
                y += gapY
            Next

            If pnlNavFoot IsNot Nothing Then
                pnlNavFoot.Location = New Point(0, Math.Max(556, y + 8))
            End If
        End Sub

        Private Sub ApplyAboutSignature()
            If pnlAbout Is Nothing Then Return
            For Each c As Control In pnlAbout.Controls
                If c.Name = "lblBrandSignature" Then Return
            Next

            Dim lbl As New Label()
            lbl.Name = "lblBrandSignature"
            lbl.Text = BrandName & " · " & BrandCn & "    by " & BrandAuthor &
                       vbCrLf & BrandSlogan
            lbl.Font = New Font("Microsoft YaHei", 9.0!)
            lbl.ForeColor = BrandInk
            lbl.AutoSize = True
            lbl.Location = New Point(28, 420)
            pnlAbout.Controls.Add(lbl)
        End Sub

    End Class

End Namespace
