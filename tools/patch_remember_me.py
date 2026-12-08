# -*- coding: utf-8 -*-
"""
给登录窗体增加一个「记住用户名」复选框。
只改 Designer 的静态布局，业务逻辑在 frmLogin.vb 中。
可重复执行：检测到已打补丁就跳过。
"""
import io
import pathlib

P = pathlib.Path(r"D:\CS\DictionaryClient\frmLogin.Designer.vb")
d = io.open(P, encoding="utf-8-sig").read()

if "chkRemember" in d:
    print("SKIP: 已包含 chkRemember")
    raise SystemExit(0)

# 1) 控件实例化
old = "            Me.lblStatus = New Label()\n"
assert old in d, "找不到 lblStatus 实例化"
d = d.replace(old, old + "            Me.chkRemember = New CheckBox()\n", 1)

# 2) 加入容器
old = "            Me.pnlRight.Controls.Add(Me.lblStatus)\n"
assert old in d, "找不到 pnlRight.Controls.Add(lblStatus)"
d = d.replace(old, old + "            Me.pnlRight.Controls.Add(Me.chkRemember)\n", 1)

# 3) 控件属性定义段（插在 lblStatus 段之后、frmLogin 段之前）
anchor = "            Me.lblStatus.UseMnemonic = False\n            '\n            ' frmLogin\n"
assert anchor in d, "找不到 lblStatus 定义段结尾"
block = """            Me.lblStatus.UseMnemonic = False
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
"""
d = d.replace(anchor, block, 1)

# 4) 字段声明
old = "Friend WithEvents lblStatus As Label\n"
assert old in d, "找不到 lblStatus 字段声明"
d = d.replace(old, old + "Friend WithEvents chkRemember As CheckBox\n", 1)

io.open(P, "w", encoding="utf-8-sig", newline="\r\n").write(d)
print("OK: chkRemember 已加入 frmLogin.Designer.vb")
