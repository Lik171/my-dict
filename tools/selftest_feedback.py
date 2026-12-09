"""站内反馈 + 账号自愈的端到端验证。

用独立端口和临时数据目录启动服务端，避免碰真实的 data\\：
1. 发一条 FEEDBACK，检查 data\\feedback.txt 是否落盘、格式是否可读；
2. 模拟 users.txt 被旧副本覆盖，重启服务端，检查 .bak 是否把账号补回来。
"""

import base64
import os
import shutil
import socket
import subprocess
import sys
import tempfile
import time

SERVER_EXE = r"D:\CS\DictionaryServer\bin\Debug\DictionaryServer.exe"
PORT = 8877


def send(port, line, timeout=5.0):
    s = socket.create_connection(("127.0.0.1", port), timeout=timeout)
    try:
        s.sendall((line + "\n").encode("utf-8"))
        chunks = []
        s.settimeout(1.0)
        while True:
            try:
                b = s.recv(4096)
            except socket.timeout:
                break
            if not b:
                break
            chunks.append(b)
        return b"".join(chunks).decode("utf-8", "replace")
    finally:
        s.close()


def wait_port(port, seconds=12):
    end = time.time() + seconds
    while time.time() < end:
        try:
            socket.create_connection(("127.0.0.1", port), timeout=0.5).close()
            return True
        except OSError:
            time.sleep(0.2)
    return False


def start_server(data_dir):
    proc = subprocess.Popen([SERVER_EXE, str(PORT), data_dir],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            cwd=os.path.dirname(SERVER_EXE))
    if not wait_port(PORT):
        proc.kill()
        raise RuntimeError("服务端没起来")
    return proc


def main():
    tmp = tempfile.mkdtemp(prefix="dict_feedback_")
    data = os.path.join(tmp, "data")
    os.makedirs(data)
    shutil.copy(r"D:\CS\data\dictionary.txt", os.path.join(data, "dictionary.txt"))

    demo_line = "demo\ta1b2c3d4e5f60718293a4b5c6d7e8f90\t457a2ff654a76ac5a19ce5a4e04e5c54ad717e94712db4dc28d54c03d13c452b"
    user_line = "顶顶顶\tdeadbeefdeadbeefdeadbeefdeadbeef\t" + "0" * 64
    with open(os.path.join(data, "users.txt"), "w", encoding="utf-8") as f:
        f.write(demo_line + "\n" + user_line + "\n")

    proc = start_server(data)
    ok = True
    try:
        # ---- 用例 1：注册后自动生成 .bak ----
        r = send(PORT, "REGISTER\t测试甲\t123456")
        bak = os.path.join(data, "users.txt.bak")
        print("[1] REGISTER ->", r.strip())
        print("    users.txt.bak 存在:", os.path.exists(bak))
        ok = ok and r.startswith("OK") and os.path.exists(bak)

        # ---- 用例 2：站内反馈落盘 ----
        body = "第一次用就发现「顶顶顶」账号怎么都登不上。\n第二行用来验证换行会不会被压平。"
        b64 = base64.b64encode(body.encode("utf-8")).decode("ascii")
        req = "\t".join(["FEEDBACK", "顶顶顶", "使用问题", "登录提示用户不存在", b64, "abc@qq.com"])
        r = send(PORT, req)
        print("[2] FEEDBACK ->", r.strip())
        fb_path = os.path.join(data, "feedback.txt")
        fb = open(fb_path, encoding="utf-8").read() if os.path.exists(fb_path) else ""
        print("    feedback.txt 片段:", fb.replace("\n", " / ")[:150])
        ok = ok and r.startswith("OK") and "登录提示用户不存在" in fb and "abc@qq.com" in fb

        # ---- 用例 3：空正文要被拒绝 ----
        r = send(PORT, "\t".join(["FEEDBACK", "x", "其他", "空内容", "", ""]))
        print("[3] 空正文 ->", r.strip())
        ok = ok and r.startswith("ERR")

        proc.terminate()
        proc.wait(timeout=10)

        # ---- 用例 4：users.txt 被旧副本覆盖后，重启应自动补回 ----
        with open(os.path.join(data, "users.txt"), "w", encoding="utf-8") as f:
            f.write(demo_line + "\n")
        proc = start_server(data)
        r = send(PORT, "LOGIN\t测试甲\t123456")
        print("[4] 覆盖后再登录 ->", r.strip())
        ok = ok and r.startswith("OK")
        r2 = send(PORT, "LOGIN\t顶顶顶\twhatever")
        print("    原账号是否找回 ->", r2.strip())
        ok = ok and ("密码错误" in r2)  # 账号存在但密码不对 = 找回了
    finally:
        try:
            proc.terminate()
            proc.wait(timeout=10)
        except Exception:
            pass
        shutil.rmtree(tmp, ignore_errors=True)

    print("\n=== 结果:", "ALL PASS" if ok else "FAIL", "===")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
