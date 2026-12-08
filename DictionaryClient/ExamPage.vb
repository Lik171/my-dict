Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 备考词单页：按四六级 / 考研 / 真题 / 核心 / 高频分类浏览专属词库，
    ''' 并在查词结果上展示备考标签与真题例句来源。
    ''' </summary>
    Partial Public Class frmMain

        Private navExam As Button = Nothing
        Private pnlExam As Panel = Nothing
        Private dgvExam As DataGridView = Nothing
        Private lblExamSummary As Label = Nothing
        Private _btnExamCats As New List(Of Button)()
        Private _examRows As New List(Of String())()
        Private _examCategory As String = "all"
        Private _examBadge As Label = Nothing

        Private ReadOnly ExamCategories As String() =
            {"all", "四级", "六级", "考研", "真题", "核心", "高频"}

        Friend Sub InitExamPage()
            CreateExamNav()
            CreateExamPage()
        End Sub

        Private Sub CreateExamNav()
            navExam = MakeNavButton("▤    备考词单", 248)
            AddHandler navExam.Click, AddressOf navExam_Click
        End Sub

        Private Sub CreateExamPage()
            pnlExam = MakePagePanel()
            pnlExam.Name = "pnlExam"

            Dim title As New Label()
            title.Text = "专属备考词单"
            title.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            title.ForeColor = BrandInk
            title.Location = New Point(24, 18)
            title.AutoSize = True
            pnlExam.Controls.Add(title)

            lblExamSummary = New Label()
            lblExamSummary.Text = "词库索引载入中…"
            lblExamSummary.Font = New Font("Microsoft YaHei", 9.0!)
            lblExamSummary.ForeColor = Muted
            lblExamSummary.Location = New Point(24, 50)
            lblExamSummary.AutoSize = True
            pnlExam.Controls.Add(lblExamSummary)

            Dim x As Integer = 24
            For Each cat As String In ExamCategories
                Dim label As String = If(cat = "all", "全部", cat)
                Dim b As New Button()
                b.Text = label
                b.Tag = cat
                b.Size = New Size(66, 30)
                b.Location = New Point(x, 78)
                b.Font = New Font("Microsoft YaHei", 9.0!)
                b.FlatStyle = FlatStyle.Flat
                b.FlatAppearance.BorderSize = 1
                b.FlatAppearance.BorderColor = Color.FromArgb(210, 220, 230)
                b.BackColor = If(cat = _examCategory, BrandInk, Color.White)
                b.ForeColor = If(cat = _examCategory, Color.White, BrandInk)
                b.Cursor = Cursors.Hand
                pnlExam.Controls.Add(b)
                _btnExamCats.Add(b)
                AddHandler b.Click, AddressOf ExamCat_Click
                x += 72
            Next

            dgvExam = New DataGridView()
            dgvExam.Location = New Point(24, 120)
            dgvExam.Size = New Size(672, 380)
            dgvExam.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                             AnchorStyles.Left Or AnchorStyles.Right
            dgvExam.BackgroundColor = Color.White
            dgvExam.BorderStyle = BorderStyle.None
            dgvExam.AllowUserToAddRows = False
            dgvExam.AllowUserToDeleteRows = False
            dgvExam.AllowUserToResizeRows = False
            dgvExam.ReadOnly = True
            dgvExam.RowHeadersVisible = False
            dgvExam.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            dgvExam.MultiSelect = False
            dgvExam.VirtualMode = True
            dgvExam.RowCount = 0
            dgvExam.Font = New Font("Microsoft YaHei", 9.0!)
            dgvExam.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing

            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "单词", .Width = 160, .Name = "colWord"})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "备考标签", .Width = 240, .Name = "colTags"})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "CEFR", .Width = 90, .Name = "colCefr"})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "提示", .Width = 180, .Name = "colHint"})

            AddHandler dgvExam.CellValueNeeded, AddressOf dgvExam_CellValueNeeded
            AddHandler dgvExam.CellDoubleClick, AddressOf dgvExam_CellDoubleClick
            pnlExam.Controls.Add(dgvExam)

            Dim hint As New Label()
            hint.Text = "双击任意单词可直接查词 · 数据来自你的四六级真题词表"
            hint.Font = New Font("Microsoft YaHei", 8.5!)
            hint.ForeColor = Muted
            hint.Location = New Point(24, 506)
            hint.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            hint.AutoSize = True
            pnlExam.Controls.Add(hint)

            pnlExam.Visible = False
        End Sub

        Private Sub navExam_Click(sender As Object, e As EventArgs)
            ShowPage("exam")
        End Sub

        Private Sub ExamCat_Click(sender As Object, e As EventArgs)
            Dim b As Button = TryCast(sender, Button)
            If b Is Nothing Then Return
            _examCategory = CStr(b.Tag)
            For Each btn As Button In _btnExamCats
                Dim active As Boolean = (btn Is b)
                btn.BackColor = If(active, BrandInk, Color.White)
                btn.ForeColor = If(active, Color.White, BrandInk)
            Next
            LoadExamList()
        End Sub

        Friend Sub LoadExamList()
            Try
                Dim lines As List(Of String) = TcpHelper.Send(
                    String.Join(ControlChars.Tab.ToString(), "EXAMLIST", _examCategory))
                _examRows.Clear()

                For Each line As String In lines
                    If line.StartsWith("EXAMWORD", StringComparison.OrdinalIgnoreCase) Then
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If p.Length >= 3 Then
                            _examRows.Add(New String() {
                                p(1), p(2), If(p.Length > 3, p(3), "-"),
                                If(p(2).Contains("真题"), "含真题例句", "核心词汇")})
                        End If
                    End If
                Next

                dgvExam.RowCount = _examRows.Count
                dgvExam.Invalidate()
                Dim catName As String = If(_examCategory = "all", "全部", _examCategory)
                lblExamSummary.Text = catName & "词单：" & _examRows.Count &
                                      " 词（按真题词频排序）"
            Catch ex As Exception
                lblExamSummary.Text = "备考索引载入失败：" & ex.Message
            End Try
        End Sub

        Private Sub dgvExam_CellValueNeeded(sender As Object, e As DataGridViewCellValueEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _examRows.Count Then Return
            If e.ColumnIndex >= 0 AndAlso e.ColumnIndex < _examRows(e.RowIndex).Length Then
                e.Value = _examRows(e.RowIndex)(e.ColumnIndex)
            End If
        End Sub

        Private Sub dgvExam_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _examRows.Count Then Return
            ShowPage("query")
            DoQueryInternal(_examRows(e.RowIndex)(0))
        End Sub

        ''' <summary>查词成功后在结果卡片右上角显示备考标签与真题来源。</summary>
        Friend Sub ShowExamBadge(word As String)
            Try
                EnsureExamBadge()
                If String.IsNullOrWhiteSpace(word) Then
                    _examBadge.Visible = False
                    Return
                End If

                Dim lines As List(Of String) = TcpHelper.Send(
                    String.Join(ControlChars.Tab.ToString(), "EXAMINFO", word))
                If lines.Count = 0 OrElse
                   Not lines(0).StartsWith("EXAM", StringComparison.OrdinalIgnoreCase) Then
                    _examBadge.Visible = False
                    Return
                End If

                Dim p As String() = lines(0).Split(ControlChars.Tab)
                If p.Length < 6 Then
                    _examBadge.Visible = False
                    Return
                End If

                Dim tags As String = p(2).Replace(",", " / ")
                Dim cefr As String = If(p(3).Length > 0, "  ·  CEFR " & p(3), "")
                Dim src As String = If(p(4).Length > 0 AndAlso p(4) <> "-",
                                      vbCrLf & "来源：" & Truncate(p(4), 34), "")
                _examBadge.Text = "【" & tags & "】" & cefr & src
                _examBadge.Visible = True
            Catch ex As Exception
                If _examBadge IsNot Nothing Then _examBadge.Visible = False
            End Try
        End Sub

        Private Sub EnsureExamBadge()
            If _examBadge IsNot Nothing Then Return
            _examBadge = New Label()
            _examBadge.Font = New Font("Microsoft YaHei", 8.5!)
            _examBadge.ForeColor = BrandTeal
            _examBadge.BackColor = Color.FromArgb(238, 248, 246)
            _examBadge.AutoSize = False
            _examBadge.Size = New Size(260, 44)
            _examBadge.Location = New Point(440, 12)
            _examBadge.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            _examBadge.TextAlign = ContentAlignment.TopRight
            _examBadge.Visible = False
            pnlResultCard.Controls.Add(_examBadge)
            _examBadge.BringToFront()
        End Sub

    End Class

End Namespace
