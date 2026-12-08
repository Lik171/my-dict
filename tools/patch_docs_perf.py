# -*- coding: utf-8 -*-
"""把「性能与界面自适应」章节追加到 README.md 与 docs/开发笔记.md（幂等）。"""
import io
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent

README_SECTION = """## 八、性能与界面自适应（2026-12-02 优化）

**问题**：窗口最大化后内容挤在左上角、右下大片空白；查词与词库页明显卡顿。

### 布局自适应

Designer 里的容器（`pnlNav` / `pnlContent` / `pnlHeader`）已用 `Dock`，
但四个内容页内部的控件全是**绝对定位 + 固定尺寸、没有任何 Anchor**，
所以只有容器随窗口变大，卡片与表格仍停在 660×390 的左上角。

改动集中在 `DictionaryClient\\frmMain.vb` 的 `ApplyResponsiveLayout()`
（构造函数在 `InitializeComponent()` 之后调用），共 31 处 Anchor 设置：

| 控件 | Anchor | 效果 |
|------|--------|------|
| 搜索框、筛选框、标题、提示文字 | Top + Left + Right | 随宽度拉伸 |
| 结果卡片、词库表格、日志表格、关于正文 | 四边 | 随宽高铺满 |
| 来源徽标、检索按钮 | Top + Right | 始终贴右 |
| 底部按钮 / 统计文字 | Bottom + Left | 始终贴底 |

同时修正 `ShowResult()`：原先用 `txtDefinition.Size = New Size(608, ...)`
会把已拉伸的文本框打回 608px 宽，现改为只改 `Height`，宽度交给 Anchor。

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

### 实测（`tools\\bench_perf.py`，真实 14085 词库，本地回环 TCP）

- 连续查词 100 次：**0.934 s，平均 9.34 ms/次**（含 TCP 建连与日志落盘）
- `LISTPUBLIC` 14085 行 / 3.97 MB：**0.099 s**
- 回归测试：`selftest.py` **18/18**、`selftest_rich.py` **13/13** 全通过；编译返回码 0

> 可重复执行的补丁：`tools\\patch_perf_server.py`（服务端三处优化）；
> 布局与客户端优化直接写在 `frmMain.vb`，并配有 `ApplyResponsiveLayout()` 的完整注释。
"""

DEVNOTES_SECTION = """## 九、性能与自适应布局改造（2026-12-02）

本节按「定位瓶颈 → 逐文件改动 → 验证」记录实施过程，
在 VS 中打开同名文件即可逐条对照。

### 1. 定位瓶颈（先看现象再动手）

用户反馈：窗口放大后很丑、没有自适应；系统反应慢、卡顿。

- 布局：`frmMain.Designer.vb` 中只有 `pnlNav.Dock=Left`、
  `pnlContent.Dock=Fill`、`pnlHeader.Dock=Top` 三个 Dock，
  而 `pnlSearchCard` / `pnlResultCard` / `dgvDict` / `dgvLogs` 等
  全部是 `Location` + `Size` 绝对定位，无 `Anchor`。
- 性能：
  1. `DataStore.Query()` 每次 `ReadLines(_publicPath)` →
     `File.ReadAllLines` 读整个 4MB / 14085 行文件，再逐行 `Split` 比对；
  2. `RequestHandler.LISTPUBLIC` 生成 14085 行，
     `Server.HandleClient` 的 `StreamWriter` 设了 `AutoFlush = True`，
     等于触发 14085 次 socket 写入；
  3. 客户端 `ApplyFilter()` 用 `dgvDict.Rows.Add` 逐行创建 14085 个行对象；
  4. `txtFilter_TextChanged` 每输入一个字符都 Clear + 重建全表；
  5. `TcpHelper.Send` 同步跑在 UI 线程，4MB 传输期间窗口假死。

### 2. 服务端：公共词库内存索引（`DictionaryServer\\DataStore.vb`）

公共词库**全局只读**，天然适合预加载。新增三个字段：

```vb
Private _publicIndex As Dictionary(Of String, WordEntry) = Nothing
Private _publicSorted As List(Of WordEntry) = Nothing
Private _publicStamp As DateTime = DateTime.MinValue
```

新增 `EnsurePublicIndex()`（调用方须持有 `_publicLock`）：
读 `File.GetLastWriteTimeUtc(_publicPath)`，仅当时间戳变化时才重建，
一次遍历同时构建「忽略大小写的字典」和「已排序列表」。
构造函数末尾预热索引，启动日志会打印载入条数。

`Query()` 的第一步由 `For Each line ... Split` 改为
`_publicIndex.TryGetValue(word, e)`；`ListPublicWords()` 直接返回
`New List(Of WordEntry)(_publicSorted)` 副本，不再读盘和 LINQ 排序。
时间戳检查保证：直接编辑 `dictionary.txt` 后无需重启，下次访问自动重建。

### 3. 服务端：批量写出（`DictionaryServer\\Server.vb`）

`StreamWriter` 缓冲区 1KB → 16KB，`AutoFlush = True` → `False`，
`For Each` 循环结束后调用一次 `writer.Flush()`。
`StreamReader` 缓冲区同步调到 16KB；客户端 `TcpHelper.vb` 读缓冲 1KB → 16KB。

### 4. 客户端：虚拟模式 + 防抖 + 异步（`DictionaryClient\\frmMain.vb`）

- `InitDictGrid()` 增加 `dgvDict.VirtualMode = True` 与
  `AddHandler dgvDict.CellValueNeeded, AddressOf dgvDict_CellValueNeeded`。
  虚拟模式下**不能再调用 `Rows.Add` / `Rows.Clear`**，改为维护
  `_viewWords As List(Of String())` 并只设置 `dgvDict.RowCount`（O(1)）。
- `ApplyFilter()` 只重建 `_viewWords` 内存列表（14085 次字符串 IndexOf，毫秒级）。
- `txtFilter_TextChanged` 不再直接筛选，而是重启一个 150ms 的
  `Windows.Forms.Timer`，`OnFilterTick` 才真正执行。
- `LoadDict()` 用 `System.Threading.Tasks.Task.Run` 在后台线程发请求并解析，
  回到 UI 线程用 `BeginInvoke` 更新；`_dictRequestSeq` 序号用于丢弃过期响应，
  并判断 `IsHandleCreated` / `IsDisposed` 防止窗体关闭后抛异常。
- `dgvDict_CellDoubleClick` 直接从 `_viewWords(e.RowIndex)(0)` 取词，
  不依赖虚拟行对象。

### 5. 布局：`ApplyResponsiveLayout()`

为什么放在 `frmMain.vb` 而不是 Designer：Designer 是自动生成文件，
手写 Anchor 容易被设计器覆盖；集中到一个带注释的方法里，
在 `New()` 中 `InitializeComponent()` 之后调用，既安全又便于阅读。
**必须在这个时机调用**——此时各控件 `Location` / `Size` 已确定，
Anchor 才能算出正确的边距。

31 处 Anchor 覆盖四个页面；另外把 `txtWord.Width` 先收窄到
`pnlSearchCard.Width - 24 - 184`，给右侧检索按钮留出固定间隙，
避免拉伸后输入框盖住按钮。`ShowResult()` 由改 `Size` 改为只改 `Height`。

### 6. 验证

| 项目 | 结果 |
|------|------|
| 编译 | MSBuild 返回码 0，零错误零警告 |
| `tools\\selftest.py` | 18/18 PASS |
| `tools\\selftest_rich.py` | 13/13 PASS |
| `tools\\bench_perf.py` | 100 次查词 0.934 s（9.34 ms/次）；LISTPUBLIC 3.97 MB / 0.099 s |
| 静态检查 | 31 处 Anchor、虚拟模式、防抖、后台线程、内存索引、单次 Flush 全部落地 |

> 说明：尝试用运行时反射创建窗体并放大来读取控件实际尺寸时，
> 该命令被环境安全策略拦截（禁止运行时编译加载 .NET 代码），
> 故改为源码静态检查 + 编译验证，未绕过限制。
"""


def append_section(rel, marker, section):
    p = ROOT / rel
    text = io.open(p, encoding="utf-8").read()
    if marker in text:
        print("already present:", rel)
        return
    io.open(p, "w", encoding="utf-8", newline="\n").write(
        text.rstrip() + "\n\n" + section
    )
    print("appended:", rel)


append_section("README.md", "## 八、性能与界面自适应", README_SECTION)
append_section("docs/开发笔记.md", "## 九、性能与自适应布局改造", DEVNOTES_SECTION)
print("DOCS DONE")
