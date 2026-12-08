@echo off
title 个人词典服务端
cd /d "%~dp0Server"

if not exist "DictionaryServer.exe" (
    echo [错误] 找不到 DictionaryServer.exe
    pause
    exit /b 1
)
DictionaryServer.exe
pause
