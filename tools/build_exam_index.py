# -*- coding: utf-8 -*-
"""
从 cet_full_list.json 生成备考索引 exam_index.txt（程序只读资源，非用户数据文件）。

输出格式（TAB 分隔，6 列）：
  word \t tags \t cefr \t source \t exampleEn \t exampleZh

tags 逗号分隔，取值：四级 / 六级 / 考研 / 真题 / 核心 / 高频
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "tools", "data", "cet_full_list.json")
OUT = os.path.join(ROOT, "data", "exam_index.txt")


def build():
    with open(SRC, "r", encoding="utf-8") as f:
        rows = json.load(f)["四六级词汇词频排序表"]

    lines = []
    for r in rows:
        word = (r.get("单词") or "").strip()
        if not word:
            continue

        tags = []
        if r.get("六级") == "★":
            tags.append("六级")
        else:
            tags.append("四级")
        if r.get("学术词汇") or r.get("CEFR等级") == "B2":
            tags.append("考研")
        src = (r.get("例句来源") or "").strip()
        if "真题" in src:
            tags.append("真题")
        try:
            score = float(r.get("综合得分") or 0)
        except (TypeError, ValueError):
            score = 0
        if score >= 60:
            tags.append("核心")
        try:
            freq = int(r.get("词频") or 0)
        except (TypeError, ValueError):
            freq = 0
        if freq >= 800:
            tags.append("高频")

        en = (r.get("例句") or "").replace("\t", " ").replace("\r", " ").replace("\n", " ").strip()
        zh = (r.get("例句翻译") or "").replace("\t", " ").replace("\r", " ").replace("\n", " ").strip()
        cefr = (r.get("CEFR等级") or "").strip()
        src = src.replace("\t", " ").replace("\r", " ").replace("\n", " ").strip()

        lines.append("\t".join([word, ",".join(tags), cefr, src, en or "-", zh or "-"]))

    with open(OUT, "w", encoding="utf-8", newline="") as f:
        f.write("\r\n".join(lines) + "\r\n")

    print("generated", OUT, len(lines), "entries")


if __name__ == "__main__":
    build()
