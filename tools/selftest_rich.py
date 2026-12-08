# -*- coding: utf-8 -*-
"""
富信息词库专项验收：使用真实的 14085 词数据目录，验证
音标 / 中文释义 / 英文释义 / 词组搭配 / 真题例句 在协议中正确返回。
"""
import os, subprocess, socket, time, sys, shutil

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER_EXE = os.path.join(ROOT, "DictionaryServer", "bin", "Debug", "DictionaryServer.exe")
HOST, PORT = "127.0.0.1", 18889
DATA_DIR = os.path.join(ROOT, "tools", "_richdata")
REAL_DICT = os.path.join(ROOT, "data", "dictionary.txt")

if os.path.exists(DATA_DIR):
    shutil.rmtree(DATA_DIR)
os.makedirs(DATA_DIR, exist_ok=True)
shutil.copy2(REAL_DICT, os.path.join(DATA_DIR, "dictionary.txt"))

def request(line):
    s = socket.create_connection((HOST, PORT), timeout=10)
    s.sendall((line + "\n").encode("utf-8"))
    data = b""
    while True:
        chunk = s.recv(65536)
        if not chunk:
            break
        data += chunk
    s.close()
    return data.decode("utf-8").strip().split("\n")

def main():
    proc = subprocess.Popen([SERVER_EXE, str(PORT), DATA_DIR],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    results = []
    def check(name, cond, detail=""):
        results.append((name, cond))
        print(("PASS " if cond else "FAIL ") + name + ("  " + detail if detail else ""))
    try:
        time.sleep(1.5)
        if proc.poll() is not None:
            print("SERVER_FAILED:", proc.stdout.read().decode("utf-8", "replace"))
            return 1

        # 1) 查四六级核心词 account —— 固定 8 字段英汉富信息
        r = request("QUERY\talice\taccount")
        parts = r[0].split("\t")
        check("查词返回 8 字段", len(parts) >= 8, "实际 %d 字段" % len(parts))
        check("命中公共词库", parts[0] == "FOUND" and parts[7] == "public", r[0][:60])
        check("音标非空", len(parts[2]) > 1, parts[2])
        check("中文释义非空", len(parts[3]) > 1, parts[3][:40])
        check("英文释义非空", len(parts[4]) > 5, parts[4][:40])
        check("词组搭配非空", "account for" in parts[5], parts[5][:50])
        check("真题例句非空", len(parts[6]) > 5, parts[6][:50])

        # 2) 查高频词 look —— 验证多条搭配
        r = request("QUERY\talice\tlook")
        p = r[0].split("\t")
        check("look 多条搭配", "look after" in p[5] and "look forward to" in p[5], p[5][:70])

        # 3) 词库浏览应含 6 字段（WORD + 单词/音标/中文/英文/搭配/例句）
        r = request("LISTPUBLIC")
        words = [x for x in r if x.startswith("WORD\t")]
        check("词库规模 14085", len(words) == 14085, "实际 %d 条" % len(words))
        acct = [x for x in words if x.startswith("WORD\taccount\t")]
        check("词库行含 7 字段", len(acct) > 0 and len(acct[0].split("\t")) >= 7,
              acct[0][:80] if acct else "未找到 account")

        # 4) 富信息个人录入：ADD 8 字段
        req = "ADD\talice\tmyword\t我的词\t/maɪwɜːd/\tenglish meaning\tmyword for test\tThis is myword. 【例句翻译】"
        r = request(req)
        check("富信息录入成功", r[0].startswith("OK"), r[0])
        r = request("QUERY\talice\tmyword")
        p = r[0].split("\t")
        check("个人词富信息回显", len(p) >= 8 and p[2] == "/maɪwɜːd/" and p[7] == "personal", r[0][:100])

        # 5) 公共词库未被个人录入污染
        pub = open(os.path.join(DATA_DIR, "dictionary.txt"), encoding="utf-8").read()
        check("公共词库未被污染", "myword" not in pub, "")

        passed = sum(1 for _, c in results if c)
        print("\n===== %d/%d PASSED =====" % (passed, len(results)))
        return 0 if passed == len(results) else 1
    finally:
        try:
            proc.terminate(); proc.wait(timeout=5)
        except Exception:
            proc.kill()

if __name__ == "__main__":
    sys.exit(main())
