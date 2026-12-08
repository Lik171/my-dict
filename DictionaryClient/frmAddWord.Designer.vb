Imports System.Windows.Forms

Namespace DictionaryClient

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class frmAddWord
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
            Me.lblWord = New Label()
            Me.txtWord = New TextBox()
            Me.lblDef = New Label()
            Me.txtDefinition = New TextBox()
            Me.lblPhonetic = New Label()
            Me.txtPhonetic = New TextBox()
            Me.lblEnglish = New Label()
            Me.txtEnglish = New TextBox()
            Me.lblPhrases = New Label()
            Me.txtPhrases = New TextBox()
            Me.lblExample = New Label()
            Me.txtExample = New TextBox()
            Me.btnOK = New Button()
            Me.btnCancel = New Button()
            Me.SuspendLayout()
            '
            ' lblWord
            '
            Me.lblWord.AutoSize = True
            Me.lblWord.Location = New System.Drawing.Point(20, 22)
            Me.lblWord.Name = "lblWord"
            Me.lblWord.Size = New System.Drawing.Size(70, 17)
            Me.lblWord.TabIndex = 0
            Me.lblWord.Text = "单词："
            '
            ' txtWord
            '
            Me.txtWord.Location = New System.Drawing.Point(95, 19)
            Me.txtWord.Name = "txtWord"
            Me.txtWord.Size = New System.Drawing.Size(330, 23)
            Me.txtWord.TabIndex = 1
            '
            ' lblDef
            '
            Me.lblDef.AutoSize = True
            Me.lblDef.Location = New System.Drawing.Point(20, 62)
            Me.lblDef.Name = "lblDef"
            Me.lblDef.Size = New System.Drawing.Size(70, 17)
            Me.lblDef.TabIndex = 2
            Me.lblDef.Text = "中文："
            '
            ' txtDefinition
            '
            Me.txtDefinition.Location = New System.Drawing.Point(88, 85)
            Me.txtDefinition.Multiline = True
            Me.txtDefinition.Name = "txtDefinition"
            Me.txtDefinition.ScrollBars = ScrollBars.Vertical
            Me.txtDefinition.Size = New System.Drawing.Size(337, 70)
            Me.txtDefinition.TabIndex = 3
            '
            ' lblPhonetic
            '
            Me.lblPhonetic.AutoSize = True
            Me.lblPhonetic.Location = New System.Drawing.Point(20, 55)
            Me.lblPhonetic.Name = "lblPhonetic"
            Me.lblPhonetic.Size = New System.Drawing.Size(65, 17)
            Me.lblPhonetic.TabIndex = 6
            Me.lblPhonetic.Text = "音标："
            '
            ' txtPhonetic
            '
            Me.txtPhonetic.Location = New System.Drawing.Point(88, 52)
            Me.txtPhonetic.Name = "txtPhonetic"
            Me.txtPhonetic.Size = New System.Drawing.Size(337, 23)
            Me.txtPhonetic.TabIndex = 7
            '
            ' lblEnglish
            '
            Me.lblEnglish.AutoSize = True
            Me.lblEnglish.Location = New System.Drawing.Point(20, 168)
            Me.lblEnglish.Name = "lblEnglish"
            Me.lblEnglish.Size = New System.Drawing.Size(65, 17)
            Me.lblEnglish.TabIndex = 8
            Me.lblEnglish.Text = "英文："
            '
            ' txtEnglish
            '
            Me.txtEnglish.Location = New System.Drawing.Point(88, 165)
            Me.txtEnglish.Multiline = True
            Me.txtEnglish.Name = "txtEnglish"
            Me.txtEnglish.ScrollBars = ScrollBars.Vertical
            Me.txtEnglish.Size = New System.Drawing.Size(337, 45)
            Me.txtEnglish.TabIndex = 9
            '
            ' lblPhrases
            '
            Me.lblPhrases.AutoSize = True
            Me.lblPhrases.Location = New System.Drawing.Point(20, 222)
            Me.lblPhrases.Name = "lblPhrases"
            Me.lblPhrases.Size = New System.Drawing.Size(65, 17)
            Me.lblPhrases.TabIndex = 10
            Me.lblPhrases.Text = "搭配："
            '
            ' txtPhrases
            '
            Me.txtPhrases.Location = New System.Drawing.Point(88, 219)
            Me.txtPhrases.Multiline = True
            Me.txtPhrases.Name = "txtPhrases"
            Me.txtPhrases.ScrollBars = ScrollBars.Vertical
            Me.txtPhrases.Size = New System.Drawing.Size(337, 40)
            Me.txtPhrases.TabIndex = 11
            '
            ' lblExample
            '
            Me.lblExample.AutoSize = True
            Me.lblExample.Location = New System.Drawing.Point(20, 270)
            Me.lblExample.Name = "lblExample"
            Me.lblExample.Size = New System.Drawing.Size(65, 17)
            Me.lblExample.TabIndex = 12
            Me.lblExample.Text = "例句："
            '
            ' txtExample
            '
            Me.txtExample.Location = New System.Drawing.Point(88, 267)
            Me.txtExample.Multiline = True
            Me.txtExample.Name = "txtExample"
            Me.txtExample.ScrollBars = ScrollBars.Vertical
            Me.txtExample.Size = New System.Drawing.Size(337, 45)
            Me.txtExample.TabIndex = 13
            '
            ' btnOK
            '
            Me.btnOK.Location = New System.Drawing.Point(215, 340)
            Me.btnOK.Name = "btnOK"
            Me.btnOK.Size = New System.Drawing.Size(100, 34)
            Me.btnOK.TabIndex = 4
            Me.btnOK.Text = "保 存"
            Me.btnOK.UseVisualStyleBackColor = True
            '
            ' btnCancel
            '
            Me.btnCancel.DialogResult = DialogResult.Cancel
            Me.btnCancel.Location = New System.Drawing.Point(325, 340)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(100, 34)
            Me.btnCancel.TabIndex = 5
            Me.btnCancel.Text = "取 消"
            Me.btnCancel.UseVisualStyleBackColor = True
            '
            ' frmAddWord
            '
            Me.AcceptButton = Me.btnOK
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 17.0!)
            Me.AutoScaleMode = AutoScaleMode.Font
            Me.CancelButton = Me.btnCancel
            Me.ClientSize = New System.Drawing.Size(445, 390)
            Me.Controls.Add(Me.btnCancel)
            Me.Controls.Add(Me.btnOK)
            Me.Controls.Add(Me.txtExample)
            Me.Controls.Add(Me.lblExample)
            Me.Controls.Add(Me.txtPhrases)
            Me.Controls.Add(Me.lblPhrases)
            Me.Controls.Add(Me.txtEnglish)
            Me.Controls.Add(Me.lblEnglish)
            Me.Controls.Add(Me.txtPhonetic)
            Me.Controls.Add(Me.lblPhonetic)
            Me.Controls.Add(Me.txtDefinition)
            Me.Controls.Add(Me.lblDef)
            Me.Controls.Add(Me.txtWord)
            Me.Controls.Add(Me.lblWord)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "frmAddWord"
            Me.StartPosition = FormStartPosition.CenterParent
            Me.Text = "录入个人生词"
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents lblWord As Label
        Friend WithEvents txtWord As TextBox
        Friend WithEvents lblDef As Label
        Friend WithEvents txtDefinition As TextBox
        Friend WithEvents lblPhonetic As Label
        Friend WithEvents txtPhonetic As TextBox
        Friend WithEvents lblEnglish As Label
        Friend WithEvents txtEnglish As TextBox
        Friend WithEvents lblPhrases As Label
        Friend WithEvents txtPhrases As TextBox
        Friend WithEvents lblExample As Label
        Friend WithEvents txtExample As TextBox
        Friend WithEvents btnOK As Button
        Friend WithEvents btnCancel As Button

    End Class

End Namespace
