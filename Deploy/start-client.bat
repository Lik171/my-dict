@echo off
title 个人词典客户端
cd /d "%~dp0Client"

if not exist "DictionaryClient.exe" (
    echo [错误] 找不到 DictionaryClient.exe
    pause
    exit /b 1
)
DictionaryClient.exe
pause
