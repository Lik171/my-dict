# -*- coding: utf-8 -*-
r"""
给生词录入窗体增加「其他语种释义」输入框，使个人词库也支持多语言。
协议层 ADD 已支持第 9 字段扩展语言包，这里补上 UI 入口。
可重复执行。
"""
import io
import pathlib
import re

P = pathlib.Path(r"D:\CS\DictionaryClient\frmAddWord.Designer.vb")
d = io.open(P, encoding="utf-8-sig").read()

if "txtExtra" in d:
    print("SKIP: 已包含 txtExtra")
    raise SystemExit(0)

# 1) 实例化
old = "            Me.btnOK = New Button()\n"
assert old in d, "找不到 btnOK 实例化"
d = d.replace(old,
              "            Me.lblExtra = New Label()\n"
              "            Me.txtExtra = New TextBox()\n"
              "            Me.lblExtraHint = New Label()\n" + old, 1)

# 2) 加入窗体
old = "            Me.Controls.Add(Me.btnCancel)\n"
assert old in d, "找不到 Controls.Add(btnCancel)"
d = d.replace(old,
              "            Me.Controls.Add(Me.lblExtraHint)\n"
              "            Me.Controls.Add(Me.txtExtra)\n"
              "            Me.Controls.Add(Me.lblExtra)\n" + old, 1)

# 3) 字段声明
old = "Friend WithEvents btnCancel As Button\n"
assert old in d, "找不到 btnCancel 声明"
d = d.replace(old,
              old + "Friend WithEvents lblExtra As Label\n"
                    "Friend WithEvents txtExtra As TextBox\n"
                    "Friend WithEvents lblExtraHint As Label\n", 1)

# 4) 按钮下移、窗体加高
d = d.replace("Me.btnOK.Location = New System.Drawing.Point(215, 330)",
              "Me.btnOK.Location = New System.Drawing.Point(215, 392)")
d = d.replace("Me.btnCancel.Location = New System.Drawing.Point(325, 330)",
              "Me.btnCancel.Location = New System.Drawing.Point(325, 392)")
d = d.replace("Me.ClientSize = New System.Drawing.Size(445, 380)",
              "Me.ClientSize = New System.Drawing.Size(445, 440)")

# 5) 控件定义段（插在 btnOK 段之前）
anchor = "            '\n            ' btnOK\n"
assert anchor in d, "找不到 btnOK 定义段"
block = """            '
            ' lblExtra
            '
            Me.lblExtra.AutoSize = True
            Me.lblExtra.Location = New System.Drawing.Point(20, 322)
            Me.lblExtra.Name = "lblExtra"
            Me.lblExtra.Size = New System.Drawing.Size(65, 17)
            Me.lblExtra.Text = "其他语种："
            '
            ' txtExtra
            '
            Me.txtExtra.Location = New System.Drawing.Point(88, 319)
            Me.txtExtra.Multiline = True
            Me.txtExtra.Name = "txtExtra"
            Me.txtExtra.Size = New System.Drawing.Size(337, 44)
            Me.txtExtra.ScrollBars = ScrollBars.Vertical
            Me.txtExtra.TabIndex = 12
            '
            ' lblExtraHint
            '
            Me.lblExtraHint.AutoSize = True
            Me.lblExtraHint.Font = New System.Drawing.Font("Microsoft YaHei", 8.0!)
            Me.lblExtraHint.ForeColor = System.Drawing.Color.FromArgb(130, 145, 155)
            Me.lblExtraHint.Location = New System.Drawing.Point(88, 366)
            Me.lblExtraHint.Name = "lblExtraHint"
            Me.lblExtraHint.Size = New System.Drawing.Size(337, 16)
            Me.lblExtraHint.Text = "格式：ja=りんご‖fr=pomme（多种用 ‖ 分隔，可留空）"
            '
            ' btnOK
"""
d = d.replace(anchor, block, 1)

io.open(P, "w", encoding="utf-8-sig", newline="\r\n").write(d)
print("OK: 录入窗体已加入多语言字段，ClientSize=445x440")
