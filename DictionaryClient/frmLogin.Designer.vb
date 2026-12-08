Imports System.Windows.Forms

Namespace DictionaryClient

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class frmLogin
        Inherits Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer = Nothing

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Dim navy As System.Drawing.Color = System.Drawing.Color.FromArgb(117, 134, 143)
            Dim ink As System.Drawing.Color = System.Drawing.Color.FromArgb(74, 79, 82)
            Dim gold As System.Drawing.Color = System.Drawing.Color.FromArgb(185, 159, 151)
            Dim muted As System.Drawing.Color = System.Drawing.Color.FromArgb(138, 143, 140)

            Me.pnlLeft = New Panel()
            Me.lblBig = New Label()
            Me.lblBigSub = New Label()
            Me.lblQuote = New Label()
            Me.pnlRight = New Panel()
            Me.lblTitle = New Label()
            Me.lblTip = New Label()
            Me.lblUser = New Label()
            Me.txtUsername = New TextBox()
            Me.lblPass = New Label()
            Me.txtPassword = New TextBox()
            Me.lblHost = New Label()
            Me.txtHost = New TextBox()
            Me.txtPort = New TextBox()
            Me.btnLogin = New Button()
            Me.btnRegister = New Button()
            Me.lblStatus = New Label()
            Me.chkRemember = New CheckBox()
            Me.pnlLeft.SuspendLayout()
            Me.pnlRight.SuspendLayout()
            Me.SuspendLayout()
            '
            ' pnlLeft
            '
            Me.pnlLeft.BackColor = navy
            Me.pnlLeft.Controls.Add(Me.lblQuote)
            Me.pnlLeft.Controls.Add(Me.lblBigSub)
            Me.pnlLeft.Controls.Add(Me.lblBig)
            Me.pnlLeft.Dock = DockStyle.Left
            Me.pnlLeft.Location = New System.Drawing.Point(0, 0)
            Me.pnlLeft.Name = "pnlLeft"
            Me.pnlLeft.Size = New System.Drawing.Size(280, 440)
            '
            ' lblBig
            '
            Me.lblBig.AutoSize = True
            Me.lblBig.Font = New System.Drawing.Font("Microsoft YaHei", 28.0!, System.Drawing.FontStyle.Bold)
            Me.lblBig.ForeColor = System.Drawing.Color.FromArgb(244, 241, 235)
            Me.lblBig.Location = New System.Drawing.Point(38, 70)
            Me.lblBig.Name = "lblBig"
            Me.lblBig.Size = New System.Drawing.Size(210, 56)
            Me.lblBig.Text = "个人词典"
            '
            ' lblBigSub
            '
            Me.lblBigSub.AutoSize = True
            Me.lblBigSub.Font = New System.Drawing.Font("Segoe UI", 10.0!)
            Me.lblBigSub.ForeColor = System.Drawing.Color.FromArgb(206, 199, 186)
            Me.lblBigSub.Location = New System.Drawing.Point(40, 140)
            Me.lblBigSub.Name = "lblBigSub"
            Me.lblBigSub.Size = New System.Drawing.Size(200, 20)
            Me.lblBigSub.Text = "ENGLISH · CHINESE"
            '
            ' lblQuote
            '
            Me.lblQuote.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.lblQuote.ForeColor = System.Drawing.Color.FromArgb(196, 202, 198)
            Me.lblQuote.Location = New System.Drawing.Point(38, 300)
            Me.lblQuote.Name = "lblQuote"
            Me.lblQuote.Size = New System.Drawing.Size(210, 100)
            Me.lblQuote.Text = "查词 · 积累 · 记忆" & Environment.NewLine & "把每一个生词" & Environment.NewLine & "变成你的长期记忆"
            '
            ' pnlRight
            '
            Me.pnlRight.BackColor = System.Drawing.Color.FromArgb(250, 249, 246)
            Me.pnlRight.Controls.Add(Me.lblStatus)
            Me.pnlRight.Controls.Add(Me.chkRemember)
            Me.pnlRight.Controls.Add(Me.btnRegister)
            Me.pnlRight.Controls.Add(Me.btnLogin)
            Me.pnlRight.Controls.Add(Me.txtPort)
            Me.pnlRight.Controls.Add(Me.txtHost)
            Me.pnlRight.Controls.Add(Me.lblHost)
            Me.pnlRight.Controls.Add(Me.txtPassword)
            Me.pnlRight.Controls.Add(Me.lblPass)
            Me.pnlRight.Controls.Add(Me.txtUsername)
            Me.pnlRight.Controls.Add(Me.lblUser)
            Me.pnlRight.Controls.Add(Me.lblTip)
            Me.pnlRight.Controls.Add(Me.lblTitle)
            Me.pnlRight.Dock = DockStyle.Fill
            Me.pnlRight.Location = New System.Drawing.Point(280, 0)
            Me.pnlRight.Name = "pnlRight"
            Me.pnlRight.Size = New System.Drawing.Size(460, 440)
            '
            ' lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Microsoft YaHei", 18.0!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = ink
            Me.lblTitle.Location = New System.Drawing.Point(36, 40)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(200, 34)
            Me.lblTitle.Text = "欢迎回来"
            '
            ' lblTip
            '
            Me.lblTip.AutoSize = True
            Me.lblTip.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblTip.ForeColor = muted
            Me.lblTip.Location = New System.Drawing.Point(38, 78)
            Me.lblTip.Name = "lblTip"
            Me.lblTip.Size = New System.Drawing.Size(300, 17)
            Me.lblTip.Text = "登录以继续，或创建一个新账号"
            '
            ' lblUser
            '
            Me.lblUser.AutoSize = True
            Me.lblUser.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.lblUser.ForeColor = ink
            Me.lblUser.Location = New System.Drawing.Point(38, 126)
            Me.lblUser.Name = "lblUser"
            Me.lblUser.Size = New System.Drawing.Size(65, 19)
            Me.lblUser.TabIndex = 0
            Me.lblUser.Text = "用户名"
            '
            ' txtUsername
            '
            Me.txtUsername.BorderStyle = BorderStyle.FixedSingle
            Me.txtUsername.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.txtUsername.Location = New System.Drawing.Point(38, 150)
            Me.txtUsername.Name = "txtUsername"
            Me.txtUsername.Size = New System.Drawing.Size(384, 28)
            Me.txtUsername.TabIndex = 1
            '
            ' lblPass
            '
            Me.lblPass.AutoSize = True
            Me.lblPass.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.lblPass.ForeColor = ink
            Me.lblPass.Location = New System.Drawing.Point(38, 194)
            Me.lblPass.Name = "lblPass"
            Me.lblPass.Size = New System.Drawing.Size(49, 19)
            Me.lblPass.TabIndex = 2
            Me.lblPass.Text = "密码"
            '
            ' txtPassword
            '
            Me.txtPassword.BorderStyle = BorderStyle.FixedSingle
            Me.txtPassword.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.txtPassword.Location = New System.Drawing.Point(38, 218)
            Me.txtPassword.Name = "txtPassword"
            Me.txtPassword.PasswordChar = "*"c
            Me.txtPassword.Size = New System.Drawing.Size(384, 28)
            Me.txtPassword.TabIndex = 3
            '
            ' lblHost
            '
            Me.lblHost.AutoSize = True
            Me.lblHost.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblHost.ForeColor = muted
            Me.lblHost.Location = New System.Drawing.Point(38, 264)
            Me.lblHost.Name = "lblHost"
            Me.lblHost.Size = New System.Drawing.Size(60, 17)
            Me.lblHost.TabIndex = 4
            Me.lblHost.Text = "服务端"
            '
            ' txtHost
            '
            Me.txtHost.BorderStyle = BorderStyle.FixedSingle
            Me.txtHost.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.txtHost.Location = New System.Drawing.Point(100, 260)
            Me.txtHost.Name = "txtHost"
            Me.txtHost.Size = New System.Drawing.Size(214, 27)
            Me.txtHost.TabIndex = 5
            Me.txtHost.Text = "127.0.0.1"
            '
            ' txtPort
            '
            Me.txtPort.BorderStyle = BorderStyle.FixedSingle
            Me.txtPort.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.txtPort.Location = New System.Drawing.Point(322, 260)
            Me.txtPort.Name = "txtPort"
            Me.txtPort.Size = New System.Drawing.Size(100, 27)
            Me.txtPort.TabIndex = 6
            Me.txtPort.Text = "8888"
            '
            ' btnLogin
            '
            Me.btnLogin.BackColor = ink
            Me.btnLogin.FlatAppearance.BorderSize = 0
            Me.btnLogin.FlatStyle = FlatStyle.Flat
            Me.btnLogin.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!, System.Drawing.FontStyle.Bold)
            Me.btnLogin.ForeColor = System.Drawing.Color.White
            Me.btnLogin.Location = New System.Drawing.Point(38, 312)
            Me.btnLogin.Name = "btnLogin"
            Me.btnLogin.Size = New System.Drawing.Size(186, 42)
            Me.btnLogin.TabIndex = 7
            Me.btnLogin.Text = "登  录"
            Me.btnLogin.UseVisualStyleBackColor = False
            '
            ' btnRegister
            '
            Me.btnRegister.BackColor = System.Drawing.Color.White
            Me.btnRegister.FlatAppearance.BorderColor = gold
            Me.btnRegister.FlatAppearance.BorderSize = 1
            Me.btnRegister.FlatStyle = FlatStyle.Flat
            Me.btnRegister.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.btnRegister.ForeColor = ink
            Me.btnRegister.Location = New System.Drawing.Point(236, 312)
            Me.btnRegister.Name = "btnRegister"
            Me.btnRegister.Size = New System.Drawing.Size(186, 42)
            Me.btnRegister.TabIndex = 8
            Me.btnRegister.Text = "注  册"
            Me.btnRegister.UseVisualStyleBackColor = False
            '
            ' lblStatus
            '
            Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(180, 70, 50)
            Me.lblStatus.Location = New System.Drawing.Point(38, 372)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(384, 46)
            Me.lblStatus.TabIndex = 9
            Me.lblStatus.Text = ""
            Me.lblStatus.UseMnemonic = False
            '
            ' chkRemember
            '
            Me.chkRemember.AutoSize = True
            Me.chkRemember.Checked = True
            Me.chkRemember.CheckState = CheckState.Checked
            Me.chkRemember.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.chkRemember.ForeColor = muted
            Me.chkRemember.Location = New System.Drawing.Point(38, 290)
            Me.chkRemember.Name = "chkRemember"
            Me.chkRemember.Size = New System.Drawing.Size(230, 21)
            Me.chkRemember.TabIndex = 10
            Me.chkRemember.Text = "记住用户名（下次自动填入）"
            Me.chkRemember.UseVisualStyleBackColor = True
            '
            ' frmLogin
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 17.0!)
            Me.AutoScaleMode = AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(740, 440)
            Me.Controls.Add(Me.pnlRight)
            Me.Controls.Add(Me.pnlLeft)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "frmLogin"
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.Text = "个人词典"
            Me.pnlLeft.ResumeLayout(False)
            Me.pnlLeft.PerformLayout()
            Me.pnlRight.ResumeLayout(False)
            Me.pnlRight.PerformLayout()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlLeft As Panel
        Friend WithEvents lblBig As Label
        Friend WithEvents lblBigSub As Label
        Friend WithEvents lblQuote As Label
        Friend WithEvents pnlRight As Panel
        Friend WithEvents lblTitle As Label
        Friend WithEvents lblTip As Label
        Friend WithEvents lblUser As Label
        Friend WithEvents txtUsername As TextBox
        Friend WithEvents lblPass As Label
        Friend WithEvents txtPassword As TextBox
        Friend WithEvents lblHost As Label
        Friend WithEvents txtHost As TextBox
        Friend WithEvents txtPort As TextBox
        Friend WithEvents btnLogin As Button
        Friend WithEvents btnRegister As Button
        Friend WithEvents lblStatus As Label
Friend WithEvents chkRemember As CheckBox

    End Class

End Namespace
