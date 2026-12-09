Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 备考词单页：按四六级 / 考研 / 真题 / 核心 / 高频分类浏览专属词库。
    ''' 表格铺满可用宽度，每行直接给出中文释义与真题例句，可一键加入生词本。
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

        ' 浏览位置记忆：双击查完词回到词单时，仍停在原来那一段。
        Private _examTopRow As Integer = 0
        Private _examSelWord As String = ""
        Private _restoreExamPos As Boolean = False

        Private ReadOnly ExamCategories As String() =
            {"all", "四级", "六级", "考研", "真题", "核心", "高频"}

        Friend Sub InitExamPage()
            CreateExamNav()
            CreateExamPage()
        End Sub

        Private Sub CreateExamNav()
            navExam = MakeNavButton("备考词单", 250)
            AddHandler navExam.Click, AddressOf navExam_Click
        End Sub

        Private Sub CreateExamPage()
            pnlExam = MakePagePanel()
            pnlExam.Name = "pnlExam"

            ' 分类筛选：胶囊按钮一行排开
            Dim x As Integer = 26
            For Each cat As String In ExamCategories
                Dim label As String = If(cat = "all", "全部", cat)
                Dim b As Button = MakeFlatButton(label, x, 22, 72, 32, cat = _examCategory)
                b.Tag = cat
                b.Font = New Font("Microsoft YaHei", 9.0!)
                AddHandler b.Click, AddressOf ExamCat_Click
                pnlExam.Controls.Add(b)
                _btnExamCats.Add(b)
                x += 80
            Next

            lblExamSummary = New Label()
            lblExamSummary.Text = "正在筛选高频实词…"
            lblExamSummary.Font = New Font("Microsoft YaHei", 9.5!)
            lblExamSummary.ForeColor = Color.FromArgb(118, 135, 143)
            lblExamSummary.Location = New Point(26, 66)
            lblExamSummary.AutoSize = True
            pnlExam.Controls.Add(lblExamSummary)

            dgvExam = New DataGridView()
            dgvExam.Location = New Point(26, 96)
            dgvExam.Size = New Size(668, 372)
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
            dgvExam.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            dgvExam.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing

            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "单词", .Name = "colWord", .FillWeight = 11, .MinimumWidth = 90})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "中文释义", .Name = "colChinese", .FillWeight = 32, .MinimumWidth = 160})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "标签", .Name = "colTags", .FillWeight = 14, .MinimumWidth = 90})
            dgvExam.Columns.Add(New DataGridViewTextBoxColumn() With {
                .HeaderText = "真题例句", .Name = "colExample", .FillWeight = 43, .MinimumWidth = 180})

            AddHandler dgvExam.CellValueNeeded, AddressOf dgvExam_CellValueNeeded
            AddHandler dgvExam.CellDoubleClick, AddressOf dgvExam_CellDoubleClick
            AddHandler dgvExam.CellFormatting, AddressOf dgvExam_CellFormatting
            pnlExam.Controls.Add(dgvExam)

            Dim btnAddSelected As Button = MakeFlatButton("加入生词本", 26, 480, 112, 32, True)
            btnAddSelected.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            AddHandler btnAddSelected.Click, AddressOf btnAddExamWord_Click
            pnlExam.Controls.Add(btnAddSelected)

            Dim hint As New Label()
            hint.Text = "已过滤 the / a 等虚词 · 双击查看完整释义 · 选中后加入生词本复习"
            hint.Font = New Font("Microsoft YaHei", 8.5!)
            hint.ForeColor = Color.FromArgb(140, 154, 160)
            hint.Location = New Point(150, 488)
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
            ' 换了分类，之前的滚动位置就没有意义了。
            _restoreExamPos = False
            _examTopRow = 0
            _examSelWord = ""
            For Each btn As Button In _btnExamCats
                Dim active As Boolean = (btn Is b)
                btn.BackColor = If(active, BrandTeal, Color.White)
                btn.ForeColor = If(active, Color.White, BrandInk)
                btn.FlatAppearance.BorderSize = If(active, 0, 1)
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
                            Dim cn As String = If(p.Length > 4, p(4), "")
                            If cn.Length = 0 OrElse cn = "-" Then cn = "—"
                            Dim ex As String = If(p.Length > 5, p(5), "")
                            If ex.Length = 0 OrElse ex = "-" Then ex = "—"
                            _examRows.Add(New String() {p(1), cn, ShortTags(p(2)), ex})
                        End If
                    End If
                Next

                dgvExam.RowCount = _examRows.Count
                dgvExam.Invalidate()
                Dim catName As String = If(_examCategory = "all", "全部", _examCategory)
                lblExamSummary.Text = catName & "高频实词：" & _examRows.Count &
                                      " 词 · 已剔除虚词，中文释义与真题例句直接显示在列表里"

                If _restoreExamPos Then
                    _restoreExamPos = False
                    RestoreExamPosition()
                End If
            Catch ex As Exception
                lblExamSummary.Text = "备考索引载入失败：" & ex.Message
            End Try
        End Sub

        Private Function SelectedWordOfExam() As String
            Try
                Dim row As DataGridViewRow = dgvExam.CurrentRow
                If row IsNot Nothing AndAlso row.Index >= 0 AndAlso row.Index < _examRows.Count Then
                    Return _examRows(row.Index)(0)
                End If
            Catch ex As Exception
            End Try
            Return ""
        End Function

        ''' <summary>把备考词单滚回离开时那一行，并重新选中当时的词。</summary>
        Private Sub RestoreExamPosition()
            Try
                If _examRows.Count = 0 Then Return
                Dim top As Integer = Math.Min(Math.Max(0, _examTopRow), _examRows.Count - 1)
                If _examSelWord.Length > 0 Then
                    For i As Integer = 0 To _examRows.Count - 1
                        If String.Equals(_examRows(i)(0), _examSelWord, StringComparison.OrdinalIgnoreCase) Then
                            dgvExam.CurrentCell = dgvExam.Rows(i).Cells(0)
                            Exit For
                        End If
                    Next
                End If
                dgvExam.FirstDisplayedScrollingRowIndex = top
            Catch ex As Exception
            End Try
        End Sub

        ''' <summary>标签只保留两个：真题优先，其次第一个考试类别，避免每行重复一长串。</summary>
        Private Shared Function ShortTags(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return "—"
            Dim parts As String() = raw.Split(","c)
            Dim keep As New List(Of String)()
            For Each t As String In parts
                If t.Trim() = "真题" AndAlso Not keep.Contains("真题") Then keep.Add("真题")
            Next
            For Each t As String In parts
                Dim s As String = t.Trim()
                If s.Length = 0 OrElse keep.Contains(s) Then Continue For
                keep.Add(s)
                If keep.Count >= 2 Then Exit For
            Next
            If keep.Count = 0 Then Return "—"
            Return String.Join(" · ", keep)
        End Function

        Private Sub dgvExam_CellValueNeeded(sender As Object, e As DataGridViewCellValueEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _examRows.Count Then Return
            If e.ColumnIndex >= 0 AndAlso e.ColumnIndex < _examRows(e.RowIndex).Length Then
                e.Value = _examRows(e.RowIndex)(e.ColumnIndex)
            End If
        End Sub

        ''' <summary>标签列用青绿、例句列用浅灰，弱化重复信息，突出单词与释义。</summary>
        Private Sub dgvExam_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
            If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
            Select Case e.ColumnIndex
                Case 0
                    e.CellStyle.Font = New Font("Microsoft YaHei", 10.0!, FontStyle.Bold)
                    e.CellStyle.ForeColor = BrandInk
                Case 2
                    e.CellStyle.ForeColor = BrandTealDark
                Case 3
                    e.CellStyle.ForeColor = Color.FromArgb(126, 140, 148)
            End Select
        End Sub

        Private Sub dgvExam_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 OrElse e.RowIndex >= _examRows.Count Then Return
            ShowPage("query")
            DoQueryInternal(_examRows(e.RowIndex)(0))
        End Sub

        Private Sub btnAddExamWord_Click(sender As Object, e As EventArgs)
            If dgvExam.CurrentRow Is Nothing Then
                MessageBox.Show("请先在列表中选中一个单词。", "加入生词本",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim rowIdx As Integer = dgvExam.CurrentRow.Index
            If rowIdx < 0 OrElse rowIdx >= _examRows.Count Then Return
            Dim word As String = _examRows(rowIdx)(0)
            Dim cn As String = _examRows(rowIdx)(1)
            If cn = "—" Then cn = word

            Try
                Dim r As List(Of String) = TcpHelper.Send(String.Join(ControlChars.Tab.ToString(),
                    "ADD", _username, word, cn, "", "", "", ""))
                If r.Count > 0 AndAlso r(0).StartsWith("OK", StringComparison.OrdinalIgnoreCase) Then
                    MessageBox.Show("已把「" & word & "」加入你的个人词库，可在生词本安排复习。",
                                    "加入生词本", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    MessageBox.Show(If(r.Count > 0, r(0), "服务无响应"), "加入生词本",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                MessageBox.Show("加入失败：" & ex.Message, "加入生词本",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            End Try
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
            _examBadge.ForeColor = BrandTealDark
            _examBadge.BackColor = BrandTealSoft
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
