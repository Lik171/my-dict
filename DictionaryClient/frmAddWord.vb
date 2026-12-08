Imports System
Imports System.Collections.Generic
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 生词录入窗体：仅向服务端发送 ADD 请求，由服务端写入带用户标签的个人词库。
    ''' </summary>
    Public Class frmAddWord

        Private ReadOnly _username As String

        ''' <param name="username">当前登录用户，作为个人词库的数据隔离标签</param>
        ''' <param name="prefillWord">从查词界面带过来的单词</param>
        Public Sub New(username As String, prefillWord As String)
            InitializeComponent()
            _username = username
            txtWord.Text = prefillWord
            txtDefinition.Focus()
        End Sub

        Private Sub btnOK_Click(sender As Object, e As EventArgs) Handles btnOK.Click
            Dim word As String = txtWord.Text.Trim()
            Dim chinese As String = txtDefinition.Text.Trim()

            If String.IsNullOrWhiteSpace(word) OrElse String.IsNullOrWhiteSpace(chinese) Then
                MessageBox.Show("单词和中文释义都不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            ' 协议：ADD<TAB>用户名<TAB>单词<TAB>中文<TAB>音标<TAB>英文<TAB>搭配<TAB>例句
            Dim phonetic As String = txtPhonetic.Text.Trim()
            Dim english As String = txtEnglish.Text.Trim()
            Dim phrases As String = txtPhrases.Text.Trim()
            Dim example As String = txtExample.Text.Trim()
            Dim req As String = String.Join(ControlChars.Tab.ToString(),
                "ADD", _username, word, chinese, phonetic, english, phrases, example)
            Dim lines As List(Of String) = TcpHelper.Send(req)
            Dim first As String = If(lines.Count > 0, lines(0), "ERR 服务端无响应")

            If first.StartsWith("OK", StringComparison.OrdinalIgnoreCase) Then
                Me.DialogResult = DialogResult.OK
                Me.Close()
            Else
                MessageBox.Show(first, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        End Sub

    End Class

End Namespace
