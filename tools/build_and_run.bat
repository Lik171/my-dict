@echo off
title Personal Dictionary - Build and Run
cd /d "%~dp0"

echo ============================================
echo   Personal Dictionary - Build and Run
echo ============================================
echo.

rem ---------- Step 1: find MSBuild ----------
set "MSB=C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSB%" set "MSB=C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\amd64\MSBuild.exe"
if not exist "%MSB%" set "MSB=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSB%" set "MSB=C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSB%" set "MSB=C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"

if not exist "%MSB%" (
    echo [ERROR] MSBuild.exe not found.
    echo Please open D:\CS\PersonalDictionary.sln in Visual Studio
    echo and press Ctrl+Shift+B to build, then run these two exe files:
    echo   D:\CS\DictionaryServer\bin\Debug\DictionaryServer.exe
    echo   D:\CS\DictionaryClient\bin\Debug\DictionaryClient.exe
    echo.
    pause
    exit /b 1
)
echo [1/4] Compiler: %MSB%

rem ---------- Step 2: build solution ----------
echo [2/4] Building solution...
"%MSB%" "%~dp0PersonalDictionary.sln" /p:Configuration=Debug /v:minimal /nologo
if errorlevel 1 (
    echo.
    echo [ERROR] Build FAILED. See errors above.
    echo Or open the .sln in VS and check the Error List.
    echo.
    pause
    exit /b 1
)
echo       Build OK.

rem ---------- Step 3: copy data files ----------
echo [3/4] Copying data files...
if not exist "%~dp0DictionaryServer\bin\Debug" mkdir "%~dp0DictionaryServer\bin\Debug"
copy /Y "%~dp0data\*.txt" "%~dp0DictionaryServer\bin\Debug\" >nul 2>&1
echo       Data files ready.

rem ---------- Step 4: start server and client ----------
echo [4/4] Starting server and client...
start "Dictionary Server" "%~dp0DictionaryServer\bin\Debug\DictionaryServer.exe"
%SystemRoot%\System32\timeout.exe /t 3 /nobreak >nul 2>&1
start "Dictionary Client" "%~dp0DictionaryClient\bin\Debug\DictionaryClient.exe"

echo.
echo ============================================
echo   Started! Login with: demo / 123456
echo   Stop server: type q in server window
echo ============================================
echo.
pause
