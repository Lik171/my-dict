# -*- coding: utf-8 -*-
"""重构 frmAddWord 支持富信息录入：音标/中文/英文/搭配/例句。幂等。"""
import io

PATH = r'D:\CS\DictionaryClient\frmAddWord.Designer.vb'
with io.open(PATH, encoding='utf-8-sig') as f:
    d = f.read()

if 'txtPhonetic' in d:
    print('ALREADY PATCHED')
    raise SystemExit(0)

# 1) 实例化
old = '            Me.txtDefinition = New TextBox()\n'
new = (old
       + '            Me.lblPhonetic = New Label()\n'
       + '            Me.txtPhonetic = New TextBox()\n'
       + '            Me.lblEnglish = New Label()\n'
       + '            Me.txtEnglish = New TextBox()\n'
       + '            Me.lblPhrases = New Label()\n'
       + '            Me.txtPhrases = New TextBox()\n'
       + '            Me.lblExample = New Label()\n'
       + '            Me.txtExample = New TextBox()\n')
assert old in d; d = d.replace(old, new, 1)

# 2) Controls.Add（顺序即 Z 序）
old = '            Me.Controls.Add(Me.txtDefinition)\n'
new = ('            Me.Controls.Add(Me.txtExample)\n'
       '            Me.Controls.Add(Me.lblExample)\n'
       '            Me.Controls.Add(Me.txtPhrases)\n'
       '            Me.Controls.Add(Me.lblPhrases)\n'
       '            Me.Controls.Add(Me.txtEnglish)\n'
       '            Me.Controls.Add(Me.lblEnglish)\n'
       '            Me.Controls.Add(Me.txtPhonetic)\n'
       '            Me.Controls.Add(Me.lblPhonetic)\n'
       + old)
assert old in d; d = d.replace(old, new, 1)

# 3) 重排控件位置。新布局：
#    单词 y19 / 音标 y52 / 中文释义 y85(高70) / 英文 y170(高45) / 搭配 y230(高40) / 例句 y285(高45) / 按钮 y345
old = ('            Me.txtDefinition.Location = New System.Drawing.Point(20, 85)\n'
       '            Me.txtDefinition.Multiline = True\n'
       '            Me.txtDefinition.Name = "txtDefinition"\n'
       '            Me.txtDefinition.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtDefinition.Size = New System.Drawing.Size(405, 150)\n'
       '            Me.txtDefinition.TabIndex = 3\n')
new = ('            Me.txtDefinition.Location = New System.Drawing.Point(88, 85)\n'
       '            Me.txtDefinition.Multiline = True\n'
       '            Me.txtDefinition.Name = "txtDefinition"\n'
       '            Me.txtDefinition.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtDefinition.Size = New System.Drawing.Size(337, 70)\n'
       '            Me.txtDefinition.TabIndex = 3\n'
       "            '\n"
       "            ' lblPhonetic\n"
       "            '\n"
       '            Me.lblPhonetic.AutoSize = True\n'
       '            Me.lblPhonetic.Location = New System.Drawing.Point(20, 55)\n'
       '            Me.lblPhonetic.Name = "lblPhonetic"\n'
       '            Me.lblPhonetic.Size = New System.Drawing.Size(65, 17)\n'
       '            Me.lblPhonetic.TabIndex = 6\n'
       '            Me.lblPhonetic.Text = "音标："\n'
       "            '\n"
       "            ' txtPhonetic\n"
       "            '\n"
       '            Me.txtPhonetic.Location = New System.Drawing.Point(88, 52)\n'
       '            Me.txtPhonetic.Name = "txtPhonetic"\n'
       '            Me.txtPhonetic.Size = New System.Drawing.Size(337, 23)\n'
       '            Me.txtPhonetic.TabIndex = 7\n'
       "            '\n"
       "            ' lblEnglish\n"
       "            '\n"
       '            Me.lblEnglish.AutoSize = True\n'
       '            Me.lblEnglish.Location = New System.Drawing.Point(20, 168)\n'
       '            Me.lblEnglish.Name = "lblEnglish"\n'
       '            Me.lblEnglish.Size = New System.Drawing.Size(65, 17)\n'
       '            Me.lblEnglish.TabIndex = 8\n'
       '            Me.lblEnglish.Text = "英文："\n'
       "            '\n"
       "            ' txtEnglish\n"
       "            '\n"
       '            Me.txtEnglish.Location = New System.Drawing.Point(88, 165)\n'
       '            Me.txtEnglish.Multiline = True\n'
       '            Me.txtEnglish.Name = "txtEnglish"\n'
       '            Me.txtEnglish.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtEnglish.Size = New System.Drawing.Size(337, 45)\n'
       '            Me.txtEnglish.TabIndex = 9\n'
       "            '\n"
       "            ' lblPhrases\n"
       "            '\n"
       '            Me.lblPhrases.AutoSize = True\n'
       '            Me.lblPhrases.Location = New System.Drawing.Point(20, 222)\n'
       '            Me.lblPhrases.Name = "lblPhrases"\n'
       '            Me.lblPhrases.Size = New System.Drawing.Size(65, 17)\n'
       '            Me.lblPhrases.TabIndex = 10\n'
       '            Me.lblPhrases.Text = "搭配："\n'
       "            '\n"
       "            ' txtPhrases\n"
       "            '\n"
       '            Me.txtPhrases.Location = New System.Drawing.Point(88, 219)\n'
       '            Me.txtPhrases.Multiline = True\n'
       '            Me.txtPhrases.Name = "txtPhrases"\n'
       '            Me.txtPhrases.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtPhrases.Size = New System.Drawing.Size(337, 40)\n'
       '            Me.txtPhrases.TabIndex = 11\n'
       "            '\n"
       "            ' lblExample\n"
       "            '\n"
       '            Me.lblExample.AutoSize = True\n'
       '            Me.lblExample.Location = New System.Drawing.Point(20, 270)\n'
       '            Me.lblExample.Name = "lblExample"\n'
       '            Me.lblExample.Size = New System.Drawing.Size(65, 17)\n'
       '            Me.lblExample.TabIndex = 12\n'
       '            Me.lblExample.Text = "例句："\n'
       "            '\n"
       "            ' txtExample\n"
       "            '\n"
       '            Me.txtExample.Location = New System.Drawing.Point(88, 267)\n'
       '            Me.txtExample.Multiline = True\n'
       '            Me.txtExample.Name = "txtExample"\n'
       '            Me.txtExample.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtExample.Size = New System.Drawing.Size(337, 45)\n'
       '            Me.txtExample.TabIndex = 13\n')
assert old in d, 'txtDefinition block not found'; d = d.replace(old, new, 1)

# 中文释义标签文字
d = d.replace('Me.lblDef.Text = "释义："', 'Me.lblDef.Text = "中文："', 1)

# 按钮下移，窗体加高
d = d.replace('Me.btnOK.Location = New System.Drawing.Point(215, 255)',
              'Me.btnOK.Location = New System.Drawing.Point(215, 330)', 1)
d = d.replace('Me.btnCancel.Location = New System.Drawing.Point(325, 255)',
              'Me.btnCancel.Location = New System.Drawing.Point(325, 330)', 1)
d = d.replace('Me.ClientSize = New System.Drawing.Size(445, 305)',
              'Me.ClientSize = New System.Drawing.Size(445, 380)', 1)

# 4) 字段声明
old = '        Friend WithEvents txtDefinition As TextBox\n'
new = (old
       + '        Friend WithEvents lblPhonetic As Label\n'
       + '        Friend WithEvents txtPhonetic As TextBox\n'
       + '        Friend WithEvents lblEnglish As Label\n'
       + '        Friend WithEvents txtEnglish As TextBox\n'
       + '        Friend WithEvents lblPhrases As Label\n'
       + '        Friend WithEvents txtPhrases As TextBox\n'
       + '        Friend WithEvents lblExample As Label\n'
       + '        Friend WithEvents txtExample As TextBox\n')
assert old in d; d = d.replace(old, new, 1)

with io.open(PATH, 'w', encoding='utf-8-sig', newline='\n') as f:
    f.write(d)
print('PATCHED frmAddWord.Designer.vb')
