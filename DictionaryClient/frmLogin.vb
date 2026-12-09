Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 登录 / 注册窗体：构造 REGISTER / LOGIN 请求，并展示服务端返回结果。
    ''' 用户名会记在本地纯文本文件中（%AppData%\PersonalDictionary\lastuser.txt），
    ''' 下次打开自动填入，避免「每次都像新用户」的错觉。注意：只记用户名，
    ''' 绝不保存密码，密码校验始终由服务端完成。
    ''' </summary>
    Public Class frmLogin

        Public Sub New()
            InitializeComponent()
        End Sub

        ''' <summary>本地记住用户名文件的路径（纯文本，零第三方依赖）。</summary>
        Private Shared Function LastUserPath() As String
            Dim folder As String = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PersonalDictionary")
            Directory.CreateDirectory(folder)
            Return Path.Combine(folder, "lastuser.txt")
        End Function

        Private Shared Sub SaveLastUser(username As String)
            Try
                File.WriteAllText(LastUserPath(), username, New System.Text.UTF8Encoding(False))
            Catch ex As Exception
                ' 本地配置写入失败不应影响登录主流程。
            End Try
        End Sub

        Private Shared Sub ClearLastUser()
            Try
                Dim p As String = LastUserPath()
                If File.Exists(p) Then File.Delete(p)
            Catch ex As Exception
            End Try
        End Sub

        ''' <summary>窗体加载时自动填入上次登录的用户名。</summary>
        Private Sub frmLogin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Try
                Dim p As String = LastUserPath()
                If File.Exists(p) Then
                    Dim saved As String = File.ReadAllText(p, New System.Text.UTF8Encoding(False)).Trim()
                    If saved.Length > 0 Then
                        txtUsername.Text = saved
                        chkRemember.Checked = True
                        ' 光标直接落到密码框，省去再点一次
                        txtPassword.Focus()
                    End If
                End If
            Catch ex As Exception
            End Try
        End Sub

        ''' <summary>按复选框状态保存或清除记住的用户名。</summary>
        Private Sub RememberIfWanted(username As String)
            If chkRemember.Checked Then
                SaveLastUser(username)
            Else
                ClearLastUser()
            End If
        End Sub

        ''' <summary>把界面上的服务端地址和端口同步到 TcpHelper。</summary>
        Private Function ApplyServerSettings() As Boolean
            Dim port As Integer = 8888
            If Not Integer.TryParse(txtPort.Text.Trim(), port) OrElse port < 1 OrElse port > 65535 Then
                lblStatus.Text = "端口必须是 1-65535 之间的整数。"
                Return False
            End If

            If String.IsNullOrWhiteSpace(txtHost.Text) Then
                lblStatus.Text = "服务端地址不能为空。"
                Return False
            End If

            TcpHelper.ServerHost = txtHost.Text.Trim()
            TcpHelper.ServerPort = port
            Return True
        End Function

        Private Sub btnLogin_Click(sender As Object, e As EventArgs) Handles btnLogin.Click
            If String.IsNullOrWhiteSpace(txtUsername.Text) OrElse String.IsNullOrWhiteSpace(txtPassword.Text) Then
                lblStatus.Text = "请输入用户名和密码。"
                Return
            End If
            If Not ApplyServerSettings() Then Return

            ' 协议：LOGIN <TAB> 用户名 <TAB> 密码
            Dim req As String = String.Join(ControlChars.Tab.ToString(), "LOGIN", txtUsername.Text.Trim(), txtPassword.Text)
            Dim lines As List(Of String) = TcpHelper.Send(req)
            Dim first As String = If(lines.Count > 0, lines(0), "ERR 服务端无响应")

            If first.StartsWith("OK", StringComparison.OrdinalIgnoreCase) Then
                ' 服务端会在第二列返回账号的规范写法（用户名不区分大小写），
                ' 之后一切按这个写法记账，避免 lll / LLL 记成两份数据。
                Dim p As String() = first.Split(ControlChars.Tab)
                Dim realName As String = If(p.Length > 1 AndAlso p(1).Trim().Length > 0,
                                            p(1).Trim(), txtUsername.Text.Trim())
                lblStatus.ForeColor = System.Drawing.Color.FromArgb(30, 130, 60)
                lblStatus.Text = "登录成功，当前账号：" & realName
                RememberIfWanted(realName)
                Dim main As New frmMain(realName)
                Me.Hide()
                main.ShowDialog()
                Me.Close()
            Else
                lblStatus.ForeColor = System.Drawing.Color.FromArgb(180, 35, 35)
                lblStatus.Text = first
            End If
        End Sub

        Private Sub btnRegister_Click(sender As Object, e As EventArgs) Handles btnRegister.Click
            If String.IsNullOrWhiteSpace(txtUsername.Text) OrElse String.IsNullOrWhiteSpace(txtPassword.Text) Then
                lblStatus.Text = "请输入用户名和密码。"
                Return
            End If
            If Not ApplyServerSettings() Then Return

            ' 协议：REGISTER <TAB> 用户名 <TAB> 密码（服务端负责加盐哈希，绝不保存明文）
            Dim req As String = String.Join(ControlChars.Tab.ToString(), "REGISTER", txtUsername.Text.Trim(), txtPassword.Text)
            Dim lines As List(Of String) = TcpHelper.Send(req)
            Dim first As String = If(lines.Count > 0, lines(0), "ERR 服务端无响应")

            lblStatus.Text = first
            If first.StartsWith("OK", StringComparison.OrdinalIgnoreCase) Then
                lblStatus.ForeColor = System.Drawing.Color.FromArgb(30, 130, 60)
                RememberIfWanted(txtUsername.Text.Trim())
            Else
                lblStatus.ForeColor = System.Drawing.Color.FromArgb(180, 35, 35)
            End If
        End Sub

        ' 在密码框回车直接登录，提升体验。
        Private Sub txtPassword_KeyDown(sender As Object, e As KeyEventArgs) Handles txtPassword.KeyDown
            If e.KeyCode = Keys.Enter Then
                btnLogin.PerformClick()
            End If
        End Sub

    End Class

End Namespace
