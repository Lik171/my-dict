# -*- coding: utf-8 -*-
"""同步更新 README.md 与 Deploy\\readme.txt 的演示流程，使其与 14085 词富信息词库一致。

主要修正：
- serendipity 已被新词库（含 GRE 标签）收录，不能再当作「未找到」演示词，改用 quokka。
- 演示流程改为体现音标 / 中英释义 / 搭配 / 例句的分区展示。
- 补充 .bat 为 GBK 编码的说明，避免用户另存为 UTF-8 后再次乱码。
"""
import io
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent


def patch(path, pairs):
    text = io.open(path, encoding="utf-8").read()
    for old, new in pairs:
        if old not in text:
            raise SystemExit("ANCHOR NOT FOUND in %s:\n%s" % (path, old[:120]))
        text = text.replace(old, new, 1)
    io.open(path, "w", encoding="utf-8", newline="\n").write(text)
    print("updated:", path)


# ---------------- README.md ----------------
patch(ROOT / "README.md", [
    (
        """1. 用 `demo / 123456` 登录，查 `apple` → 命中**公共词库**
2. 点左侧「词库」→ 浏览 14085 条公共词条（含音标列），切到「我的词库」查看自己的词条
3. 查一个没有的词，例如 `serendipity` → 提示未找到
4. 点「录入为新词」保存 → 再查一次 → 命中**个人词库**
5. 切到「学习日志」→ 看到该词按次数降序排列
6. 注册第二个账号 `tom`，登录查 `serendipity` → 仍未找到（用户隔离）
7. 打开 `data\\logs.txt` / `data\\personal_dict.txt` → 直接看到带用户标签的纯文本记录""",
        """1. 用 `demo / 123456` 登录，查 `account` → 命中**公共词库**，分区显示音标、中文释义、英文释义、词组搭配（`account for` / `take into account`）、真题例句
2. 点左侧「词库」→ 浏览 14085 条公共词条（单词 / 音标 / 中文 / 英文四列），切到「我的词库」查看自己的词条
3. 查一个词库里没有的词，例如 `quokka` → 提示未找到
4. 点「录入为新词」，可填音标、中文释义、英文释义、搭配、例句后保存 → 再查一次 → 命中**个人词库**
5. 切到「学习日志」→ 看到该词按次数降序排列
6. 注册第二个账号 `tom`，登录查 `quokka` → 仍未找到（用户隔离）
7. 打开 `data\\logs.txt` / `data\\personal_dict.txt` → 直接看到带用户标签的纯文本记录

> 注意：14085 词库已收录 `serendipity`（GRE 词汇），不要再用它演示「未找到」；请用 `quokka`。""",
    ),
    (
        """### 不装 VS（直接运行）
双击 `Deploy\\start.bat`，自动启动服务端和客户端。""",
        """### 不装 VS（直接运行）
双击 `Deploy\\start.bat`，自动启动服务端和客户端。

> `Deploy\\*.bat` 为 **GBK(ANSI) 编码**（中文 Windows 默认代码页）。请勿用记事本「另存为 UTF-8」，
> 否则 cmd 会把中文解析成乱码命令并报「不是内部或外部命令」。
> 若需重建启动脚本，运行 `python tools\\fix_bat_encoding.py` 即可。""",
    ),
    (
        """**开箱即用包验证**：`Deploy\\` 独立运行测试 3/3 通过。""",
        """**开箱即用包验证**：`Deploy\\` 独立运行测试 3/3 通过。

**启动脚本编码修复（2026-12-02）**：`Deploy\\start.bat` / `start-server.bat` / `start-client.bat`
原为 UTF-8 编码且含 `chcp 65001`，cmd 按 GBK 解析时出现字节偏移错乱，中文提示被当作命令执行。
现统一改为 GBK 编码 + `chcp 936`，并加入 exe 存在性检查，`cmd /c` 实测解析与启动均正常。""",
    ),
])


# ---------------- Deploy\readme.txt ----------------
patch(ROOT / "Deploy" / "readme.txt", [
    (
        """【界面】
  左侧导航共四页：查词 / 词库 / 学习日志 / 关于。
  - 查词：检索公共与个人词库，显示来源；未找到时可录入新词
  - 词库：切换「公共词库 / 我的词库」浏览全部词条，支持筛选，
          双击词条可直接带到查词页
  - 学习日志：按查询次数降序排列""",
        """【界面】
  左侧导航共四页：查词 / 词库 / 学习日志 / 关于。
  - 查词：分区显示音标、中文释义、英文释义、词组搭配、真题例句，
          并标注来源（公共词库 / 我的词库）；未找到时可录入新词
  - 词库：切换「公共词库 / 我的词库」浏览全部词条
          （单词 / 音标 / 中文 / 英文四列），支持筛选，
          双击词条可直接带到查词页
  - 学习日志：按查询次数降序排列""",
    ),
    (
        """【演示流程】
  1. 查 apple        -> 命中「公共词库」
  2. 点左侧「词库」   -> 浏览全部词条
  3. 查 serendipity  -> 未找到，本次查询已记入日志
  4. 点「录入为新词」，填入释义保存
  5. 再查 serendipity -> 命中「个人词库」
  6. 切到「学习日志」 -> 看到单词按查询次数降序排列
  7. 注册第二个账号并查 serendipity -> 仍未找到（用户隔离）""",
        """【演示流程】
  词库已扩充到 14085 词，serendipity 已被收录，
  请勿再用它演示「未找到」，本流程改用 quokka。

  1. 查 account       -> 命中「公共词库」，分区显示音标、中英释义、
                         account for 等搭配、真题例句
  2. 点左侧「词库」    -> 浏览 14085 条词条，支持筛选
  3. 查 quokka        -> 未找到，本次查询已记入日志
  4. 点「录入为新词」  -> 可填音标、中文释义、英文释义、搭配、例句后保存
  5. 再查 quokka      -> 命中「个人词库」，分区显示你录入的内容
  6. 切到「学习日志」  -> 看到单词按查询次数降序排列
  7. 注册第二个账号并查 quokka -> 仍未找到（用户隔离）
  8. 查看 Server\\dictionary.txt -> 确认 quokka 没有写进公共词库""",
    ),
    (
        """  dictionary.txt     公共基础词库（所有用户只读）""",
        """  dictionary.txt     公共基础词库（14085 词，6 列富信息，所有用户只读）""",
    ),
    (
        """  - 数据文件不要用 Excel 编辑后另存为，Excel 会加 BOM 并破坏 TAB 格式；
    建议用记事本编辑并保持 UTF-8 编码。""",
        """  - 数据文件不要用 Excel 编辑后另存为，Excel 会加 BOM 并破坏 TAB 格式；
    建议用记事本编辑并保持 UTF-8 编码。
  - 本目录下的 .bat 启动脚本是 GBK(ANSI) 编码（中文 Windows 默认代码页）。
    请勿用记事本「另存为 UTF-8」，否则 cmd 会把中文解析成乱码命令，
    报「'xxx' 不是内部或外部命令」。若脚本被改坏，
    运行 python ..\\tools\\fix_bat_encoding.py 可一键重建。""",
    ),
])

print("ALL DOCS PATCHED")
