# 词 · 典 — 轻量级桌面个人词典

基于 **VB.NET + .NET Framework 4.8** 的 C/S 架构词典系统。客户端 WinForms，服务端控制台；TCP 短连接通信；制表符分隔纯文本持久化；无数据库、无第三方库、无外部网络接口。

> 已在 Visual Studio 中实际编译通过（0 错误），18/18 项端到端验收测试全部通过。

---

## 一、目录结构

```
D:\CS\
├─ PersonalDictionary.sln          用 VS 打开这个解决方案
├─ DictionaryServer\               服务端（控制台应用）
│   ├─ Program.vb                  入口：解析参数、启动监听
│   ├─ Server.vb                   TCP 监听 + 每连接一线程
│   ├─ RequestHandler.vb           协议解析与命令分发
│   ├─ DataStore.vb                四个文本文件的读写 + SyncLock
│   └─ SecurityHelper.vb           随机盐 + SHA256 加盐哈希
├─ DictionaryClient\               客户端（WinForms）
│   ├─ Program.vb                  入口：显示登录窗体
│   ├─ TcpHelper.vb                短连接通信封装
│   ├─ frmLogin.vb / .Designer.vb  登录 / 注册
│   ├─ frmMain.vb / .Designer.vb   查词 / 词库 / 日志 / 关于（左侧导航）
│   ├─ frmAddWord.vb / .Designer.vb 生词录入
│   └─ App.config                  服务端地址与端口配置
├─ data\                           四个物理数据文件
│   ├─ users.txt / dictionary.txt / personal_dict.txt / logs.txt
├─ docs\
│   ├─ 开发笔记.md                 逐步骤实现讲解
│   └─ 协议说明.md                 通信协议与文件格式
├─ tools\
│   ├─ build.py                    编译验证脚本
│   └─ selftest.py                 端到端验收脚本
└─ Deploy\                         开箱即用包（无需 VS）
    ├─ start.bat / start-server.bat / start-client.bat
    ├─ Server\ / Client\
    └─ readme.txt
```

---

## 二、运行

### 在 VS 中（开发/查看源码）
1. 双击 `PersonalDictionary.sln` 打开解决方案
2. `生成 → 生成解决方案`（Ctrl+Shift+B）
3. 先运行 `DictionaryServer`，再运行 `DictionaryClient`
4. 用 `demo / 123456` 登录

> data\dictionary.txt 已内置 **14085 条四六级/考研/雅思托福/GRE 词汇**（含音标、中文释义、英文释义、词组搭配、真题例句）。
> 服务端启动时若发现词库为空，会自动写入少量内置示例词条，保证零配置也能演示；完整词库随项目附带。

### 不装 VS（直接运行）
双击 `Deploy\start.bat`，自动启动服务端和客户端。

> 想启用「投稿到 GitHub / 检查词库更新」，双击 `Deploy\config-github.bat` 启动服务端，
> 它会设置 `DICT_REPO_RAW` 和 `DICT_REPO_ISSUES` 指向 `Lik171/my-dict`，然后再启动服务端。

> `Deploy\*.bat` 为 **GBK(ANSI) 编码**（中文 Windows 默认代码页）。请勿用记事本「另存为 UTF-8」，
> 否则 cmd 会把中文解析成乱码命令并报「不是内部或外部命令」。
> 若需重建启动脚本，运行 `python tools\fix_bat_encoding.py` 即可。


---

## 词库说明（富信息四六级词库）

`data\dictionary.txt` 内置 **14085 条**词条，制表符分隔 6 列：
`单词 / 音标 / 中文释义 / 英文释义 / 词组搭配 / 真题例句`

| 项目 | 说明 |
|------|------|
| 覆盖范围 | 四六级、考研、雅思、托福、GRE、高考全部考试词汇；四六级核心词 5924 条 |
| 音标 | 5774 条四六级词含英语音标 |
| 中文释义 | 全部词条均有，含词性与多个义项 |
| 英文释义 | 英文双解，来自 ECDICT 英英释义 |
| 词组搭配 | 500+ 高频短语人工精编 + 英文释义规则提取；无固定搭配的词用 `-` 占位 |
| 真题例句 | 5276 条四六级真题例句 + 中文翻译，来自 CETVocabulary 词表 |

数据来源为两个开源项目（ECDICT、CETVocabulary），由 `tools/data/build_dictionary.py` 合并生成；生成脚本随项目附带，可重复构建。运行时系统本身不依赖网络、不依赖任何第三方库。

---

## 三、界面功能

客户端采用**左侧导航 + 卡片式内容区**布局，墨蓝与暖金配色：

| 导航页 | 功能 |
|--------|------|
| 查词 | **英译汉 / 汉译英**；固定展示中文释义、英文释义、词组搭配、真题例句四个区块，布局简洁；输入中文释义会反查并列出候选英文词；未找到时可一键录入新词，或点「**投稿到 GitHub**」提交给维护者 |
| 词库 | 界面只有**一个词库页**：**全部公共词条（只读）+ 你的个人词条**，用「来源」列区分；个人词条只写 `personal_dict.txt`，不会修改公共词库。固定五列；**英文按单词开头筛选**（`p` → `pace`、`panda`…），中文按释义内容筛选（`苹果` → apple），150ms 自动筛选，也可点「筛选」按钮或按回车立即筛选，「清除」按钮复位；结果数实时显示。双击词条直接带到查词页 |
| 学习日志 | 按查询次数降序展示，**自带音标与释义速览**，**点击任意单词即自动跳转查词** |
| 生词本 | 查过的词加入生词本，按 **1/2/4/7/15/30 天**安排复习；星级掌握度、今日待复习筛选、答错自动回到第一轮 |
| 单词测验 | 从生词本抽题，支持**英译汉 / 汉译英**两种模式，四选一；答对升级复习盒、答错明天再见，答完显示得分 |
| 学习统计 | 累计查询、独立词数、生词本数量、今日查询四项指标 + TOP10 高频词榜单与柱状图，支持导出 CSV |
| 关于 | 系统与技术说明；「**检查词库更新**」从 GitHub 拉取最新公共词库；四个数据文件一键备份、个人词库批量导入导出、系统 TTS 朗读单词 |

---

## 三·附、社区共建（一期 MVP）

把词典从「离线工具」升级为「**社区共建的活词库**」：GitHub 同时充当投稿入口、版本分发和协作平台，但**不破坏原有的离线 C/S 架构**。

| 环节 | 实现 |
|------|------|
| 用户投稿 | 查词未命中 → 「投稿到 GitHub」→ 预填 Issue 链接在系统浏览器打开；**零 Token、零 API 调用** |
| 版本发布 | `github-repo/version.txt` + `dictionary.txt`；维护者改词条、升版本、push 即可 |
| 增量更新 | 客户端「检查词库更新」→ 服务端 `CHECKUPDATE` 拉远端版本号，变了才下载词库 |
| 安全降级 | 下载先落临时文件并校验（UTF-8 无 BOM / 每行至少 6 列 / 单词非空），通过才原子替换；网络失败 8 秒内返回 `offline`，查词不受影响 |
| 索引生效 | 替换 `dictionary.txt` 后，`EnsurePublicIndex()` 按文件时间戳自动重建，无需重启 |

**协议新增**：`REPOINFO` → `REPOINFO<TAB>configured<TAB>issueBase`；`CHECKUPDATE` → `UPDATE<TAB>status<TAB>localVer<TAB>remoteVer<TAB>message`，status 取 `unconfigured / current / updated / invalid / offline / error`。

**仓库地址配置**（两个都不设 = 占位地址，不发任何网络请求）：

```bat
set DICT_REPO_RAW=https://raw.githubusercontent.com/Lik171/my-dict/main/github-repo
set DICT_REPO_ISSUES=https://github.com/Lik171/my-dict/issues/new
```

仓库骨架在 `D:\CS\github-repo\`（含 Issue 模板、发布词库、版本文件、替换说明）。特殊测试 `tools\selftest_community.py` 用本地 HTTP 服务模拟 GitHub raw，覆盖 15 个断言全部通过。

---

## 三·二、学习增强（生词本 / 测验 / 统计 / 动效）

把「查完就走」变成「查完能记住」：全部基于现有数据文件，不引入数据库、不引入第三方库。

| 能力 | 实现 |
|------|------|
| 间隔重复复习 | 复习进度写在 `personal_dict.txt` 第 9~14 列；答对盒 +1 并按 1/2/4/7/15/30 天顺延，答错归零、明天再练 |
| 掌握度星级 | 0~5 星，答对 +1、答错 -1；生词本按到期日升序排列，可只看今日待复习 |
| 单词测验 | 从生词本随机抽最多 10 题，四选一；英译汉考中文释义，汉译英考英文词头；计分并把结果回写复习盒 |
| 学习统计 | `STATS` 命令聚合日志与个人词库；TOP10 榜单 + 自绘柱状图（不依赖图表库），可导出 CSV |
| 导入导出备份 | 个人词库支持 txt/CSV 批量导入与 CSV 导出；`BACKUP` 命令把四个数据文件 base64 打包，客户端一键落盘 |
| 发音 | 查词页「朗读」按钮调用 .NET Framework 自带 `System.Speech`，离线可用 |
| 轻量动效 | 页面淡入 + 侧滑、按钮悬停高亮、答题正确/错误的渐隐反馈；全部用 WinForms Timer 实现，无动画库 |

新增协议：`STUDYLIST` / `STUDYREVIEW` / `STUDYREMOVE` / `STATS` / `BACKUP`，详见《docs/协议说明.md》。
专项测试 `tools\selftest_study.py` 覆盖 25 个断言，全部通过。

---

## 四、功能对照表

| 需求 | 实现位置 |
|------|----------|
| 用户名唯一性 + SHA256 加盐密码 | `DataStore.Register` / `SecurityHelper` |
| 公共词库 + 个人词库同时检索 | `DataStore.Query`（锁 `_publicLock` / `_personalLock`） |
| 浏览器查看词库 | `LISTPUBLIC` / `LISTPERSONAL` 命令 + 客户端词库页 |
| 未找到时手动录入新词 | `frmAddWord` → `ADD` 命令 → `DataStore.AddPersonalWord` |
| 未找到时投稿到 GitHub | `frmMain.btnContribute_Click` → 预填 Issue 链接（零 Token） |
| 词库版本检查与增量更新 | `CommunityUpdater.CheckAndApply` + `CHECKUPDATE` 命令，校验后原子替换 |
| 个人词不污染公共词库 | `AddPersonalWord` 只写 `personal_dict.txt` |
| 查询次数 + 最后查询日期 | `DataStore.UpdateLog`（每次 QUERY 必调用） |
| 日志按次数降序展示 | `DataStore.GetLogs` + `frmMain` 的 DataGridView |
| 多线程 + 同步锁 | `Server.HandleClient` 每连接一线程；`DataStore` 四把锁 |
| 异常捕获 / 离线稳定 | 服务端与客户端均有 Try/Catch，断网返回 ERR 不崩溃 |
| 汉译英反查 | `DataStore.ReverseLookup` 中文释义反向索引 + `RequestHandler` 的 `MATCHES / CAND` 响应 |
| 界面简洁自适应 | `tblDetails` 四行百分比布局 + `ApplyResponsiveLayout()` 的 Anchor 设置 |
| 日志点击即查 / 释义速览 | `ENTRY` 附带音标与速览字段；`frmMain.dgvLogs_CellClick` |
| 账号不丢失 / 重名校验 | `Program.ResolveDataDir` 统一数据目录；`DataStore.Register` 查重 |
| 生词本 / 间隔复习 | `DataStore.ListStudyWords` / `StudyReview`（personal_dict 第 9~14 列）+ `STUDYLIST` / `STUDYREVIEW` |
| 单词测验 | `StudyFeatures.vb` 本地抽题与四选一，答题结果回写复习盒 |
| 学习统计与图表 | `DataStore.GetStats` + `STATS` 命令 + `Chart_Paint` 自绘柱状图 |
| 批量导入导出 / 四文件备份 | `btnImport_Click` / `btnExport_Click` / `btnBackup_Click` + `BACKUP` 命令 |
| TTS 发音 / 页面动效 | `System.Speech.Synthesis` + WinForms Timer（`StudyFeatures.vb`） |

---

## 五、演示建议

1. 用 `demo / 123456` 登录，查 `account` → 命中**公共词库**，固定显示中文释义、英文释义、词组搭配（`account for` / `take into account`）与真题例句
2. **汉译英**：查 `苹果` → 反查到 `apple`、`cider` 两个候选，点击 `apple` 看完整详情；查 `放弃` → 得到 abandon 等一批候选
3. 点左侧「词库」→ 浏览全部词条（五列固定布局，含「来源」列），筛选框输入 `p` 按**单词开头**筛出 pace 等，输入 `苹果` 按**释义内容**筛出 apple；也可点「筛选」按钮或按回车，点「清除」复位
4. 查一个词库里没有的词，例如 `quokka` → 提示未找到
5. 点「录入为新词」，可填音标、中文释义、英文释义、搭配、例句后保存 → 再查一次 → 命中**个人词库**
6. 切到「学习日志」→ 每行自带音标与释义速览，**点击任意单词自动跳到查词页并查询**
7. 注册第二个账号 `tom`，登录查 `quokka` → 仍未找到（用户隔离）；**再次注册同名 `tom` → 返回「用户名已存在」**，关闭重开客户端后账号仍在
8. 打开 `data\logs.txt` / `data\personal_dict.txt` → 直接看到带用户标签的纯文本记录（个人词库末尾还带复习盒、到期日和掌握度）
9. 切到「生词本」→ 点「加入当前词」把当前词加进来；点「只看今日复习」查看待复习词；点「开始复习」直接进测验
10. 在「单词测验」选英译汉或汉译英 → 四选一答题，答对有绿色渐隐反馈、答错有红色反馈并回到第一轮；答完看得分
11. 切到「学习统计」→ 看四项指标、TOP10 高频词与柱状图；点「导出个人词库 CSV」或「备份四文件」体验数据导出
12. 在查词页点「朗读」听系统 TTS 发音；切换导航页可见淡入侧滑动效，按钮悬停会高亮

> 注意：14085 词库已收录 `serendipity`（GRE 词汇），不要再用它演示「未找到」；请用 `quokka`。
>
> **账号数据统一放在 `D:\CS\data`**：无论双击 `Deploy\start.bat`、还是在 VS 里按 F5，读写的是同一份 `users.txt`，不会再出现「每次都是新用户」。

---

## 六、停止服务端

在服务端控制台输入 `q` 回车，或按 Ctrl+C。

---

## 七、验收记录（2026-12-08 更新）

**编译验证**：VS 构建工具实际编译解决方案，返回码 0，两个 exe 均生成。

**端到端验收 20/20 全部通过**（`tools\selftest.py`，模拟真实 TCP 客户端）：

| 测试项 | 结果 |
|--------|------|
| 注册 / 用户名查重 | PASS |
| 正确密码登录 / 错误密码拒绝 | PASS |
| 公共词库查词（public 来源） | PASS |
| 未找到提示 | PASS |
| 个人词录入 / 个人查词（personal 来源） | PASS |
| 用户数据隔离（bob 查不到 alice 的词） | PASS |
| 浏览合并词库（公共 + 个人）/ 按用户隔离 | PASS |
| 日志按次数降序 / 次数累计 | PASS |
| 公共词库未被污染 / 密码非明文存储 | PASS |
| 未注册与密码错误提示区分 | PASS |

补充回归：`selftest_rich.py` 13/13、`selftest_reverse.py` 31/31、
`selftest_community.py` 15/15（占位 / 版本一致 / 更新成功 / 非法拒绝 / 断网降级）、
`selftest_study.py` 25/25（生词本 / 答对升级 / 答错重置 / 到期日 / 统计 / 备份 / 用户隔离）、
`verify_startup.py` ALL PASS、`verify_shared_data.py` PASS。

**开箱即用包验证**：`Deploy\` 独立运行测试 3/3 通过。

**启动脚本编码修复（2026-12-02）**：`Deploy\start.bat` / `start-server.bat` / `start-client.bat`
原为 UTF-8 编码且含 `chcp 65001`，cmd 按 GBK 解析时出现字节偏移错乱，中文提示被当作命令执行。
现统一改为 GBK 编码并移除所有 `chcp` 切换（中文 Windows 默认 936 即可正确显示），
延时改用 `%SystemRoot%\System32\ping.exe` 绝对路径以规避 PATH 异常，并加入 exe 存在性检查。
`cmd /c` 实测：中文提示正常、无任何「不是内部或外部命令」报错，`QUERY account` 返回 8 字段富信息。

## 八、性能与界面自适应（2026-12-02 优化）

**问题**：窗口最大化后内容挤在左上角、右下大片空白；查词与词库页明显卡顿。

### 布局自适应

Designer 里的容器（`pnlNav` / `pnlContent` / `pnlHeader`）已用 `Dock`，
但四个内容页内部的控件全是**绝对定位 + 固定尺寸、没有任何 Anchor**，
所以只有容器随窗口变大，卡片与表格仍停在 660×390 的左上角。

改动集中在 `DictionaryClient\frmMain.vb` 的 `ApplyResponsiveLayout()`
（构造函数在 `InitializeComponent()` 之后调用），共 31 处 Anchor 设置：

| 控件 | Anchor | 效果 |
|------|--------|------|
| 搜索框、筛选框、标题、提示文字 | Top + Left + Right | 随宽度拉伸 |
| 结果卡片、词库表格、日志表格、关于正文 | 四边 | 随宽高铺满 |
| 来源徽标、检索按钮 | Top + Right | 始终贴右 |
| 底部按钮 / 统计文字 | Bottom + Left | 始终贴底 |

结果填充现在只写文本内容，不再修改控件宽度（历史版本曾把已拉伸的文本框打回
608px）；查词页宽度交给 Anchor 与 `tblDetails` 的百分比行高控制。

### 性能优化

| 瓶颈 | 原实现 | 现实现 | 文件 |
|------|--------|--------|------|
| 查词 | 每次 `File.ReadAllLines` 读 4MB / 14085 行并线性扫描，O(n) | 启动时载入 `Dictionary(Of String, WordEntry)` 索引，O(1)；按文件时间戳自动重建 | `DataStore.vb` |
| 词库列表 | 每次全文件读取 + LINQ 排序 | 复用已排序的内存快照，返回副本 | `DataStore.vb` |
| 大响应写出 | `AutoFlush=True`，14085 行触发 14085 次 socket 写 | 16KB 缓冲 + 单次 `Flush()` | `Server.vb` |
| 表格渲染 | `Rows.Add` 逐行创建 14085 个行对象 | `VirtualMode` + `CellValueNeeded`，只设 `RowCount`，O(1) | `frmMain.vb` |
| 筛选 | 每敲一个字符清空并重建 14085 行 | 150ms 防抖 + 只重建内存视图列表 | `frmMain.vb` |
| UI 阻塞 | 4MB 请求同步跑在 UI 线程 | `Task.Run` 后台拉取 + `BeginInvoke` 回主线程，请求序号丢弃过期结果 | `frmMain.vb` |
| 读缓冲 | 1KB | 16KB | `TcpHelper.vb` / `Server.vb` |

### 实测（`tools\bench_perf.py`，真实 14085 词库，本地回环 TCP）

- 连续查词 100 次：**0.934 s，平均 9.34 ms/次**（含 TCP 建连与日志落盘）
- `LISTPUBLIC` 14085 行 / 3.97 MB：**0.099 s**
- 回归测试：`selftest.py` **18/18**、`selftest_rich.py` **13/13** 全通过；编译返回码 0

> 可重复执行的补丁：`tools\patch_perf_server.py`（服务端三处优化）；
> 布局与客户端优化直接写在 `frmMain.vb`，并配有 `ApplyResponsiveLayout()` 的完整注释。

---

## 九、回归纯英汉互译界面（2026-12-02）

多语言动态版本虽然扩展性更强，但查词页会按语言清单生成多个「标题 + 文本框」区块，
界面显得杂乱。因此按需求回归**纯英汉互译**版本，同时保留汉译英反查与全部性能优化。

| 层 | 调整 |
|----|------|
| 数据 | `dictionary.txt` 去掉首行 `#LANGS` 声明与第 7 列扩展语言包，固定 6 列（单词 / 音标 / 中文 / 英文 / 搭配 / 例句） |
| 服务端 | 移除 `LANGS` 命令；`FOUND` 固定 8 字段、`WORD` 固定 7 字段；`CAND` 保留前 4 字段并追加完整释义；`ADD` 不再接收扩展语言包 |
| 客户端 | Designer 固定 `tblDetails` 四行百分比布局（中文 / 英文 / 词组 / 例句）；词库固定四列；录入窗去掉「其他语种」输入框 |
| 保留能力 | 中文释义反查英文词头（`MATCHES / CAND`）、日志点击即查、虚拟模式、异步加载、150ms 筛选防抖、窗口自适应 |

数据层仍保留对旧格式第 7 列的兼容读取，历史数据文件不会导致解析失败；
但对外协议与界面均只有中英两种语言。

验证：`tools\selftest_reverse.py` **27/27**；旧回归 `selftest.py` **18/18**、
`selftest_rich.py` **13/13**；编译返回码 0，零错误零警告。

---

## 十、用户数据目录统一与「记住用户名」（2026-12-02 修复）

**现象**：每次重新打开都像新用户，注册同名账号似乎也能成功，怀疑 `users.txt` 和查重没生效。

**实测结论**：查重与登录**一直是正常的** —— 重复注册返回 `ERR 用户名已存在`，
错误密码被拒，用户文件确实在写入。真正原因是**数据目录分裂**：

| 启动方式 | 旧版写入位置 |
|----------|--------------|
| 双击 `Deploy\start.bat` | `Deploy\Server\users.txt` |
| 在 VS 里按 F5 | `DictionaryServer\bin\Debug\users.txt` |
| 项目自带 | `data\users.txt`（只有 demo） |

三种入口各写各的，所以 A 处注册的账号在 B 处看不到。

**修复**：
- `DictionaryServer\Program.vb` 新增 `ResolveDataDir()`，按「命令行参数 → 环境变量
  `DICT_DATA_DIR` → 从 exe 目录向上查找含 `dictionary.txt` 的 `data` 目录 → 回退 exe 目录」解析。
  两个 exe 现在都报告 `数据目录：D:\CS\data`，共用一份账号/词库/日志。
- `tools\merge_user_data.py` 把历史散落的账号（demo / admin / Lik）与日志、个人词条
  合并到 `data\`，并同步回旧目录，保证旧 exe 也不会再分裂。
- `frmLogin` 新增「记住用户名」复选框（默认勾选），用户名记在
  `%AppData%\PersonalDictionary\lastuser.txt`（**只记用户名，绝不保存密码**），
  下次打开自动填入并聚焦密码框。
- `tools\verify_shared_data.py` 实测：在 Deploy 注册的账号立刻能在 bin\Debug 登录、
  重复注册被拒、且只写入统一目录 → **PASS**。
