# -*- coding: utf-8 -*-
"""
编译验证辅助脚本：调用 VS 的 MSBuild 生成解决方案，并打印结果。
用法：python tools/build.py
"""
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
solution = os.path.join(ROOT, "PersonalDictionary.sln")

candidates = [
    r"C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
    r"C:\Program Files (x86)\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe",
]

msbuild = None
for c in candidates:
    if os.path.exists(c):
        msbuild = c
        break

if not msbuild:
    print("NO_MSBUILD")
    sys.exit(2)

cmd = [
    msbuild, solution,
    "/t:Build",
    "/p:Configuration=Debug",
    "/p:Platform=Any CPU",
    "/v:minimal",
    "/nologo",
]
print("RUNNING:", msbuild)
try:
    p = subprocess.run(cmd, capture_output=True, text=True, timeout=180)
    print("RETURNCODE:", p.returncode)
    print("--- STDOUT ---")
    print(p.stdout[-12000:])
    print("--- STDERR ---")
    print(p.stderr[-4000:])
    sys.exit(p.returncode)
except Exception as e:
    print("BUILD_EXCEPTION:", repr(e))
    sys.exit(3)
