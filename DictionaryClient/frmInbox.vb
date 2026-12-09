Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Text
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 留言收件箱：作者在自己电脑上就能看到用户发来的留言，
    ''' 不用去服务端目录里翻 data\feedback.txt。
    ''' 数据来自 TCP 的 FEEDBACKLIST，落盘文件仍然是唯一真相来源。
    ''' </summary>
    Public Class frmInbox
        Inherits Form

        Private ReadOnly _items As New List(Of String())()
        Private ReadOnly _userName As String
        Private _dgv As DataGridView = Nothing
        Private _txtBody As TextBox = Nothing
        Private _lblHint As Label = Nothing

        Public Sub New(userName As String)
            _userName = If(userName, "").Trim()
            BuildUi()
        End Sub

        Private Sub BuildUi()
            Me.Text = "留言收件箱"
            Me.ClientSize = New Size(680, 540)
            Me.MinimumSize = New Size(560, 440)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.BackColor = Color.FromArgb(250, 250, 247)
            Me.Font = New Font("Microsoft YaHei", 9.0!)

            Dim head As New Label()
            head.Text = "用户发来的留言"
            head.Font = New Font("Microsoft YaHei", 14.0!, FontStyle.Bold)
            head.ForeColor = frmMain.BrandInk
            head.AutoSize = True
            head.Location = New Point(20, 16)
            Me.Controls.Add(head)

            _lblHint = New Label()
            _lblHint.AutoSize = True
            _lblHint.ForeColor = Color.FromArgb(118, 135, 143)
            _lblHint.Location = New Point(22, 48)
            _lblHint.Text = "正在读取…"
            Me.Controls.Add(_lblHint)

            _dgv = New DataGridView()
            _dgv.AllowUserToAddRows = False
            _dgv.AllowUserToDeleteRows = False
            _dgv.AllowUserToResizeRows = False
            _dgv.ReadOnly = True
            _dgv.RowHeadersVisible = False
            _dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            _dgv.MultiSelect = False
            _dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            _dgv.BackgroundColor = Color.White
            _dgv.BorderStyle = BorderStyle.None
            _dgv.Location = New Point(20, 74)
            _dgv.Size = New Size(640, 196)
            _dgv.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            _dgv.Columns.Add("cTime", "时间")
            _dgv.Columns.Add("cUser", "用户")
            _dgv.Columns.Add("cKind", "类型")
            _dgv.Columns.Add("cTitle", "标题")
            _dgv.Columns(0).FillWeight = 26
            _dgv.Columns(1).FillWeight = 18
            _dgv.Columns(2).FillWeight = 18
            _dgv.Columns(3).FillWeight = 46
            AddHandler _dgv.SelectionChanged, Sub(s, e) ShowBody()
            Me.Controls.Add(_dgv)

            Dim bodyHead As New Label()
            bodyHead.Text = "留言正文"
            bodyHead.Font = New Font("Microsoft YaHei", 9.5!, FontStyle.Bold)
            bodyHead.ForeColor = frmMain.BrandTealDark
            bodyHead.AutoSize = True
            bodyHead.Location = New Point(22, 280)
            Me.Controls.Add(bodyHead)

            _txtBody = New TextBox()
            _txtBody.Multiline = True
            _txtBody.ReadOnly = True
            _txtBody.ScrollBars = ScrollBars.Vertical
            _txtBody.BorderStyle = BorderStyle.FixedSingle
            _txtBody.BackColor = Color.White
            _txtBody.ForeColor = frmMain.BrandInk
            _txtBody.Font = New Font("Microsoft YaHei", 10.0!)
            _txtBody.Location = New Point(20, 302)
            _txtBody.Size = New Size(640, 160)
            _txtBody.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                             AnchorStyles.Left Or AnchorStyles.Right
            Me.Controls.Add(_txtBody)

            Dim btnRefresh As Button = MakeDialogButton("刷新", 492, 482, 84, 32, False)
            btnRefresh.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            AddHandler btnRefresh.Click, Sub(s, e) LoadItems()
            Me.Controls.Add(btnRefresh)

            Dim btnClose As Button = MakeDialogButton("关闭", 584, 482, 84, 32, True)
            btnClose.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            AddHandler btnClose.Click, Sub(s, e) Me.Close()
            Me.Controls.Add(btnClose)
        End Sub


        Private Shared Function MakeDialogButton(text As String, x As Integer, y As Integer,
                                                 w As Integer, h As Integer, primary As Boolean) As Button
            Dim b As New Button()
            b.Text = text
            b.Location = New Point(x, y)
            b.Size = New Size(w, h)
            b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = If(primary, 0, 1)
            b.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 231)
            b.BackColor = If(primary, frmMain.BrandTeal, Color.White)
            b.ForeColor = If(primary, Color.White, frmMain.BrandTealDark)
            b.Font = New Font("Microsoft YaHei", 9.0!)
            b.Cursor = Cursors.Hand
            Return b
        End Function

        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            LoadItems()
        End Sub

        Private Shared Function FromB64(s As String) As String
            If String.IsNullOrEmpty(s) Then Return ""
            Try
                Return Encoding.UTF8.GetString(Convert.FromBase64String(s))
            Catch ex As Exception
                Return s
            End Try
        End Function

        Private Sub LoadItems()
            _lblHint.Text = "正在读取…"
            _dgv.Rows.Clear()
            _items.Clear()
            _txtBody.Text = ""

            Dim lines As List(Of String) = TcpHelper.Send("FEEDBACKLIST" & ControlChars.Tab &
                                                          _userName & ControlChars.Tab & "50")
            Dim failed As String = ""
            For Each ln As String In lines
                If ln.StartsWith("MSG" & ControlChars.Tab, StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = ln.Split(ControlChars.Tab)
                    If p.Length >= 7 Then
                        _items.Add(New String() {
                            FromB64(p(1)), FromB64(p(2)), FromB64(p(3)),
                            FromB64(p(4)), FromB64(p(5)), FromB64(p(6))})
                    End If
                ElseIf ln.StartsWith("ERR", StringComparison.OrdinalIgnoreCase) Then
                    failed = ln
                End If
            Next

            If failed.Length > 0 Then
                _lblHint.Text = "读取失败：" & failed
                Return
            End If

            For Each it As String() In _items
                _dgv.Rows.Add(it(0), it(1), it(2), it(3))
            Next

            _lblHint.Text = If(_items.Count = 0,
                "还没有收到留言。用户在「给作者留言」里发送后，这里就会出现。",
                "共 " & _items.Count.ToString() & " 条 · 最新的在最上面 · 选中一条查看正文")
            If _dgv.Rows.Count > 0 Then
                _dgv.Rows(0).Selected = True
                _dgv.CurrentCell = _dgv.Rows(0).Cells(0)
            End If
            ShowBody()
        End Sub

        Private Sub ShowBody()
            If _dgv Is Nothing OrElse _txtBody Is Nothing Then Return
            Dim i As Integer = If(_dgv.CurrentRow Is Nothing, -1, _dgv.CurrentRow.Index)
            If i < 0 OrElse i >= _items.Count Then
                _txtBody.Text = ""
                Return
            End If
            Dim it As String() = _items(i)
            Dim sb As New StringBuilder()
            sb.AppendLine("标题：" & it(3))
            sb.AppendLine("类型：" & it(2) & "　用户：" & it(1) &
                          "　联系：" & If(it(5).Length > 0, it(5), "（未留联系方式）"))
            sb.AppendLine("时间：" & it(0))
            sb.AppendLine(New String("-"c, 60))
            sb.Append(it(4))
            _txtBody.Text = sb.ToString()
            _txtBody.SelectionStart = 0
            _txtBody.ScrollToCaret()
        End Sub

    End Class

End Namespace
