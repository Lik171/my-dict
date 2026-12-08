# -*- coding: utf-8 -*-
"""
个人特色功能端到端测试：
备考词单（EXAMINFO / EXAMLIST）与学习打卡日期（STUDYDATES）。
用法：python tools/selftest_personal.py
"""
import os, subprocess, socket, time, shutil, datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER_EXE = os.path.join(ROOT, "DictionaryServer", "bin", "Debug", "DictionaryServer.exe")
HOST, PORT = "127.0.0.1", 18893
DATA_DIR = os.path.join(ROOT, "tools", "_personal_testdata")
if os.path.exists(DATA_DIR):
    shutil.rmtree(DATA_DIR)
os.makedirs(DATA_DIR, exist_ok=True)
shutil.copy2(os.path.join(ROOT, "data", "exam_index.txt"),
             os.path.join(DATA_DIR, "exam_index.txt"))


def request(line):
    s = socket.create_connection((HOST, PORT), timeout=5)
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

        # 1. 热门词的备考信息
        r = request("EXAMINFO\tthe")
        parts = r[0].split("\t") if r else []
        check("EXAMINFO 热门词", len(parts) >= 6 and parts[0] == "EXAM", r[0][:100])
        check("热门词带四级标签", len(parts) > 2 and "四级" in parts[2], str(parts[2:4]))
        check("热门词带真题标签", len(parts) > 2 and "真题" in parts[2], str(parts[2:4]))
        check("热门词带 CEFR", len(parts) > 3 and parts[3] == "A1", str(parts[3]))

        # 2. 六级词与不存在词
        r = request("EXAMINFO\tappropriate")
        parts = r[0].split("\t") if r else []
        check("六级词标签", len(parts) > 2 and "六级" in parts[2], str(parts[2:4]))
        r = request("EXAMINFO\tzzzznotfoundword")
        check("不存在的词返回 NOEXAM", r[0] == "NOEXAM", r[0])

        # 3. 词单分类（过滤虚词，附中文释义与真题例句）
        r = request("EXAMLIST\tall")
        words = [x.split("\t") for x in r if x.startswith("EXAMWORD\t")]
        check("EXAMLIST 全部词单", r[0].startswith("EXAMLIST") and r[-1] == "ENDEXAM" and len(words) == 500, r[0])
        check("词单已过滤 the/a/to 虚词", all(w[1].lower() not in ("the", "a", "to", "and", "of") for w in words), str([w[1] for w in words[:5]]))
        check("词单行含中文释义与例句字段", all(len(w) >= 6 for w in words), str(words[0][:4]))

        r = request("EXAMLIST\t六级")
        words6 = [x.split("\t") for x in r if x.startswith("EXAMWORD\t")]
        check("六级词单数量", len(words6) > 100 and len(words6) <= 500, str(len(words6)))
        check("六级词单标签正确", all("六级" in w[2] for w in words6), str(words6[0][:3]))

        r = request("EXAMLIST\t考研")
        wordsk = [x.split("\t") for x in r if x.startswith("EXAMWORD\t")]
        check("考研词单标签正确", len(wordsk) > 0 and all("考研" in w[2] for w in wordsk), str(len(wordsk)))

        # 4. 打卡日期：新用户无记录
        request("REGISTER\tgoal_user\tPwd123!")
        r = request("STUDYDATES\tgoal_user")
        check("新用户无打卡日期", r == ["ENDDATES"], str(r))

        # 5. 查词后产生今日打卡
        request("QUERY\tgoal_user\tthe")
        r = request("STUDYDATES\tgoal_user")
        today = datetime.date.today().isoformat()
        check("查词后生成今日打卡", len(r) == 2 and r[0] == "DAY\t" + today, str(r))

        # 6. 用户隔离
        request("REGISTER\tother_goal\tPwd456!")
        r = request("STUDYDATES\tother_goal")
        check("打卡日期用户隔离", r == ["ENDDATES"], str(r))

        # 7. 参数校验
        r = request("EXAMINFO")
        check("EXAMINFO 缺参提示", r[0].startswith("ERR"), r[0])
        r = request("STUDYDATES")
        check("STUDYDATES 缺参提示", r[0].startswith("ERR"), r[0])

        passed = sum(1 for _, ok, _ in results if ok)
        print("\nRESULT: %d/%d passed" % (passed, len(results)))
        return 0 if passed == len(results) else 1
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except Exception:
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
