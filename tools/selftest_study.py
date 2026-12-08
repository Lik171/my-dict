# -*- coding: utf-8 -*-
"""
学习增强功能端到端测试：
生词本列表、复习打分（答对升级/答错重置）、用户隔离、统计汇总、四文件备份。
用法：python tools/selftest_study.py
"""
import os, subprocess, socket, time, sys, shutil, datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER_EXE = os.path.join(ROOT, "DictionaryServer", "bin", "Debug", "DictionaryServer.exe")
HOST, PORT = "127.0.0.1", 18889
DATA_DIR = os.path.join(ROOT, "tools", "_study_testdata")
if os.path.exists(DATA_DIR):
    shutil.rmtree(DATA_DIR)
os.makedirs(DATA_DIR, exist_ok=True)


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

        request("REGISTER\tstudy_user\tPwd123!")
        request("REGISTER\tother_user\tPwd456!")

        # 加 4 个词，保证测验所需的最小数量
        for word, cn in [("alpha", "阿尔法"), ("beta", "贝塔"),
                         ("gamma", "伽马"), ("delta", "德尔塔")]:
            r = request(f"ADD\tstudy_user\t{word}\t{cn}\t/{word}/\tEN {word}\t-\t-")
            check(f"加入生词本 {word}", r[0].startswith("OK"), r[0])

        r = request("STUDYLIST\tstudy_user")
        cards = [x.split("\t") for x in r if x.startswith("CARD\t")]
        check("生词本列表", r[0].startswith("STUDY") and r[-1] == "ENDSTUDY" and len(cards) == 4, r[0])
        check("生词本字段完整", len(cards[0]) >= 9 and cards[0][4] == "0", str(cards[0]))

        r = request("STUDYLIST\tother_user")
        check("生词本用户隔离", len([x for x in r if x.startswith("CARD\t")]) == 0, r[0])

        # 答对 alpha：box 0 -> 1，mastery 0 -> 1，正确数 +1
        r = request("STUDYREVIEW\tstudy_user\talpha\t1")
        check("复习答对", r[0].startswith("OK"), r[0])
        r = request("STUDYLIST\tstudy_user")
        cards = {x.split("\t")[1]: x.split("\t") for x in r if x.startswith("CARD\t")}
        check("答对升级复习盒", cards["alpha"][4] == "1", str(cards["alpha"]))
        check("答对提升掌握度", cards["alpha"][6] == "1", str(cards["alpha"]))
        check("答对累计正确数", cards["alpha"][7] == "1", str(cards["alpha"]))
        due = datetime.datetime.strptime(cards["alpha"][5], "%Y-%m-%d").date()
        expect = datetime.date.today() + datetime.timedelta(days=2)
        check("答对到期日顺延", due == expect, f"{due} vs {expect}")

        # 答错 beta：box 归 0，mastery 保持 0，错误数 +1，明天到期
        r = request("STUDYREVIEW\tstudy_user\tbeta\t0")
        check("复习答错", r[0].startswith("OK"), r[0])
        r = request("STUDYLIST\tstudy_user")
        cards = {x.split("\t")[1]: x.split("\t") for x in r if x.startswith("CARD\t")}
        check("答错重置复习盒", cards["beta"][4] == "0", str(cards["beta"]))
        check("答错累计错误数", cards["beta"][8] == "1", str(cards["beta"]))
        due = datetime.datetime.strptime(cards["beta"][5], "%Y-%m-%d").date()
        expect = datetime.date.today() + datetime.timedelta(days=1)
        check("答错明天再复习", due == expect, f"{due} vs {expect}")

        # 统计
        request("QUERY\tstudy_user\talpha")
        request("QUERY\tstudy_user\talpha")
        r = request("STATS\tstudy_user")
        stat = r[0].split("\t")
        check("统计汇总行", stat[0] == "STATS" and r[-1] == "ENDSTATS", r[0])
        check("累计查询次数", stat[1] == "2", str(stat))
        check("独立词数", stat[2] == "1", str(stat))
        check("生词本数量", stat[3] == "4", str(stat))
        check("今日查询次数", stat[4] == "2", str(stat))
        tops = [x for x in r if x.startswith("TOP\t")]
        check("高频词榜", len(tops) == 1 and "alpha" in tops[0], str(tops))

        # 备份四文件
        r = request("BACKUP")
        files = [x.split("\t")[1] for x in r if x.startswith("FILE\t")]
        check("备份四个数据文件", r[-1] == "ENDBACKUP" and len(files) == 4, str(files))
        check("备份文件名正确",
              set(files) == {"users.txt", "dictionary.txt", "personal_dict.txt", "logs.txt"}, str(files))

        # 数据文件落盘格式
        raw = open(os.path.join(DATA_DIR, "personal_dict.txt"), encoding="utf-8").read()
        check("复习字段写入个人文件", "alpha" in raw and "\t1\t" in raw, "")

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
