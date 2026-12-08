# -*- coding: utf-8 -*-
"""
社区共建一期 MVP 回归测试：
  1. REPOINFO 在占位地址下返回 configured=0（不发网络请求）
  2. CHECKUPDATE 在占位地址下返回 unconfigured
  3. 配置本地 HTTP 服务器模拟 GitHub raw：
     - 版本相同 -> current
     - 版本更新 + 合法词库 -> updated，且 dictionary.txt 真的被替换、索引生效
     - 版本更新 + 非法词库（列数不足） -> invalid，本地词库不变
  4. 网络不可达 -> offline，不影响查词
"""
import io
import os
import sys
import socket
import tempfile
import shutil
import subprocess
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXE = os.path.join(ROOT, "Deploy", "Server", "DictionaryServer.exe")

results = []


def check(name, cond, detail=""):
    results.append((name, bool(cond), detail))
    print(("PASS " if cond else "FAIL ") + name + (("  | " + str(detail)[:90]) if detail else ""))


class RawHandler(BaseHTTPRequestHandler):
    version = "2026.12.08.1"
    dictionary = ""

    def do_GET(self):
        if self.path.endswith("/version.txt"):
            body = self.version.encode("utf-8")
        elif self.path.endswith("/dictionary.txt"):
            body = self.dictionary.encode("utf-8")
        else:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", "text/plain; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *args):
        pass


def free_port():
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    p = s.getsockname()[1]
    s.close()
    return p


def start_server(exe, port, data_dir, env=None):
    e = os.environ.copy()
    if env:
        e.update(env)
    p = subprocess.Popen([exe, str(port), data_dir], stdout=subprocess.DEVNULL,
                         stderr=subprocess.DEVNULL, env=e)
    deadline = time.time() + 5
    while time.time() < deadline:
        try:
            s = socket.create_connection(("127.0.0.1", port), timeout=0.5)
            s.close()
            return p
        except Exception:
            time.sleep(0.1)
    raise RuntimeError("server did not start")


def ask(port, req):
    s = socket.create_connection(("127.0.0.1", port), timeout=8)
    s.sendall((req + "\n").encode("utf-8"))
    buf = b""
    while True:
        c = s.recv(65536)
        if not c:
            break
        buf += c
    s.close()
    return buf.decode("utf-8", "replace").strip().split("\n")


def update_fields(line):
    p = line.split("\t")
    return (p[1], p[2], p[3], p[4]) if len(p) >= 5 else ("", "", "", "")


def main():
    tmp = tempfile.mkdtemp(prefix="pdcommunity_")
    data = os.path.join(tmp, "data")
    os.makedirs(data)
    for n in ["dictionary.txt", "users.txt", "personal_dict.txt", "logs.txt", "version.txt"]:
        shutil.copy2(os.path.join(ROOT, "data", n), os.path.join(data, n))
    baseline = io.open(os.path.join(data, "dictionary.txt"), encoding="utf-8").read()

    try:
        # ---- 1. 占位地址 ----
        env_clear = os.environ.copy()
        env_clear.pop("DICT_REPO_RAW", None)
        env_clear.pop("DICT_REPO_ISSUES", None)
        port = 18961
        p = start_server(EXE, port, data, env_clear)
        try:
            r = ask(port, "REPOINFO")
            check("REPOINFO 占位时 configured=0", r[0].startswith("REPOINFO\t0"), r[0])
            r = ask(port, "CHECKUPDATE")
            st = update_fields(r[0])[0]
            check("CHECKUPDATE 占位时 unconfigured", st == "unconfigured", r[0])
            r = ask(port, "QUERY\tdemo\tapple")
            check("占位时查词不受影响", r[0].startswith("FOUND"), r[0][:60])
        finally:
            p.terminate()
            p.wait(timeout=5)

        # ---- 2. 本地 raw 服务 ----
        http_port = free_port()
        RawHandler.version = "2026.12.08.1"
        RawHandler.dictionary = baseline
        httpd = ThreadingHTTPServer(("127.0.0.1", http_port), RawHandler)
        th = threading.Thread(target=httpd.serve_forever, daemon=True)
        th.start()

        env_local = {
            "DICT_REPO_RAW": "http://127.0.0.1:%d/repo" % http_port,
            "DICT_REPO_ISSUES": "http://127.0.0.1:%d/issues/new" % http_port,
        }
        port = 18960
        p = start_server(EXE, port, data, env_local)
        try:
            r = ask(port, "REPOINFO")
            check("REPOINFO 配置后 configured=1", r[0].startswith("REPOINFO\t1"), r[0])
            r = ask(port, "CHECKUPDATE")
            check("版本相同返回 current", update_fields(r[0])[0] == "current", r[0])

            # 版本更新 + 合法词库
            new_line = "quokka\tˈkwɒkə\tn. 短尾矮袋鼠\tn. a small marsupial\t-\t-"
            RawHandler.version = "2026.12.09.1"
            RawHandler.dictionary = baseline + "\n" + new_line
            r = ask(port, "CHECKUPDATE")
            st, lv, rv, msg = update_fields(r[0])
            check("发现新版本返回 updated", st == "updated", r[0])
            check("版本号已推进", rv == "2026.12.09.1", lv + " -> " + rv)
            disk = io.open(os.path.join(data, "dictionary.txt"), encoding="utf-8").read()
            check("词库文件真的被替换", "quokka" in disk, len(disk))
            r = ask(port, "QUERY\tdemo\tquokka")
            check("替换后索引自动重建", r[0].startswith("FOUND"), r[0][:70])
            ver = io.open(os.path.join(data, "version.txt"), encoding="utf-8").read().strip()
            check("本地版本文件已更新", ver == "2026.12.09.1", ver)

            # 版本更新 + 非法词库
            RawHandler.version = "2026.12.10.1"
            RawHandler.dictionary = "bad\tline\n"
            r = ask(port, "CHECKUPDATE")
            check("非法词库返回 invalid", update_fields(r[0])[0] == "invalid", r[0])
            disk2 = io.open(os.path.join(data, "dictionary.txt"), encoding="utf-8").read()
            check("非法词库未污染本地文件", "quokka" in disk2 and "bad\tline" not in disk2, len(disk2))
            ver2 = io.open(os.path.join(data, "version.txt"), encoding="utf-8").read().strip()
            check("非法词库未推进版本号", ver2 == "2026.12.09.1", ver2)
        finally:
            p.terminate()
            p.wait(timeout=5)
            httpd.shutdown()

        # ---- 3. 网络不可达 ----
        env_bad = {"DICT_REPO_RAW": "http://127.0.0.1:18949/repo",
                   "DICT_REPO_ISSUES": "http://127.0.0.1:18949/issues/new"}
        port = 18959
        p = start_server(EXE, port, data, env_bad)
        try:
            r = ask(port, "CHECKUPDATE")
            check("网络不可达返回 offline", update_fields(r[0])[0] == "offline", r[0])
            r = ask(port, "QUERY\tdemo\tapple")
            check("离线降级后查词仍正常", r[0].startswith("FOUND"), r[0][:60])
        finally:
            p.terminate()
            p.wait(timeout=5)

    finally:
        shutil.rmtree(tmp, ignore_errors=True)

    passed = sum(1 for _, ok, _ in results if ok)
    print("\n===== %d/%d PASSED =====" % (passed, len(results)))
    return 0 if passed == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
