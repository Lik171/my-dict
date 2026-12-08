@echo off
title 个人词典 - 一键启动
cd /d "%~dp0"

echo ============================================
echo   轻量级个人词典  C/S 架构演示
echo ============================================
echo.

if not exist "%~dp0Server\DictionaryServer.exe" (
    echo [错误] 找不到服务端：Server\DictionaryServer.exe
    pause
    exit /b 1
)
if not exist "%~dp0Client\DictionaryClient.exe" (
    echo [错误] 找不到客户端：Client\DictionaryClient.exe
    pause
    exit /b 1
)

echo [1/3] 启动服务端...
start "个人词典服务端" "%~dp0Server\DictionaryServer.exe"

echo [2/3] 等待服务端就绪...
%SystemRoot%\System32\ping.exe -n 3 127.0.0.1 >nul 2>&1

echo [3/3] 启动客户端...
start "个人词典客户端" "%~dp0Client\DictionaryClient.exe"

echo.
echo 已启动！请在客户端用 demo / 123456 登录。
echo 演示：查 account 看中文/英文释义、词组搭配与真题例句。
echo       查 苹果 或 放弃 体验汉译英反查；查 quokka 体验录入。
echo       学习日志点击任意单词即可直接查询，并自带音标与释义速览。
echo 数据：统一存放在 D:\CS\data，VS 调试与一键启动共用同一份账号。
echo 关闭系统：在服务端控制台输入 q 回车。
echo.
pause
