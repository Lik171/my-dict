# -*- coding: utf-8 -*-
r"""
英汉互译专项测试（独立端口 + 独立数据目录，不污染交付数据）。

覆盖：
  1. FOUND / WORD 固定为纯英汉字段，不带扩展语言包
  2. 中文释义反查英文词头（汉译英）
  3. 不再支持非英汉语种反查
  4. mode=word / meaning 的定向查询
  5. LOG 的 ENTRY 附带音标与释义速览
  6. 用户隔离、公共库不被污染
  7. 静态证据：协议与界面均为纯英汉
"""
import pathlib
import shutil
import subprocess
import socket
import time
import io

ROOT = pathlib.Path(r"D:\CS")
EXE = ROOT / "DictionaryServer" / "bin" / "Debug" / "DictionaryServer.exe"
DATA = ROOT / "tools" / "_reversedata"
PORT = 18921

results = []


def check(name, cond, detail=""):
    results.append((name, bool(cond), detail))
    print(("PASS " if cond else "FAIL ") + name + ("  " + str(detail)[:110] if detail else ""))


def call(req):
    s = socket.create_connection(("127.0.0.1", PORT), timeout=12)
    s.sendall((req + "\n").encode("utf-8"))
    buf = b""
    while True:
        c = s.recv(65536)
        if not c:
            break
        buf += c
    s.close()
    return buf.decode("utf-8", "replace").strip().split("\n")


def main():
    if DATA.exists():
        shutil.rmtree(DATA)
    DATA.mkdir(parents=True)
    shutil.copy2(ROOT / "data" / "dictionary.txt", DATA / "dictionary.txt")
    for n in ("users.txt", "personal_dict.txt", "logs.txt"):
        (DATA / n).write_bytes(b"")

    proc = subprocess.Popen([str(EXE), str(PORT), str(DATA)],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    time.sleep(1.8)
    try:
        # ---- 1. 纯英汉协议字段 ----
        r = call("QUERY\talice\tapple")
        p = r[0].split("\t")
        check("FOUND 固定 8 字段", len(p) == 8, "%d 字段" % len(p))
        check("FOUND 字段顺序正确",
              p[0] == "FOUND" and p[1] == "apple" and p[3] and p[4] and p[7] == "public",
              p[:8])
        check("FOUND 无扩展语言包", len(p) == 8 and "=" not in p[-1], p[-1][:60])

        r = call("LANGS")
        check("LANGS 命令已移除", r[0].startswith("ERR"), r[0][:60])

        wl = call("LISTPUBLIC")
        apple_lines = [l for l in wl if l.startswith("WORD\tapple\t")]
        check("词库含 apple 行", len(apple_lines) == 1,
              apple_lines[0][:60] if apple_lines else "none")
        if apple_lines:
            wp = apple_lines[0].split("\t")
            check("WORD 固定 7 字段", len(wp) == 7, "%d 字段" % len(wp))

        # ---- 2. 汉译英反查 ----
        r = call("QUERY\talice\t苹果")
        head = r[0].split("\t")[0]
        cand_words = [l.split("\t")[1] for l in r if l.startswith("CAND\t")]
        check("中文「苹果」触发反查", head in ("MATCHES", "FOUND"), head)
        check("候选含 apple",
              "apple" in cand_words or (head == "FOUND" and "apple" in r[0]),
              cand_words[:6])
        cand_lines = [l for l in r if l.startswith("CAND\t")]
        if cand_lines:
            cp = cand_lines[0].split("\t")
            check("CAND 附带完整字段", len(cp) >= 5, "%d 字段" % len(cp))
            check("CAND 首条含中文释义", len(cp) > 4 and "苹果" in cp[4],
                  cp[4][:40] if len(cp) > 4 else "none")

        r = call("QUERY\talice\t放弃")
        cand_words = [l.split("\t")[1] for l in r if l.startswith("CAND\t")]
        check("中文「放弃」候选含 abandon", "abandon" in cand_words, cand_words[:8])

        # ---- 3. 非英汉语种不再反查 ----
        r = call("QUERY\talice\tりんご")
        check("日语释义不再反查", r[0].startswith("NOTFOUND"), r[0][:70])
        r = call("QUERY\talice\tpomme")
        cand = [l.split("\t")[1] for l in r if l.startswith("CAND\t")]
        check("pomme 不再命中 apple 的法语释义",
              "apple" not in cand and not r[0].startswith("FOUND\tapple"), cand[:6])

        # ---- 4. 定向模式 ----
        r = call("QUERY\talice\t苹果\tword")
        check("mode=word 不做反查", r[0].startswith("NOTFOUND"), r[0])
        r = call("QUERY\talice\t苹果\tmeaning")
        head = r[0].split("\t")[0]
        check("mode=meaning 只走反查", head in ("MATCHES", "FOUND"), r[0][:60])

        # ---- 5. 日志附带信息 ----
        r = call("LOG\talice")
        entries = [l for l in r if l.startswith("ENTRY\t")]
        check("LOG 有 ENTRY 行", len(entries) > 0, "%d 条" % len(entries))
        apple_log = [l for l in entries if l.startswith("ENTRY\tapple\t")]
        check("日志含 apple 记录", len(apple_log) >= 1, apple_log[:1])
        if apple_log:
            ep = apple_log[0].split("\t")
            check("ENTRY 固定 6 字段", len(ep) == 6, "%d 字段" % len(ep))
            check("ENTRY 带音标", len(ep) > 4 and len(ep[4]) > 0,
                  ep[4] if len(ep) > 4 else "")
            check("ENTRY 带释义速览", len(ep) > 5 and len(ep[5]) > 0,
                  ep[5][:40] if len(ep) > 5 else "")

        cn_log = [l for l in entries if l.startswith("ENTRY\t苹果\t")]
        check("日志含中文（汉译英）记录", len(cn_log) >= 1, cn_log[:1])
        if cn_log:
            cp = cn_log[0].split("\t")
            check("汉译英日志带命中英文词", len(cp) > 5 and cp[5].startswith("→ "),
                  cp[5][:50] if len(cp) > 5 else "none")

        # ---- 6. 个人生词（英汉字段） ----
        call("ADD\tbob\tnewword\t新词\t/nu/\tnew word\t词组\t例句")
        r = call("QUERY\tbob\tnewword")
        np = r[0].split("\t")
        check("个人生词回显 8 字段", len(np) == 8, "%d 字段" % len(np))
        check("个人生词中英字段正确",
              len(np) > 4 and np[3] == "新词" and np[4] == "new word", np[:8])

        call("ADD\tbob\tsecretword\t密语\t/mi/\tsecret\t\t")
        r = call("QUERY\talice\tsecretword")
        check("用户隔离仍有效", r[0].startswith("NOTFOUND"), r[0])
        check("公共库未被污染",
              "secretword" not in (DATA / "dictionary.txt").read_text(encoding="utf-8"))

        # ---- 7. 静态证据：纯英汉 ----
        dic = (ROOT / "data" / "dictionary.txt").read_text(encoding="utf-8")
        fm = io.open(ROOT / "DictionaryClient" / "frmMain.vb", encoding="utf-8-sig").read()
        rh = io.open(ROOT / "DictionaryServer" / "RequestHandler.vb", encoding="utf-8-sig").read()
        check("数据文件无 #LANGS 声明", not dic.startswith("#LANGS"))
        check("数据文件无日文释义", "りんご" not in dic)
        check("客户端无固定语言清单代码", "_languages" not in fm and "LANGS" not in fm)
        check("服务端无 LANGS 命令", 'Case "LANGS"' not in rh)
        check("客户端保留汉译英反查", "ShowCandidates" in fm and "MATCHES" in fm)

        passed = sum(1 for _, ok, _ in results if ok)
        print("\n===== %d/%d PASSED =====" % (passed, len(results)))
        return 0 if passed == len(results) else 1
    finally:
        proc.terminate()
        proc.wait(timeout=8)
        shutil.rmtree(DATA, ignore_errors=True)
        print("CLEANED: 临时数据目录已移除")


if __name__ == "__main__":
    raise SystemExit(main())
