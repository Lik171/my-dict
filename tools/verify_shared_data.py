# -*- coding: utf-8 -*-
r"""
验证统一数据目录：Deploy 与 bin\Debug 两个不同位置的 exe，
在都不传数据目录参数的情况下，必须解析到同一份 D:\CS\data。

判据：在 A 上注册账号，立刻能在 B 上登录；且只有 data\users.txt 被写入。
测试账号会在结束时清理，不污染交付数据。
"""
import pathlib
import subprocess
import socket
import time
import os
import io

ROOT = pathlib.Path(r"D:\CS")
DATA = ROOT / "data"
EXE_A = ROOT / "Deploy" / "Server" / "DictionaryServer.exe"
EXE_B = ROOT / "DictionaryServer" / "bin" / "Debug" / "DictionaryServer.exe"
PORT_A, PORT_B = 18901, 18902
TEST_USER = "SHAREDU"


def wait_ready(port, timeout=20):
    """轮询 PING，等服务端真正完成索引构建并进入 accept 循环。"""
    end = time.time() + timeout
    while time.time() < end:
        try:
            s = socket.create_connection(("127.0.0.1", port), timeout=1)
            s.sendall(b"PING\n")
            d = s.recv(1024)
            s.close()
            if b"PONG" in d:
                return True
        except Exception:
            pass
        time.sleep(0.15)
    return False


def call(port, req):
    s = socket.create_connection(("127.0.0.1", port), timeout=10)
    s.sendall((req + "\n").encode("utf-8"))
    buf = b""
    while True:
        c = s.recv(65536)
        if not c:
            break
        buf += c
    s.close()
    return buf.decode("utf-8", "replace").strip().split("\t")[0][:100]


procs = []
logs = []
try:
    for exe, port, tag in ((EXE_A, PORT_A, "Deploy"), (EXE_B, PORT_B, "binDebug")):
        log = ROOT / "tools" / ("_shared_%s.log" % tag)
        fh = open(log, "wb")
        logs.append(fh)
        # 只传端口，故意不传数据目录参数
        procs.append(subprocess.Popen([str(exe), str(port)], stdout=fh,
                                      stderr=subprocess.STDOUT))
        if not wait_ready(port):
            raise RuntimeError("服务端 %s 未就绪（端口 %d）" % (tag, port))

    print("=== 两个 exe 控制台报告的数据目录 ===")
    for tag in ("Deploy", "binDebug"):
        p = ROOT / "tools" / ("_shared_%s.log" % tag)
        txt = p.read_bytes().decode("gbk", "replace")
        for line in txt.splitlines():
            if "数据目录" in line or "共用同一份" in line:
                print("  [%s] %s" % (tag, line.strip()))

    print()
    print("=== 跨进程共享验证 ===")
    r1 = call(PORT_A, "REGISTER\t%s\tpwd123" % TEST_USER)
    r2 = call(PORT_B, "LOGIN\t%s\tpwd123" % TEST_USER)
    r3 = call(PORT_B, "REGISTER\t%s\tpwd123" % TEST_USER)
    print("  A(Deploy) 注册 %s        : %s" % (TEST_USER, r1))
    print("  B(binDebug) 登录该账号   : %s" % r2)
    print("  B(binDebug) 重复注册同名 : %s" % r3)
    ok_cross = r1.startswith("OK") and r2.startswith("OK") and r3.startswith("ERR")

    print()
    print("=== 数据落盘位置 ===")
    where = []
    for rel in ["data/users.txt", "Deploy/Server/users.txt",
                "DictionaryServer/bin/Debug/users.txt"]:
        p = ROOT / rel
        hit = TEST_USER in p.read_text(encoding="utf-8", errors="replace")
        where.append(hit)
        print("  %-48s 含测试账号: %s" % (rel, hit))
    ok_single = (where[0] and not where[1] and not where[2])

    print()
    print("结果: 跨进程共享=%s, 仅写入统一目录=%s" % (ok_cross, ok_single))
    print("VERDICT:", "PASS" if (ok_cross and ok_single) else "FAIL")
finally:
    for p in procs:
        try:
            p.terminate()
            p.wait(timeout=6)
        except Exception:
            pass
    for fh in logs:
        fh.close()

    # 清理测试账号，恢复三份一致
    lines = [l for l in io.open(DATA / "users.txt", encoding="utf-8").read().splitlines()
             if l.strip() and not l.startswith(TEST_USER + "\t")]
    text = "\n".join(lines) + ("\n" if lines else "")
    for rel in ["data/users.txt", "Deploy/Server/users.txt",
                "DictionaryServer/bin/Debug/users.txt"]:
        io.open(ROOT / rel, "w", encoding="utf-8", newline="\n").write(text)
    print("CLEANED: 测试账号已移除，三份 users.txt 保持一致")
