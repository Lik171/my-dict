# -*- coding: utf-8 -*-
"""性能基准：用真实 14085 词词库实测查词与大列表响应耗时。

独立端口 18892 + 独立数据目录，不影响正在运行的系统。
"""
import os
import pathlib
import shutil
import socket
import subprocess
import time

ROOT = pathlib.Path(r"D:\CS")
EXE = ROOT / "DictionaryServer" / "bin" / "Debug" / "DictionaryServer.exe"
DATA = ROOT / "tools" / "_benchdata"
HOST, PORT = "127.0.0.1", 18892


def rpc(req, timeout=20):
    s = socket.create_connection((HOST, PORT), timeout=timeout)
    s.sendall((req + "\n").encode("utf-8"))
    buf = b""
    while True:
        chunk = s.recv(65536)
        if not chunk:
            break
        buf += chunk
    s.close()
    return buf.decode("utf-8", "replace").splitlines()


def wait_ready(proc, seconds=15):
    end = time.time() + seconds
    while time.time() < end:
        try:
            s = socket.create_connection((HOST, PORT), timeout=1)
            s.close()
            return True
        except OSError:
            if proc.poll() is not None:
                return False
            time.sleep(0.1)
    return False


def main():
    if not EXE.exists():
        raise SystemExit("服务端 exe 不存在，请先编译")

    if DATA.exists():
        shutil.rmtree(DATA)
    DATA.mkdir(parents=True)
    shutil.copy2(ROOT / "data" / "dictionary.txt", DATA / "dictionary.txt")
    for name in ("users.txt", "personal_dict.txt", "logs.txt"):
        (DATA / name).write_bytes(b"")

    proc = subprocess.Popen(
        [str(EXE), str(PORT), str(DATA)],
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )
    try:
        if not wait_ready(proc):
            raise SystemExit("服务端未就绪")
        rpc("PING")  # 预热

        # 从真实词库取 100 个词做连续查词
        words = []
        with open(DATA / "dictionary.txt", encoding="utf-8") as f:
            for line in f:
                w = line.split("\t")[0]
                if w:
                    words.append(w)
                if len(words) >= 100:
                    break

        t0 = time.perf_counter()
        for w in words:
            rpc("QUERY\tbench\t" + w)
        t1 = time.perf_counter()

        t2 = time.perf_counter()
        lines = rpc("LISTPUBLIC")
        t3 = time.perf_counter()

        n_query = t1 - t0
        n_list = t3 - t2
        n_rows = sum(1 for l in lines if l.startswith("WORD\t"))
        n_bytes = sum(len(l.encode("utf-8")) + 1 for l in lines)

        print("=== 性能基准（真实 14085 词库，本地回环 TCP）===")
        print("连续查词    : %d 次，总耗时 %.3f s，平均 %.2f ms/次" %
              (len(words), n_query, n_query * 1000 / len(words)))
        print("LISTPUBLIC  : %d 行 / %.2f MB，总耗时 %.3f s" %
              (n_rows, n_bytes / 1024 / 1024, n_list))
        print("索引预热    : 服务端启动时一次性载入内存，之后查询为 O(1)")

        print("优化点      : ① 原实现每次查词都要从磁盘读 4MB 词库并线性扫描 14085 行；")
        print("             现改为启动时载入内存索引，查询 O(1)。")
        print("             ② 原实现 LISTPUBLIC 用 AutoFlush 逐行写，触发 14085 次 socket 写；")
        print("             现改为缓冲写出 + 单次 Flush，故 3.97MB 仅需 %.3f s。" % n_list)
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()
        time.sleep(0.3)
        if DATA.exists():
            shutil.rmtree(DATA, ignore_errors=True)


if __name__ == "__main__":
    main()
