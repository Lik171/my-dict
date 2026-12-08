# PersonalDictionary 社区词库仓库

这是桌面词典的**社区发布仓库**。词库文件 `dictionary.txt` 由维护者在这里统一发布，
客户端通过「关于 → 检查词库更新」拉取最新版本；用户查不到的词可以通过 Issue 投稿。

## 目录约定

| 文件 | 作用 |
|------|------|
| `version.txt` | 词库版本号，例如 `2026.12.08.1`。客户端只比对这个字符串，变了才下载 |
| `dictionary.txt` | 公共词库，UTF-8 **无 BOM**，6 列 TAB 分隔 |
| `.github/ISSUE_TEMPLATE/word-request.md` | 投稿模板，客户端「投稿到 GitHub」按钮会预填这个格式的正文 |

词库行格式：

```
单词<TAB>音标<TAB>中文释义<TAB>英文释义<TAB>词组搭配<TAB>例句
```

空字段用 `-` 占位；每行至少 6 列，单词列不能为空。服务端下载后会自动校验，
不合格的文件会被拒绝，本地词库不受影响。

## 发布新版本

1. 修改 `dictionary.txt`（追加/修订词条）；
2. 把 `version.txt` 改成新版本号，建议用日期递增：`2026.12.09.1`；
3. 提交并 push 到 `main` 分支；
4. 客户端点「检查词库更新」即可拉到。

## 在本地把占位地址换成你的仓库

服务端用两个环境变量配置，设置后重启服务端即可：

```bat
set DICT_REPO_RAW=https://raw.githubusercontent.com/你的用户名/PersonalDictionary/main
set DICT_REPO_ISSUES=https://github.com/你的用户名/PersonalDictionary/issues/new
```

- `DICT_REPO_RAW`：`raw.githubusercontent.com` 上仓库 `main` 分支的地址（末尾不要斜杠）。
- `DICT_REPO_ISSUES`：新建 Issue 的地址（末尾不要斜杠）。

两个都不设时是**占位地址**：服务端返回 `unconfigured`，不会发任何网络请求，
投稿按钮会提示「仓库尚未配置」。这是刻意的安全默认值。

## 提交流程

```
用户查不到词 → 点「投稿到 GitHub」→ 浏览器打开预填 Issue
→ 维护者在 Issue 里核对 → 手工合并进 dictionary.txt → 提升 version.txt
→ 客户端「检查词库更新」→ 全员共享新词
```

一期只做投稿与版本分发；服务端代理 Issue API、作者回复收件箱、GitHub Actions
自动质检属于后续阶段，可在 `docs` 中查看规划。
