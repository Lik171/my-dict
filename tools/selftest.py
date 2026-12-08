# -*- coding: utf-8 -*-
"""
端到端验收测试：启动服务端 -> 用 TCP 客户端模拟全部协议 -> 关闭服务端。
验证：注册、登录、公共查词、未找到、个人录入、个人查词、日志、用户隔离。
"""
import os, subprocess, socket, time, sys, shutil

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER_EXE = os.path.join(ROOT, "DictionaryServer", "bin", "Debug", "DictionaryServer.exe")
HOST, PORT = "127.0.0.1", 18888
DATA_DIR = os.path.join(ROOT, "tools", "_testdata")
if os.path.exists(DATA_DIR):
    shutil.rmtree(DATA_DIR)
os.makedirs(DATA_DIR, exist_ok=True)

def request(line):
    s = socket.create_connection((HOST, PORT), timeout=5)
    s.sendall((line + "\n").encode("utf-8"))
    data = b""
    while True:
        chunk = s.recv(4096)
        if not chunk:
            break
        data += chunk
    s.close()
    return data.decode("utf-8").strip().split("\n")

def main():
    proc = subprocess.Popen([SERVER_EXE, str(PORT), DATA_DIR],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    try:
        time.sleep(1.5)
        if proc.poll() is not None:
            print("SERVER_FAILED_TO_START")
            print(proc.stdout.read().decode("utf-8", "replace"))
            return 1

        results = []
        def check(name, cond, detail=""):
            results.append((name, cond, detail))
            print(("PASS " if cond else "FAIL ") + name + ("  " + detail if detail else ""))

        # 注册两个用户
        r = request("REGISTER\talice\tPwd123!"); check("注册 alice", r[0].startswith("OK"), r[0])
        r = request("REGISTER\tbob\tPwd456!");   check("注册 bob",   r[0].startswith("OK"), r[0])
        r = request("REGISTER\talice\txxx");     check("用户名查重",  r[0].startswith("ERR"), r[0])

        # 登录
        r = request("LOGIN\talice\tPwd123!"); check("正确密码登录", r[0].startswith("OK"), r[0])
        r = request("LOGIN\talice\twrong");   check("错误密码拒绝", r[0].startswith("ERR"), r[0])
        check("密码错误有专门提示", "密码错误" in r[0], r[0])
        r = request("LOGIN\tneverregistered\tanything")
        check("未注册用户提示", r[0].startswith("ERR") and "未注册" in r[0], r[0])

        # 公共查词
        r = request("QUERY\talice\tapple")
        check("公共词库查词", len(r) >= 1 and r[0].startswith("FOUND") and "public" in r[0], r[0][:70])

        # 未找到
        r = request("QUERY\talice\tzzzznotexist")
        check("未找到提示", r[0].startswith("NOTFOUND"), r[0])

        # 录入个人词
        r = request("ADD\talice\tzzzznotexist\t测试释义-阿尔法")
        check("录入个人词", r[0].startswith("OK"), r[0])

        # 个人查词
        r = request("QUERY\talice\tzzzznotexist")
        check("个人词库查词", len(r) >= 1 and r[0].startswith("FOUND") and "personal" in r[0], r[0][:70])

        # 用户隔离：bob 查不到 alice 的词
        r = request("QUERY\tbob\tzzzznotexist")
        check("用户数据隔离", r[0].startswith("NOTFOUND"), r[0])

        # 词库浏览：公共词库包含示例词，个人词库只包含 alice 自己的词
        r = request("LISTPUBLIC")
        words = [x for x in r if x.startswith("WORD\t")]
        check("浏览公共词库", r[0].startswith("WORDS public") and any("\tapple\t" in x for x in words) and r[-1] == "ENDLIST", r[0])
        r = request("LISTPERSONAL\talice")
        words = [x for x in r if x.startswith("WORD\t")]
        check("浏览个人词库", r[0].startswith("WORDS personal") and any("zzzznotexist" in x for x in words), r[0])
        r = request("LISTPERSONAL\tbob")
        words = [x for x in r if x.startswith("WORD\t")]
        check("个人词库按用户隔离", len(words) == 0, r[0])

        # 日志：alice 查 zzzznotexist 共 3 次，apple 1 次 -> 降序
        r = request("LOG\talice")
        entries = [x for x in r if x.startswith("ENTRY")]
        check("日志返回", r[0].startswith("LOG") and r[-1] == "ENDLOG", r[0])
        check("日志次数累计", any("zzzznotexist\t2\t" in x for x in entries), str(entries))
        check("日志按次数降序", entries[0].find("zzzznotexist") >= 0, str(entries))

        # 公共词库未被污染
        pub = open(os.path.join(DATA_DIR, "dictionary.txt"), encoding="utf-8").read()
        check("公共词库未被污染", "zzzznotexist" not in pub, "")

        # 密码非明文
        users = open(os.path.join(DATA_DIR, "users.txt"), encoding="utf-8").read()
        check("密码非明文存储", "Pwd123!" not in users and "Pwd456!" not in users, "")

        passed = sum(1 for _, c, _ in results if c)
        print("\n===== %d/%d PASSED =====" % (passed, len(results)))
        return 0 if passed == len(results) else 1
    finally:
        try:
            proc.terminate()
            proc.wait(timeout=5)
        except Exception:
            proc.kill()

if __name__ == "__main__":
    sys.exit(main())
