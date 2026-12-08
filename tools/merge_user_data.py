# -*- coding: utf-8 -*-
r"""
统一数据目录后的一次性数据合并。

把 Deploy\Server 与 DictionaryServer\bin\Debug 里各自独立积累的
users.txt / logs.txt / personal_dict.txt 合并到统一的 D:\CS\data\，
然后把合并结果同步回这两个目录，保证即使用旧 exe 启动也不会再分裂。

可重复执行（幂等）：按用户名 / (用户,单词) 去重。
"""
import pathlib
import io

ROOT = pathlib.Path(r"D:\CS")
UNIFIED = ROOT / "data"
SOURCES = [UNIFIED, ROOT / "Deploy" / "Server", ROOT / "DictionaryServer" / "bin" / "Debug"]

# 测试过程写入的临时账号，合并时剔除
DROP_USERS = {"TESTU"}


def read_lines(p):
    if not p.exists():
        return []
    return [l for l in io.open(p, encoding="utf-8", errors="replace").read().splitlines() if l.strip()]


def write_lines(p, lines):
    io.open(p, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + ("\n" if lines else ""))


# ---------- users.txt：按用户名去重，保留首次出现（Deploy 优先于 bin\Debug） ----------
users = {}
order = []
for src in [SOURCES[1], SOURCES[2], SOURCES[0]]:  # Deploy -> Debug -> data(兜底)
    for line in read_lines(src / "users.txt"):
        parts = line.split("\t")
        if len(parts) < 3 or not parts[0].strip():
            continue
        name = parts[0].strip()
        if name in DROP_USERS or name in users:
            continue
        users[name] = line
        order.append(name)
user_lines = [users[n] for n in order]
print("users.txt 合并后账号:", ", ".join(order))

# ---------- logs.txt：按 (用户, 单词) 合并，次数取最大值，日期取最新 ----------
logs = {}
log_order = []
for src in SOURCES:
    for line in read_lines(src / "logs.txt"):
        p = line.split("\t")
        if len(p) < 4:
            continue
        u, w = p[0].strip(), p[1].strip()
        if u in DROP_USERS or not u or not w:
            continue
        try:
            cnt = int(p[2])
        except ValueError:
            cnt = 1
        key = (u.lower(), w.lower())
        if key not in logs:
            logs[key] = {"u": u, "w": w, "count": cnt, "date": p[3]}
            log_order.append(key)
        else:
            cur = logs[key]
            cur["count"] = max(cur["count"], cnt)
            if p[3] > cur["date"]:
                cur["date"] = p[3]
log_lines = ["\t".join([logs[k]["u"], logs[k]["w"], str(logs[k]["count"]), logs[k]["date"]])
             for k in log_order]
print("logs.txt 合并后记录:", len(log_lines))

# ---------- personal_dict.txt：按 (用户, 单词) 去重 ----------
personal = {}
personal_order = []
for src in SOURCES:
    for line in read_lines(src / "personal_dict.txt"):
        p = line.split("\t")
        if len(p) < 2:
            continue
        u, w = p[0].strip(), p[1].strip()
        if u in DROP_USERS or not u or not w:
            continue
        key = (u.lower(), w.lower())
        if key not in personal:
            personal[key] = line
            personal_order.append(key)
personal_lines = [personal[k] for k in personal_order]
print("personal_dict.txt 合并后词条:", len(personal_lines))

# ---------- 写出到统一目录，并同步回两个旧目录 ----------
UNIFIED.mkdir(parents=True, exist_ok=True)
for name, lines in (("users.txt", user_lines), ("logs.txt", log_lines),
                    ("personal_dict.txt", personal_lines)):
    write_lines(UNIFIED / name, lines)
    for src in SOURCES[1:]:
        src.mkdir(parents=True, exist_ok=True)
        write_lines(src / name, lines)
    print("  已写", name, "->", UNIFIED / name, "并同步 2 处")

print("DONE: 三处用户数据已完全一致，TESTU 测试账号已清理。")
