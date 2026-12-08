# -*- coding: utf-8 -*-
"""端到端验收：真实用 cmd.exe 执行 Deploy\\start.bat，检查编码解析与整条启动链路。

检查项：
1. cmd 解析无「不是内部或外部命令」乱码报错；
2. 中文提示正常显示、三步流程完整；
3. 服务端监听 8888，QUERY 返回固定 8 字段英汉富信息；
4. 客户端进程已启动。

运行前请确保 8888 端口空闲。
"""
import os
import socket
import subprocess
import tempfile
import time

BAT = r"D:\CS\Deploy\start.bat"
HOST, PORT = "127.0.0.1", 8888

# 验证过程会往日志写入查询记录，退出时还原，避免污染交付包中的演示数据
import atexit
LOGS = r"D:\CS\Deploy\Server\logs.txt"
LOG_BACKUP = open(LOGS, "rb").read() if os.path.exists(LOGS) else None
if LOG_BACKUP is not None:
    atexit.register(lambda: open(LOGS, "wb").write(LOG_BACKUP))

print("=== 执行 start.bat（stdin 置 EOF，pause 自动跳过）===", flush=True)
# 注意：不能用 PIPE。start 启动的 GUI 子进程会继承 stdout 句柄，
# 导致父进程等待管道 EOF 而永久阻塞。改为重定向到普通文件，只 wait cmd 进程本身。
try:
    log_path = os.path.join(tempfile.gettempdir(), "pd_startup_check.log")
    # 沙箱环境的 PATH 可能不含 System32，这里补齐以模拟用户双击时的真实桌面环境
    env = os.environ.copy()
    env["PATH"] = r"C:\Windows\System32;C:\Windows;" + env.get("PATH", "")
    with open(log_path, "wb") as log:
        p = subprocess.Popen(
            ["cmd.exe", "/c", BAT],
            stdin=subprocess.DEVNULL,
            stdout=log,
            stderr=subprocess.STDOUT,
            env=env,
        )
        try:
            rc = p.wait(timeout=40)
        except subprocess.TimeoutExpired:
            p.kill()
            rc = -1
    out = open(log_path, "rb").read().decode("gbk", "replace")
except Exception as e:
    raise SystemExit("FAIL: %s: %s" % (type(e).__name__, e))
print(out, flush=True)
print("cmd RETURNCODE =", rc, flush=True)

fails = []
if "不是内部或外部命令" in out:
    fails.append("仍存在乱码命令报错")
if "轻量级个人词典" not in out:
    fails.append("中文提示未正常显示")
for tag in ("[1/3]", "[2/3]", "[3/3]", "已启动"):
    if tag not in out:
        fails.append("缺少流程标记 " + tag)

print("\n=== TCP 协议验证 ===")
time.sleep(1.0)
try:
    s = socket.create_connection((HOST, PORT), timeout=6)
    s.sendall(b"QUERY\tdemo\taccount\n")
    buf = b""
    while True:
        chunk = s.recv(65536)
        if not chunk:
            break
        buf += chunk
    s.close()
    parts = buf.decode("utf-8").strip().split("\t")
    print("字段数 =", len(parts))
    if parts:
        labels = ["响应", "单词", "音标", "中文释义", "英文释义", "词组搭配", "真题例句", "来源"]
        for i, p in enumerate(parts):
            print("  %-8s : %s" % (labels[i] if i < len(labels) else i, p[:90]))
    if len(parts) != 8 or parts[0] != "FOUND":
        fails.append("FOUND 响应不是固定 8 字段的英汉富信息格式")
    elif not parts[2] or not parts[3] or not parts[4]:
        fails.append("音标 / 中文释义 / 英文释义为空")
    elif "account for" not in parts[5]:
        fails.append("词组搭配未返回 account for")
except Exception as e:
    fails.append("TCP 验证失败: %s: %s" % (type(e).__name__, e))

print("\n=== 结果 ===")
if fails:
    for f in fails:
        print("  FAIL:", f)
    raise SystemExit(1)
print("  ALL PASS - 启动脚本解析正常，中文显示正常，服务端与富信息协议正常")
