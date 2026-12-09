# 个人词典

![VB.NET](https://img.shields.io/badge/language-VB.NET-945DB7?style=flat-square)
![.NET Framework](https://img.shields.io/badge/framework-.NET%204.8-512BD4?style=flat-square)
![Architecture](https://img.shields.io/badge/architecture-C%2FS-2A9D8F?style=flat-square)
![Storage](https://img.shields.io/badge/storage-4%20TAB%20files-C9A961?style=flat-square)

> **四六级 · 考研，一词一岸。**

这是我为自己备考做的一个桌面词典：离线可用、英汉互查、能背能测，还能把查过的词变成长期的记忆。项目从零搭建，没有数据库、没有第三方库，源码、词库、测试脚本全部开源在这里。

---


## 在线版 / 安装成 App（推荐分享给别人）

**https://lik171.github.io/my-dict/**

这是一个 PWA（渐进式网页应用），别人不需要装 Python / .NET / 任何环境：

- 手机或电脑浏览器打开链接 → 菜单里选「安装应用 / 添加到主屏幕」→ 桌面出现独立图标，点开就是全屏 App
- 词库、备考词单在首次打开时缓存，之后**断网也能查词**
- 账号、生词本、日志、打卡数据存在各自浏览器本地，互不干扰，也不会写到你的服务端
- 页面：查词 / 总词库 / 深度学习 / 个人日志 / 生词本 / 备考词单 / 单词测验 / 目标打卡 / 给作者留言

> 网页版的留言走邮箱（`1834337465@qq.com`），因为静态站点没有 TCP 服务端；桌面客户端的留言走 `data\feedback.txt`。

## 为什么做它

背单词的工具很多，但我想要一个**完全由自己掌控**的：词库文件是纯文本，看得见改得动；数据存在本地，不依赖账号云端；查词、生词、复习、目标能串成一条线。这就是「个人词典」——既是词典，也是我的备考工作台。

---

## 快速开始

**方式一：直接运行（无需 VS）**

```
双击 Deploy\start.bat
```
自动启动服务端和客户端，用 `demo / 123456` 登录即可。

**方式二：Visual Studio**

1. 打开 `PersonalDictionary.sln`
2. `生成 → 生成解决方案`
3. 先运行 `DictionaryServer`，再运行 `DictionaryClient`

> 想启用投稿与在线更新，双击 `Deploy\config-github.bat` 启动服务端。
> 所有入口共用 `D:\CS\data` 下的数据文件，账号不会"重开就没了"。

---

## 我的专属功能

### 备考词单 · 5278 词 / 4680 条真题例句

词库不只是通用词典，而是按**四六级 / 六级 / 考研 / 真题 / 核心 / 高频**打好了标签：

- 左侧「备考词单」可按类别切换，**自动剔除 the / a / to 这类虚词**，只留真正值得背的高频实词
- 词单直接显示中文释义与真题例句，选中可一键加入生词本，双击查看完整释义
- 查词结果右上角自动显示 `【六级 / 考研 / 真题】CEFR B2` 与真题来源
- 词表来自 CETVocabulary，标签与例句由 `tools\build_exam_index.py` 生成，可重复构建

### 目标打卡 · 你的学习驾驶舱

- 自定义每日目标词数，今日进度条实时更新
- 35 天学习热力图，有学习的日子点亮青绿，今天用暖金标出
- 连续打卡天数、累计学习天数、累计查询、独立词数四项指标
- 8 枚成就徽章：初次启程 / 今日达标 / 七日坚持 / 百词斩 / 千词达人 / 生词收藏家 / 日志常客 / 月度坚持

### 从"查到"到"记住"

- **生词本**：查过的词按 1/2/4/7/15/30 天安排复习，0~5 星掌握度，答错自动回到第一轮
- **单词测验**：从生词本抽题，英译汉 / 汉译英四选一，答对升级、答错再见
- **学习日志即统计**：查询次数与最后查询日期直接列在日志页，不再单独堆一个统计页

### 词库是活的

- 查词未命中 → 「投稿新词」→ 站内填表直接发给作者，不用 GitHub、不用邮箱客户端
- 关于页「社区共建 · 与作者交流」卡片：给作者留言 / 投稿新词 / 检查词库更新；留言经 TCP 落到服务端 `data\feedback.txt`
- 「查看留言」收件箱只对作者账号显示（`data\author.txt` 里登记的账号），普通用户看不到入口，服务端也会拒绝非作者的读取请求
- 检查更新 → 服务端校验 UTF-8 / 6 列 / 单词非空，通过后原子替换，断网自动降级
- 个人词库 txt/CSV 批量导入导出、四个数据文件一键备份、系统 TTS 朗读

---

## 界面

左侧导航共八页：**查词 / 词库 / 日志 / 备考词单 / 生词本 / 测验 / 目标打卡 / 关于**。

配色用深青侧栏 + 青绿主色 + 珊瑚点缀的明快组合，不再是整屏灰调；表格统一青绿表头、无竖线、柔和选中色。Logo 用 GDI+ 现场绘制一本摊开的书与一片叶，取「阅读与积累」之意，不依赖任何图片资源。朗读按钮紧挨单词标题，点击即读。

---

## 技术实现

```
┌──────────────────┐   TCP 短连接 / UTF-8 / TAB 分隔   ┌──────────────────┐
│  WinForms 客户端  │  ────────────────────────────────▶  │  控制台服务端     │
│  VirtualMode 表格 │  ◀────────────────────────────────  │  每连接一线程     │
└──────────────────┘                                    └──────────────────┘
                                                              │
                                                    ┌─────────┴─────────┐
                                                    │ 四个 TAB 纯文本文件 │
                                                    │ users / dictionary│
                                                    │ personal / logs   │
                                                    └───────────────────┘
```

| 维度 | 做法 |
|------|------|
| 持久化 | 四个制表符分隔纯文本：users / dictionary / personal / logs，每个文件独立 `SyncLock` |
| 账号 | 随机盐 + SHA256 加盐哈希，用户名唯一，数据按用户标签隔离 |
| 性能 | 公共词库启动时载入内存索引 O(1) 查词；文件时间戳变化自动重建索引 |
| 大列表 | 服务端 16KB 缓冲单次 Flush；客户端 `DataGridView.VirtualMode`，14085 词不逐行创建 |
| 筛选 | 英文按单词前缀、中文按释义内容，150ms 防抖 + 后台线程 + 请求序号丢弃过期结果 |
| 备考索引 | `exam_index.txt` 只读资源，服务端内存索引，5278 词按标签 O(1) 分类 |
| 复习进度 | 写在 `personal_dict.txt` 第 9~14 列，不新增数据文件，更新释义时保留进度 |
| 目标设置 | 本地 `%AppData%\个人词典\settings.ini`，只存每日目标，不碰用户数据文件 |
| 社区更新 | 服务端代客户端拉 GitHub `version.txt`，校验后原子替换并保留 `.bak` |
| 动效 | WinForms Timer 实现淡入侧滑、悬停高亮、答题反馈，无动画库 |

**协议命令**：`REGISTER / LOGIN / QUERY / MATCHES / ADD / LOG / LISTPUBLIC / LISTPERSONAL / STUDYLIST / STUDYREVIEW / STUDYREMOVE / STATS / BACKUP / EXAMINFO / EXAMLIST / STUDYDATES / REPOINFO / CHECKUPDATE`，详见 `docs/协议说明.md`。

---

## 项目结构

```
D:\CS\
├─ PersonalDictionary.sln          用 VS 打开的入口
├─ DictionaryServer\               服务端：Program / Server / RequestHandler / DataStore
│                                  / SecurityHelper / CommunityUpdater
├─ DictionaryClient\               客户端：frmLogin / frmMain / frmAddWord
│                                  / StudyFeatures / ExamPage / GoalSystem / Branding
├─ data\                           四个数据文件 + exam_index.txt + version.txt
├─ github-repo\                    社区词库发布骨架（Issue 模板 / 版本 / 词库）
├─ docs\                           开发笔记 / 协议说明 / 英汉互译设计 / 社区共建设计
├─ tools\                          编译与 7 组端到端测试脚本、词库生成脚本
└─ Deploy\                         开箱即用包（start.bat / config-github.bat / Server / Client）
```

`data\users.txt` / `logs.txt` / `personal_dict.txt` / `feedback.txt` / `author.txt` 是运行期数据，不进版本库；服务端首次启动会自动生成，并保留 `users.txt.bak` 做账号自愈。

`data\dictionary.txt` 内置 14085 条词条（音标 / 中文释义 / 英文释义 / 词组搭配 / 真题例句），数据来自 ECDICT 与 CETVocabulary，生成脚本随项目附带；运行时不联网、不依赖第三方库。

---

## 测试

| 脚本 | 覆盖 | 结果 |
|------|------|------|
| `selftest.py` | 注册登录、查词、用户隔离、日志、重名校验 | 20/20 |
| `selftest_rich.py` | 富信息字段与格式兼容 | 13/13 |
| `selftest_reverse.py` | 汉译英反查与候选 | 31/31 |
| `selftest_community.py` | 增量更新 / 非法拒绝 / 断网降级 | 15/15 |
| `selftest_study.py` | 生词本 / 复习 / 统计 / 备份 | 25/25 |
| `selftest_personal.py` | 备考词单 / 真题标签 / 打卡日期 | 15/15 |
| `verify_startup.py` / `verify_shared_data.py` | 启动与共享数据一致性 | ALL PASS |

编译：MSBuild 返回码 0，两个 exe 均生成，零错误零警告。

---

## 演示建议

1. `demo / 123456` 登录，查 `account` → 看中文释义、英文释义、搭配与真题例句，右上角有备考标签
2. 查 `苹果` → 汉译英反查到 apple，点击看详情
3. 左侧「备考词单」→ 切到「六级」「考研」，双击单词直接查
4. 左侧「目标打卡」→ 把每日目标改成 10，看热力图和成就徽章
5. 查词后切「生词本」→「加入当前词」→「开始复习」做两道题
6. 注册第二个账号 → 验证用户隔离与重名提示
7. 查一个不存在的词如 `quokka` → 点「投稿新词」站内留言给作者，或手动录入

> `serendipity` 已在词库中，不要用它演示"未找到"。

---

## 作者

**Lik171** · [GitHub](https://github.com/Lik171/my-dict)

这个项目从需求、架构、编码到测试都是我一步步做的。如果对你有帮助，欢迎 Star 或提 Issue——新词投稿直接走仓库的 Issue 模板就好。

---

*离线、纯粹、可掌控。愿每个词都能带你离岸更近一点。*
