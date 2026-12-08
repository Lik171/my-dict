# -*- coding: utf-8 -*-
"""
给 frmMain 结果卡片增加"富信息分区展示"控件。
幂等：若已打过补丁（检测到 lblPhonetic）则跳过。
"""
import io, os

PATH = r'D:\CS\DictionaryClient\frmMain.Designer.vb'

with io.open(PATH, encoding='utf-8-sig') as f:
    d = f.read()

if 'lblPhonetic' in d:
    print('ALREADY PATCHED')
    raise SystemExit(0)

# 1) 实例化区：在 txtDefinition 实例化后追加新控件
old = '            Me.txtDefinition = New TextBox()\n'
new = (old
       + '            Me.lblPhonetic = New Label()\n'
       + '            Me.lblEnTitle = New Label()\n'
       + '            Me.txtEnglish = New TextBox()\n'
       + '            Me.lblPhraseTitle = New Label()\n'
       + '            Me.txtPhrases = New TextBox()\n'
       + '            Me.lblExampleTitle = New Label()\n'
       + '            Me.txtExample = New TextBox()\n')
assert old in d
d = d.replace(old, new, 1)

# 2) 把新控件加入 pnlResultCard（Controls.Add 顺序决定 Z 序，属性在后面设置）
old = '            Me.pnlResultCard.Controls.Add(Me.txtDefinition)\n'
new = ('            Me.pnlResultCard.Controls.Add(Me.txtExample)\n'
       '            Me.pnlResultCard.Controls.Add(Me.lblExampleTitle)\n'
       '            Me.pnlResultCard.Controls.Add(Me.txtPhrases)\n'
       '            Me.pnlResultCard.Controls.Add(Me.lblPhraseTitle)\n'
       '            Me.pnlResultCard.Controls.Add(Me.txtEnglish)\n'
       '            Me.pnlResultCard.Controls.Add(Me.lblEnTitle)\n'
       '            Me.pnlResultCard.Controls.Add(Me.lblPhonetic)\n'
       + old)
assert old in d
d = d.replace(old, new, 1)

# 3) 重构结果卡片内部布局：
#    把 txtDefinition 缩小到上半区，下面依次放英文/搭配/例句
old = ('            Me.txtDefinition.Location = New System.Drawing.Point(28, 112)\n'
       '            Me.txtDefinition.Multiline = True\n'
       '            Me.txtDefinition.Name = "txtDefinition"\n'
       '            Me.txtDefinition.ReadOnly = True\n'
       '            Me.txtDefinition.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtDefinition.Size = New System.Drawing.Size(608, 170)\n'
       '            Me.txtDefinition.TabIndex = 3\n'
       '            Me.txtDefinition.Text = ""\n')
new = ('            Me.txtDefinition.Location = New System.Drawing.Point(28, 106)\n'
       '            Me.txtDefinition.Multiline = True\n'
       '            Me.txtDefinition.Name = "txtDefinition"\n'
       '            Me.txtDefinition.ReadOnly = True\n'
       '            Me.txtDefinition.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtDefinition.Size = New System.Drawing.Size(608, 55)\n'
       '            Me.txtDefinition.TabIndex = 3\n'
       '            Me.txtDefinition.Text = ""\n'
       "            '\n"
       "            ' lblPhonetic\n"
       "            '\n"
       '            Me.lblPhonetic.AutoSize = True\n'
       '            Me.lblPhonetic.Font = New System.Drawing.Font("Microsoft YaHei", 13.0!)\n'
       '            Me.lblPhonetic.ForeColor = System.Drawing.Color.FromArgb(110, 120, 135)\n'
       '            Me.lblPhonetic.Location = New System.Drawing.Point(232, 30)\n'
       '            Me.lblPhonetic.Name = "lblPhonetic"\n'
       '            Me.lblPhonetic.Size = New System.Drawing.Size(120, 22)\n'
       '            Me.lblPhonetic.TabIndex = 6\n'
       '            Me.lblPhonetic.Text = ""\n'
       "            '\n"
       "            ' lblEnTitle\n"
       "            '\n"
       '            Me.lblEnTitle.AutoSize = True\n'
       '            Me.lblEnTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)\n'
       '            Me.lblEnTitle.ForeColor = gold\n'
       '            Me.lblEnTitle.Location = New System.Drawing.Point(28, 162)\n'
       '            Me.lblEnTitle.Name = "lblEnTitle"\n'
       '            Me.lblEnTitle.Size = New System.Drawing.Size(180, 17)\n'
       '            Me.lblEnTitle.TabIndex = 7\n'
       '            Me.lblEnTitle.Text = "ENGLISH  英文释义"\n'
       "            '\n"
       "            ' txtEnglish\n"
       "            '\n"
       '            Me.txtEnglish.BackColor = System.Drawing.Color.White\n'
       '            Me.txtEnglish.BorderStyle = BorderStyle.None\n'
       '            Me.txtEnglish.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)\n'
       '            Me.txtEnglish.ForeColor = ink\n'
       '            Me.txtEnglish.Location = New System.Drawing.Point(28, 180)\n'
       '            Me.txtEnglish.Multiline = True\n'
       '            Me.txtEnglish.Name = "txtEnglish"\n'
       '            Me.txtEnglish.ReadOnly = True\n'
       '            Me.txtEnglish.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtEnglish.Size = New.System.Drawing.Size(608, 40)\n'
       '            Me.txtEnglish.TabIndex = 8\n'
       '            Me.txtEnglish.Text = ""\n'
       "            '\n"
       "            ' lblPhraseTitle\n"
       "            '\n"
       '            Me.lblPhraseTitle.AutoSize = True\n'
       '            Me.lblPhraseTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)\n'
       '            Me.lblPhraseTitle.ForeColor = gold\n'
       '            Me.lblPhraseTitle.Location = New System.Drawing.Point(28, 224)\n'
       '            Me.lblPhraseTitle.Name = "lblPhraseTitle"\n'
       '            Me.lblPhraseTitle.Size = New System.Drawing.Size(180, 17)\n'
       '            Me.lblPhraseTitle.TabIndex = 9\n'
       '            Me.lblPhraseTitle.Text = "PHRASES  常用搭配"\n'
       "            '\n"
       "            ' txtPhrases\n"
       "            '\n"
       '            Me.txtPhrases.BackColor = System.Drawing.Color.White\n'
       '            Me.txtPhrases.BorderStyle = BorderStyle.None\n'
       '            Me.txtPhrases.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)\n'
       '            Me.txtPhrases.ForeColor = ink\n'
       '            Me.txtPhrases.Location = New System.Drawing.Point(28, 242)\n'
       '            Me.txtPhrases.Multiline = True\n'
       '            Me.txtPhrases.Name = "txtPhrases"\n'
       '            Me.txtPhrases.ReadOnly = True\n'
       '            Me.txtPhrases.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtPhrases.Size = New System.Drawing.Size(608, 36)\n'
       '            Me.txtPhrases.TabIndex = 10\n'
       '            Me.txtPhrases.Text = ""\n'
       "            '\n"
       "            ' lblExampleTitle\n"
       "            '\n"
       '            Me.lblExampleTitle.AutoSize = True\n'
       '            Me.lblExampleTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)\n'
       '            Me.lblExampleTitle.ForeColor = gold\n'
       '            Me.lblExampleTitle.Location = New System.Drawing.Point(28, 282)\n'
       '            Me.lblExampleTitle.Name = "lblExampleTitle"\n'
       '            Me.lblExampleTitle.Size = New System.Drawing.Size(200, 17)\n'
       '            Me.lblExampleTitle.TabIndex = 11\n'
       '            Me.lblExampleTitle.Text = "EXAMPLE  真题例句"\n'
       "            '\n"
       "            ' txtExample\n"
       "            '\n"
       '            Me.txtExample.BackColor = System.Drawing.Color.White\n'
       '            Me.txtExample.BorderStyle = BorderStyle.None\n'
       '            Me.txtExample.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)\n'
       '            Me.txtExample.ForeColor = ink\n'
       '            Me.txtExample.Location = New System.Drawing.Point(28, 300)\n'
       '            Me.txtExample.Multiline = True\n'
       '            Me.txtExample.Name = "txtExample"\n'
       '            Me.txtExample.ReadOnly = True\n'
       '            Me.txtExample.ScrollBars = ScrollBars.Vertical\n'
       '            Me.txtExample.Size = New System.Drawing.Size(608, 36)\n'
       '            Me.txtExample.TabIndex = 12\n'
       '            Me.txtExample.Text = ""\n')
assert old in d, 'txtDefinition property block not found'
d = d.replace(old, new, 1)

# 4) 扩大结果卡片高度以容纳新分区（300 -> 430）
d = d.replace('Me.pnlResultCard.Size = New System.Drawing.Size(664, 300)',
              'Me.pnlResultCard.Size = New System.Drawing.Size(664, 350)', 1)

# 5) 把录入按钮下移，避免与加高后的卡片重叠（448 -> 578）
d = d.replace('Me.btnAddWord.Location = New System.Drawing.Point(28, 448)',
              'Me.btnAddWord.Location = New System.Drawing.Point(28, 490)', 1)

# 6) 声明区追加控件字段
old = '        Friend WithEvents txtDefinition As TextBox\n'
new = (old
       + '        Friend WithEvents lblPhonetic As Label\n'
       + '        Friend WithEvents lblEnTitle As Label\n'
       + '        Friend WithEvents txtEnglish As TextBox\n'
       + '        Friend WithEvents lblPhraseTitle As Label\n'
       + '        Friend WithEvents txtPhrases As TextBox\n'
       + '        Friend WithEvents lblExampleTitle As Label\n'
       + '        Friend WithEvents txtExample As TextBox\n')
assert old in d
d = d.replace(old, new, 1)

with io.open(PATH, 'w', encoding='utf-8-sig', newline='\n') as f:
    f.write(d)
print('PATCHED frmMain.Designer.vb')
