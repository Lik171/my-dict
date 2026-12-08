# -*- coding: utf-8 -*-
"""
修复部署包中 .bat 启动脚本的编码问题，可重复执行。

背景
----
Windows 的 cmd.exe 按系统 ANSI 代码页（中文 Windows = GBK / cp936）逐行解析
批处理文件。若 .bat 保存成 UTF-8 且含中文，中文会被按 GBK 错误解读；若脚本里
还写了 chcp 65001，cmd 读取 UTF-8 文件时会出现字节偏移错乱，把行中间的碎片
当成命令执行，报出大量「'xxx' 不是内部或外部命令」。

修复
----
1. 三个 .bat 统一以 GBK(cp936) 编码写出（无 BOM），中文提示即可正常显示；
2. 彻底移除 chcp 行：文件编码与默认代码页一致，无需切换代码页，
   也避免某些环境 PATH 异常时找不到 chcp.com；
3. 延时用 %SystemRoot%\\System32\\ping.exe 绝对路径，不依赖 PATH；
4. 加入 exe 存在性检查，避免 start 静默失败却不报错。

运行：python tools/fix_bat_encoding.py
"""
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
DEPLOY = ROOT / "Deploy"

START = """@echo off
title 个人词典 - 一键启动
cd /d "%~dp0"

echo ============================================
echo   轻量级个人词典  C/S 架构演示
echo ============================================
echo.

if not exist "%~dp0Server\\DictionaryServer.exe" (
    echo [错误] 找不到服务端：Server\\DictionaryServer.exe
    pause
    exit /b 1
)
if not exist "%~dp0Client\\DictionaryClient.exe" (
    echo [错误] 找不到客户端：Client\\DictionaryClient.exe
    pause
    exit /b 1
)

echo [1/3] 启动服务端...
start "个人词典服务端" "%~dp0Server\\DictionaryServer.exe"

echo [2/3] 等待服务端就绪...
%SystemRoot%\\System32\\ping.exe -n 3 127.0.0.1 >nul 2>&1

echo [3/3] 启动客户端...
start "个人词典客户端" "%~dp0Client\\DictionaryClient.exe"

echo.
echo 已启动！请在客户端用 demo / 123456 登录。
echo 演示：查 account 看中文/英文释义、词组搭配与真题例句。
echo       查 苹果 或 放弃 体验汉译英反查；查 quokka 体验录入。
echo       学习日志点击任意单词即可直接查询，并自带音标与释义速览。
echo 数据：统一存放在 D:\\CS\\data，VS 调试与一键启动共用同一份账号。
echo 关闭系统：在服务端控制台输入 q 回车。
echo.
pause
"""

START_SERVER = """@echo off
title 个人词典服务端
cd /d "%~dp0Server"

if not exist "DictionaryServer.exe" (
    echo [错误] 找不到 DictionaryServer.exe
    pause
    exit /b 1
)
DictionaryServer.exe
pause
"""

START_CLIENT = """@echo off
title 个人词典客户端
cd /d "%~dp0Client"

if not exist "DictionaryClient.exe" (
    echo [错误] 找不到 DictionaryClient.exe
    pause
    exit /b 1
)
DictionaryClient.exe
pause
"""

FILES = {
    "start.bat": START,
    "start-server.bat": START_SERVER,
    "start-client.bat": START_CLIENT,
}


def main():
    for name, text in FILES.items():
        path = DEPLOY / name
        # 统一换行、以 GBK 写出，绝不带 BOM
        data = text.replace("\r\n", "\n").replace("\n", "\r\n").encode("gbk")
        path.write_bytes(data)
        print("GBK written:", path, len(data), "bytes")

    print("\n--- verify ---")
    ok = True
    for p in sorted(DEPLOY.glob("*.bat")):
        b = p.read_bytes()
        has_bom = b.startswith(b"\xef\xbb\xbf")
        try:
            s = b.decode("gbk")
            dec = "GBK OK"
        except UnicodeDecodeError:
            s = ""
            dec = "GBK FAIL"
            ok = False
        has_chcp = "chcp" in s.lower()
        if has_bom or has_chcp or dec != "GBK OK":
            ok = False
        print(f"{p.name:22s} {len(b):5d} B  BOM={has_bom}  {dec}  chcp={has_chcp}")
    print("ALL OK" if ok else "SOMETHING WRONG")
    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
