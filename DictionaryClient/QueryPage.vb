Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 查词页布局：限宽居中 + 详情区按内容自适应高度。
    '''
    ''' 以前四个释义块用百分比行高，窗口一放大，每块就被拉成竖长条、
    ''' 四条灰色滚动条并排，既挤又空。现在改成「一列自然高度 + 一条整体滚动条」：
    '''   · 整页限宽 880 居中，窗口再宽也不会把文字拉成一条；
    '''   · 每个区块的高度按实际文字量算，短就矮、长就高；
    '''   · 内容超出时只出现一条滚动条，跟随阅读，而不是四块各滚各的。
    ''' </summary>
    Partial Public Class frmMain

        Private _pnlQueryInner As Panel = Nothing
        Private _pnlDetailScroll As Panel = Nothing
        Private _detailTitles As Label() = Nothing
        Private _detailBoxes As TextBox() = Nothing
        Private _layingOutQuery As Boolean = False

        Private Const QueryMaxWidth As Integer = 880

        Friend Sub BuildQueryLayout()
            If pnlQuery Is Nothing OrElse _pnlQueryInner IsNot Nothing Then Return

            _pnlQueryInner = New Panel()
            _pnlQueryInner.Name = "pnlQueryInner"
            _pnlQueryInner.BackColor = BrandPaper
            pnlQuery.Controls.Add(_pnlQueryInner)

            ' 搜索卡、提示语、结果卡搬进限宽容器
            For Each c As Control In New Control() {pnlSearchCard, lblSearchHint, pnlResultCard}
                If c.Parent IsNot Nothing Then c.Parent.Controls.Remove(c)
                _pnlQueryInner.Controls.Add(c)
            Next

            pnlSearchCard.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            lblSearchHint.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            pnlResultCard.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                                   AnchorStyles.Left Or AnchorStyles.Right

            ' 「录入为新词」收进结果卡标题区：始终贴着当前单词，不用到页面底部找
            pnlQuery.Controls.Remove(btnAddWord)
            pnlResultCard.Controls.Add(btnAddWord)
            btnAddWord.Text = "＋ 录入为新词"
            btnAddWord.Size = New Size(140, 32)
            btnAddWord.Font = New Font("Microsoft YaHei", 9.0!, FontStyle.Bold)
            btnAddWord.BackColor = BrandCoral
            btnAddWord.ForeColor = Color.White
            btnAddWord.FlatStyle = FlatStyle.Flat
            btnAddWord.FlatAppearance.BorderSize = 0
            btnAddWord.FlatAppearance.MouseOverBackColor = Color.FromArgb(216, 96, 68)
            btnAddWord.Anchor = AnchorStyles.Top Or AnchorStyles.Left

            ' 详情区：整块可滚动
            _pnlDetailScroll = New Panel()
            _pnlDetailScroll.Name = "pnlDetailScroll"
            _pnlDetailScroll.BackColor = Color.White
            _pnlDetailScroll.AutoScroll = True
            pnlResultCard.Controls.Add(_pnlDetailScroll)

            _detailTitles = New Label() {lblChineseTitle, lblEnglishTitle, lblPhrasesTitle, lblExampleTitle}
            _detailBoxes = New TextBox() {txtChinese, txtEnglish, txtPhrases, txtExample}

            For i As Integer = 0 To _detailBoxes.Length - 1
                Dim t As Label = _detailTitles(i)
                Dim b As TextBox = _detailBoxes(i)
                If t.Parent IsNot Nothing Then t.Parent.Controls.Remove(t)
                If b.Parent IsNot Nothing Then b.Parent.Controls.Remove(b)
                _pnlDetailScroll.Controls.Add(t)
                _pnlDetailScroll.Controls.Add(b)

                t.AutoSize = True
                t.Dock = DockStyle.None
                t.TextAlign = ContentAlignment.TopLeft
                t.Font = New Font("Microsoft YaHei", 9.5!, FontStyle.Bold)
                t.ForeColor = BrandTeal

                b.Dock = DockStyle.None
                b.ScrollBars = ScrollBars.None      ' 去掉每块自己的滚动条
                b.WordWrap = True
                b.Multiline = True
                b.ReadOnly = True
                b.BorderStyle = BorderStyle.None
                b.BackColor = Color.FromArgb(247, 250, 249)
                b.Font = New Font("Microsoft YaHei", 10.5!)
                b.ForeColor = BrandInk
            Next

            ' 旧的百分比表格已经搬空了，从控件树上摘掉
            If tblDetails IsNot Nothing AndAlso tblDetails.Parent IsNot Nothing Then
                tblDetails.Parent.Controls.Remove(tblDetails)
            End If

            AddHandler pnlQuery.Resize, Sub(s, e) LayoutQueryPage()
            AddHandler _pnlDetailScroll.Resize, Sub(s, e) LayoutDetailBlocks()

            LayoutQueryPage()
        End Sub

        ''' <summary>按窗口可用空间摆放：限宽居中，结果卡吃掉剩余高度。</summary>
        Friend Sub LayoutQueryPage()
            If _pnlQueryInner Is Nothing OrElse _layingOutQuery Then Return
            _layingOutQuery = True
            Try
                Dim w As Integer = pnlQuery.ClientSize.Width
                Dim h As Integer = pnlQuery.ClientSize.Height
                If w < 240 OrElse h < 200 Then Return

                Dim pad As Integer = 28
                Dim cw As Integer = Math.Min(Math.Max(380, w - pad * 2), QueryMaxWidth)
                Dim left As Integer = Math.Max(pad, (w - cw) \ 2)
                _pnlQueryInner.SetBounds(left, 0, cw, h)

                ' 搜索卡
                Dim btnW As Integer = 132
                pnlSearchCard.SetBounds(0, 18, cw, 68)
                txtWord.SetBounds(24, 18, Math.Max(120, cw - 24 - btnW - 44), 30)
                btnQuery.SetBounds(cw - btnW - 22, 12, btnW, 44)
                lblSearchHint.SetBounds(2, 94, Math.Max(200, cw - 4), 20)

                ' 结果卡
                Dim top As Integer = 124
                Dim cardH As Integer = Math.Max(240, h - top - 18)
                pnlResultCard.SetBounds(0, top, cw, cardH)

                lblWordBig.Location = New Point(24, 6)
                btnAddWord.Location = New Point(24, 54)
                If _btnContribute IsNot Nothing Then
                    _btnContribute.Text = "投稿新词"
                    _btnContribute.Size = New Size(104, 32)
                    _btnContribute.Location = New Point(24 + btnAddWord.Width + 10, 54)
                End If
                lblSourceBadge.Location = New Point(Math.Max(24, cw - 22 - lblSourceBadge.Width), 18)

                Dim detailTop As Integer = 98
                Dim detailH As Integer = Math.Max(110, cardH - detailTop - 14)
                _pnlDetailScroll.SetBounds(20, detailTop, cw - 40, detailH)
                pnlCandidates.SetBounds(20, detailTop, cw - 40, detailH)

                LayoutResultHeader()
                LayoutDetailBlocks()
            Finally
                _layingOutQuery = False
            End Try
        End Sub

        ''' <summary>单词、音标、朗读按钮依次紧跟，长单词也不会互相压住。</summary>
        Friend Sub LayoutResultHeader()
            If lblWordBig Is Nothing Then Return
            lblWordBig.Location = New Point(24, 6)
            Dim phX As Integer = lblWordBig.Right + 12
            lblPhonetic.Location = New Point(phX, 24)
            If _btnSpeak IsNot Nothing Then
                Dim sx As Integer = If(lblPhonetic.Text.Length > 0, lblPhonetic.Right + 10, phX)
                _btnSpeak.Size = New Size(60, 28)
                _btnSpeak.Location = New Point(sx, 18)
            End If
        End Sub

        ''' <summary>
        ''' 四个区块按文字实际占用的高度排布；富余高度均摊成段落间距，
        ''' 内容少时留白均匀，内容多时自然出现一条纵向滚动条。
        ''' </summary>
        Friend Sub LayoutDetailBlocks()
            If _pnlDetailScroll Is Nothing OrElse _detailBoxes Is Nothing Then Return

            Dim w As Integer = _pnlDetailScroll.ClientSize.Width
            Dim h As Integer = _pnlDetailScroll.ClientSize.Height
            If w < 160 Then Return

            Dim labelW As Integer = 86
            Dim boxX As Integer = labelW + 16
            Dim boxW As Integer = Math.Max(140, w - boxX - 24)

            Dim heights(_detailBoxes.Length - 1) As Integer
            Dim total As Integer = 0
            For i As Integer = 0 To _detailBoxes.Length - 1
                Dim b As TextBox = _detailBoxes(i)
                Dim content As String = b.Text
                If content.Length = 0 Then content = " "
                Dim sz As Size = TextRenderer.MeasureText(
                    content, b.Font,
                    New Size(Math.Max(80, boxW - 8), 4000),
                    TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl)
                Dim need As Integer = Math.Max(38, sz.Height + 12)
                heights(i) = need
                total += need
            Next

            Dim gap As Integer = 26
            Dim slots As Integer = _detailBoxes.Length + 1
            Dim extra As Integer = h - total - gap * slots
            If extra > 0 Then gap += Math.Min(26, extra \ slots)

            Dim y As Integer = 12
            For i As Integer = 0 To _detailBoxes.Length - 1
                _detailTitles(i).SetBounds(0, y + 1, labelW, 22)
                _detailBoxes(i).SetBounds(boxX, y, boxW, heights(i))
                y += heights(i) + gap
            Next
            _pnlDetailScroll.AutoScrollMinSize = New Size(0, y)
        End Sub

    End Class

End Namespace
