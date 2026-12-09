Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Text
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 站内留言窗体。
    ''' 不依赖 GitHub、不依赖本机邮箱客户端：填完直接通过 TCP 发给服务端，
    ''' 由服务端落到 data\feedback.txt，作者在自己的服务端上就能看到。
    ''' 目的就是让「不会用 GitHub」的用户也能一步把话说到作者手里。
    ''' </summary>
    Public Class frmFeedback
        Inherits Form

        Private ReadOnly _userName As String
        Private ReadOnly _prefillTitle As String
        Private ReadOnly _prefillBody As String
        Private ReadOnly _prefillKind As String

        Private cboKind As ComboBox
        Private txtTitle As TextBox
        Private txtBody As TextBox
        Private txtContact As TextBox
        Private lblStatus As Label
        Private btnSend As Button
        Private _contactHint As TextBoxPlaceholder

        Private Shared ReadOnly Kinds As String() = {
            "词条纠错", "投稿新词", "功能建议", "使用问题", "其他"}

        ''' <summary>
        ''' 构造留言窗体。
        ''' </summary>
        ''' <param name="userName">当前登录用户名，随留言一起发送，方便作者定位账号问题。</param>
        ''' <param name="kind">预选类型，必须是 Kinds 中的一个。</param>
        ''' <param name="prefillTitle">预填标题，例如从查词页带过来的「[词条纠错] apple」。</param>
        Public Sub New(Optional userName As String = "",
                       Optional kind As String = "使用问题",
                       Optional prefillTitle As String = "",
                       Optional prefillBody As String = "")
            _userName = If(userName, "")
            _prefillKind = If(String.IsNullOrWhiteSpace(kind), "使用问题", kind.Trim())
            _prefillTitle = If(prefillTitle, "")
            _prefillBody = If(prefillBody, "")
            BuildUi()
        End Sub

        Private Sub BuildUi()
            Me.Text = "给作者留言"
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.StartPosition = FormStartPosition.CenterParent
            Me.ClientSize = New Size(560, 572)
            Me.BackColor = Color.FromArgb(250, 250, 247)
            Me.Font = New Font("Microsoft YaHei", 9.0!)

            Dim head As New Label()
            head.Text = "给作者留言"
            head.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            head.ForeColor = frmMain.BrandInk
            head.AutoSize = True
            head.Location = New Point(24, 18)
            Me.Controls.Add(head)

            Dim tip As New Label()
            tip.Text = "不用注册 GitHub，也不用打开邮箱。填完点「发送」，留言会存到服务端电脑的 " &
                       "data\feedback.txt 里，作者用作者账号登录后在「关于 → 查看留言」就能读到。"
            tip.Font = New Font("Microsoft YaHei", 9.0!)
            tip.ForeColor = Color.FromArgb(112, 130, 138)
            tip.Location = New Point(24, 52)
            tip.Size = New Size(512, 40)
            Me.Controls.Add(tip)

            AddLabel("留言类型", 24, 98)
            cboKind = New ComboBox()
            cboKind.DropDownStyle = ComboBoxStyle.DropDownList
            cboKind.Font = New Font("Microsoft YaHei", 9.5!)
            cboKind.Location = New Point(24, 118)
            cboKind.Size = New Size(220, 28)
            cboKind.Items.AddRange(Kinds)
            Dim idx As Integer = Array.IndexOf(Kinds, _prefillKind)
            cboKind.SelectedIndex = If(idx >= 0, idx, Kinds.Length - 2)
            Me.Controls.Add(cboKind)

            Dim kindHint As New Label()
            kindHint.Text = "「词条纠错」请写清错在哪、该改成什么"
            kindHint.Font = New Font("Microsoft YaHei", 8.5!)
            kindHint.ForeColor = Color.FromArgb(150, 164, 170)
            kindHint.Location = New Point(256, 124)
            kindHint.Size = New Size(280, 20)
            Me.Controls.Add(kindHint)

            AddLabel("标题", 24, 158)
            txtTitle = New TextBox()
            txtTitle.Font = New Font("Microsoft YaHei", 10.0!)
            txtTitle.Location = New Point(24, 178)
            txtTitle.Size = New Size(512, 30)
            txtTitle.Text = _prefillTitle
            txtTitle.MaxLength = 80
            Me.Controls.Add(txtTitle)

            AddLabel("具体内容", 24, 218)
            txtBody = New TextBox()
            txtBody.Font = New Font("Microsoft YaHei", 10.0!)
            txtBody.Location = New Point(24, 238)
            txtBody.Size = New Size(512, 176)
            txtBody.Multiline = True
            txtBody.ScrollBars = ScrollBars.Vertical
            txtBody.MaxLength = 3000
            txtBody.AcceptsReturn = True
            txtBody.Text = _prefillBody
            Me.Controls.Add(txtBody)

            AddLabel("联系方式（选填，方便作者回复你）", 24, 424)
            txtContact = New TextBox()
            txtContact.Font = New Font("Microsoft YaHei", 10.0!)
            txtContact.Location = New Point(24, 444)
            txtContact.Size = New Size(512, 30)
            txtContact.MaxLength = 60
            Me.Controls.Add(txtContact)
            _contactHint = AddPlaceholder(txtContact, "邮箱 / QQ / 微信，任意一个都行，不填也不影响发送")

            lblStatus = New Label()
            lblStatus.Font = New Font("Microsoft YaHei", 9.0!)
            lblStatus.ForeColor = Color.FromArgb(196, 78, 62)
            lblStatus.Location = New Point(24, 484)
            lblStatus.Size = New Size(512, 22)
            Me.Controls.Add(lblStatus)

            btnSend = New Button()
            btnSend.Text = "发送给作者"
            btnSend.Font = New Font("Microsoft YaHei", 9.5!)
            btnSend.Location = New Point(388, 514)
            btnSend.Size = New Size(148, 38)
            btnSend.FlatStyle = FlatStyle.Flat
            btnSend.FlatAppearance.BorderSize = 0
            btnSend.BackColor = frmMain.BrandTeal
            btnSend.ForeColor = Color.White
            btnSend.Cursor = Cursors.Hand
            btnSend.UseVisualStyleBackColor = False
            btnSend.FlatAppearance.MouseOverBackColor = frmMain.BrandTealDark
            AddHandler btnSend.Click, AddressOf btnSend_Click
            Me.Controls.Add(btnSend)

            Dim btnCancel As New Button()
            btnCancel.Text = "取消"
            btnCancel.Font = New Font("Microsoft YaHei", 9.5!)
            btnCancel.Location = New Point(272, 514)
            btnCancel.Size = New Size(104, 38)
            btnCancel.FlatStyle = FlatStyle.Flat
            btnCancel.FlatAppearance.BorderSize = 1
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(212, 224, 222)
            btnCancel.BackColor = Color.White
            btnCancel.ForeColor = frmMain.BrandInk
            btnCancel.Cursor = Cursors.Hand
            btnCancel.UseVisualStyleBackColor = False
            btnCancel.DialogResult = DialogResult.Cancel
            Me.Controls.Add(btnCancel)

            Me.CancelButton = btnCancel
            Me.AcceptButton = Nothing
        End Sub

        Private Sub AddLabel(text As String, x As Integer, y As Integer)
            Dim l As New Label()
            l.Text = text
            l.Font = New Font("Microsoft YaHei", 9.0!)
            l.ForeColor = Color.FromArgb(72, 92, 100)
            l.AutoSize = True
            l.Location = New Point(x, y)
            Me.Controls.Add(l)
        End Sub

        ''' <summary>给空文本框加一句灰色占位提示，获得焦点或输入后自动消失。</summary>
        Private Function AddPlaceholder(box As TextBox, hint As String) As TextBoxPlaceholder
            Return New TextBoxPlaceholder(box, hint)
        End Function

        Private Sub btnSend_Click(sender As Object, e As EventArgs)
            Dim title As String = txtTitle.Text.Trim()
            Dim body As String = txtBody.Text.Trim()
            Dim contact As String = txtContact.Text.Trim()
            ' 占位提示不算用户填写的内容。
            If _contactHint IsNot Nothing AndAlso _contactHint.Showing Then contact = ""

            If title.Length = 0 Then
                lblStatus.Text = "请先写一个标题，一句话说明问题就行。"
                txtTitle.Focus()
                Return
            End If
            If body.Length = 0 Then
                lblStatus.Text = "请把具体情况写在「内容」里，方便作者判断。"
                txtBody.Focus()
                Return
            End If

            btnSend.Enabled = False
            btnSend.Text = "发送中…"
            lblStatus.ForeColor = Color.FromArgb(112, 130, 138)
            lblStatus.Text = "正在发送…"
            Application.DoEvents()

            ' 正文可能带换行与制表符，base64 编码后再放进协议行，避免破坏分列。
            Dim body64 As String = Convert.ToBase64String(Encoding.UTF8.GetBytes(body))
            Dim req As String = String.Join(ControlChars.Tab.ToString(),
                                            "FEEDBACK", _userName, cboKind.SelectedItem.ToString(),
                                            title, body64, contact)

            Dim lines As List(Of String) = Nothing
            Dim ok As Boolean = False
            Dim message As String = ""
            Try
                lines = TcpHelper.Send(req)
                If lines IsNot Nothing AndAlso lines.Count > 0 Then
                    message = lines(0)
                    ok = message.StartsWith("OK", StringComparison.OrdinalIgnoreCase)
                End If
            Catch ex As Exception
                message = "发送失败：" & ex.Message
            End Try

            btnSend.Enabled = True
            btnSend.Text = "发送给作者"

            If ok Then
                lblStatus.ForeColor = Color.FromArgb(30, 140, 110)
                lblStatus.Text = "已送达，感谢你的留言。"
                MessageBox.Show("留言已送达服务端，保存在服务端电脑的 data\feedback.txt 里。" &
                                Environment.NewLine &
                                "作者用作者账号登录客户端，在「关于 → 查看留言」就能看到；" &
                                "也会在服务端控制台看到一行提示。" & Environment.NewLine &
                                "留言不会出现在 GitHub 仓库里（那里只放代码）。" &
                                If(contact.Length > 0, Environment.NewLine &
                                "如果留了联系方式，作者会直接联系你。", ""),
                                "发送成功", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Me.DialogResult = DialogResult.OK
                Me.Close()
            Else
                lblStatus.ForeColor = Color.FromArgb(196, 78, 62)
                lblStatus.Text = "没发出去：" & If(message.Length > 0, message, "服务端无响应")
            End If
        End Sub

        ''' <summary>
        ''' 极简占位提示：只处理获得焦点/失焦与首次输入，不引入额外依赖。
        ''' </summary>
        Private Class TextBoxPlaceholder

            Private ReadOnly _box As TextBox
            Private ReadOnly _hint As String
            Private _showing As Boolean

            Public Sub New(box As TextBox, hint As String)
                _box = box
                _hint = hint
                ShowHint()
                AddHandler _box.GotFocus, AddressOf OnFocus
                AddHandler _box.LostFocus, AddressOf OnBlur
                AddHandler _box.TextChanged, AddressOf OnText
            End Sub

            ''' <summary>当前文本框里显示的是否是占位提示而非真实内容。</summary>
            Public ReadOnly Property Showing As Boolean
                Get
                    Return _showing
                End Get
            End Property

            Private Sub ShowHint()
                If _box.Text.Length = 0 Then
                    _showing = True
                    _box.ForeColor = Color.FromArgb(160, 172, 178)
                    _box.Text = _hint
                End If
            End Sub

            Private Sub OnFocus(sender As Object, e As EventArgs)
                If _showing Then
                    _showing = False
                    _box.Text = ""
                    _box.ForeColor = Color.FromArgb(38, 52, 60)
                End If
            End Sub

            Private Sub OnBlur(sender As Object, e As EventArgs)
                _box.ForeColor = Color.FromArgb(38, 52, 60)
            End Sub

            Private Sub OnText(sender As Object, e As EventArgs)
                If Not _showing Then _box.ForeColor = Color.FromArgb(38, 52, 60)
            End Sub

        End Class

    End Class

End Namespace
