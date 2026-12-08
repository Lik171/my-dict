# -*- coding: utf-8 -*-
r"""
把查词结果卡片里写死的「中文释义 / 英文释义 / 搭配 / 例句」8 个固定控件，
替换为一个可滚动容器 pnlDetails。

之后所有语言区块由 frmMain.vb 按服务端 LANGS 命令下发的语言清单动态创建，
加一门新语言不再需要动 Designer。
可重复执行。
"""
import io
import pathlib
import re

P = pathlib.Path(r"D:\CS\DictionaryClient\frmMain.Designer.vb")
d = io.open(P, encoding="utf-8-sig").read()

if "pnlDetails" in d:
    print("SKIP: 已应用动态布局补丁")
    raise SystemExit(0)

REMOVE = ["lblDefTitle", "txtDefinition", "lblEnTitle", "txtEnglish",
          "lblPhraseTitle", "txtPhrases", "lblExampleTitle", "txtExample"]

# ---------- 1. 实例化 ----------
for c in REMOVE:
    d = re.sub(r"^\s*Me\.%s = New \w+\(\)\r?\n" % re.escape(c), "", d, flags=re.M)
old = "            Me.pnlResultCard = New Panel()\n"
assert old in d, "找不到 pnlResultCard 实例化"
d = d.replace(old, old + "            Me.pnlDetails = New Panel()\n", 1)

# ---------- 2. Controls.Add ----------
for c in REMOVE:
    d = re.sub(r"^\s*Me\.pnlResultCard\.Controls\.Add\(Me\.%s\)\r?\n" % re.escape(c),
               "", d, flags=re.M)
old = "            Me.pnlResultCard.Controls.Add(Me.lblWordBig)\n"
assert old in d, "找不到 Controls.Add(lblWordBig)"
d = d.replace(old, old + "            Me.pnlResultCard.Controls.Add(Me.pnlDetails)\n", 1)

# ---------- 3. 字段声明 ----------
for c in REMOVE:
    d = re.sub(r"^\s*Friend WithEvents %s As [\w\.]+\r?\n" % re.escape(c), "", d, flags=re.M)
old = "Friend WithEvents lblPhonetic As Label\n"
assert old in d, "找不到 lblPhonetic 声明"
d = d.replace(old, old + "Friend WithEvents pnlDetails As Panel\n", 1)

# ---------- 4. 属性定义块：按控件注释块切分并替换 ----------
marker = "            '\n            ' "
chunks = d.split(marker)
out = [chunks[0]]
inserted = False
for ch in chunks[1:]:
    name = ch.split("\n", 1)[0].strip()
    if name in REMOVE:
        if not inserted:
            out.append(
                "pnlDetails\n"
                "            '\n"
                "            Me.pnlDetails.AutoScroll = True\n"
                "            Me.pnlDetails.BackColor = System.Drawing.Color.White\n"
                "            Me.pnlDetails.Location = New System.Drawing.Point(26, 78)\n"
                "            Me.pnlDetails.Name = \"pnlDetails\"\n"
                "            Me.pnlDetails.Size = New System.Drawing.Size(612, 260)\n"
                "            Me.pnlDetails.TabIndex = 20\n")
            inserted = True
        continue
    out.append(ch)
assert inserted, "未找到任何待删除的控件定义块"
d = marker.join(out)

io.open(P, "w", encoding="utf-8-sig", newline="\r\n").write(d)
print("OK: 已移除 8 个固定释义控件，加入 pnlDetails 容器")
print("    剩余相关控件引用:", len(re.findall(r"\b(?:txtDefinition|txtEnglish|txtPhrases|txtExample)\b", d)))
