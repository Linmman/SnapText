# 架构说明

> 一句话：**一个隐形的小工具**——按热键、框选、文字进剪贴板。不常驻可见 UI，不抢焦点，不打断你正在做的事。

## 一、模块划分

```
src/SnapText/
├─ App.xaml(.cs)            进程入口：单实例、CLI 分流、异常兜底
├─ Cli/CliRunner.cs         无界面命令：--ocr / --capture / --screenshot / --bench / --grab / --grab-region / --scan / --qr / --history / --loc
├─ Core/
│   ├─ SnapTextController   总控：热键 → 截屏 → 框选 → OCR/扫码 → 剪贴板 → 提示 → 归还焦点
│   ├─ ClipboardService     写剪贴板：重试 + 读回校验
│   ├─ HistoryStore         取字历史：本地 JSONL（最多 200 条，跨进程互斥）
│   └─ IpcSignals           `--grab` 用的命名事件（Local\SnapText.Grab）
├─ Capture/
│   ├─ ScreenCapture        GDI 冻结帧：整屏/区域抓取与裁剪（物理像素）
│   └─ MonitorEnumerator    显示器枚举 + 每屏 DPI（PerMonitorV2 基础）
├─ Overlay/                 每屏一个冻结帧覆盖层：十字线、尺寸提示、选区高亮（多窗共享 SelectionState）
├─ Ocr/
│   ├─ IOcrEngine/OcrService 引擎抽象与选择（auto / ppocr / windows，失败自动回落）
│   ├─ PpOcrEngine         PP-OCRv5 本地（RapidOcrNet + ONNX Runtime）：会话懒加载、空闲 60s 释放
│   ├─ WindowsOcrEngine    Windows.Media.Ocr（零模型；中文需系统语言包）
│   └─ OcrPreprocess       小图放大（<64px 高 ×3，<150px 高 ×2）
├─ Processing/
│   ├─ PostProcessor       文本净化：中文假空格、多行按标点合并
│   ├─ UrlHelper           链接识别 + 修复（整段是链接时去内部空格、补 https://）
│   └─ CodeScanner         二维码/条码（ZXing，全格式 + TryHarder/TryInverted）
├─ Hotkeys/                全局热键（RegisterHotKey + 消息窗口）与字符串解析/冲突检测
├─ Localization/           界面文案表（zh/ja/en 字典）+ Loc.T + XAML 取值标记扩展（见"界面语言"一节）
├─ Settings/               settings.json、开机自启（HKCU Run）、MIT 说明
├─ Tray/                   托盘图标（嵌入 SnapText.ico 资源）+ 菜单（取字 / 重复上次区域 / 最近取字 / 设置 / 退出）
└─ Ui/                     轻提示 Toast（可带「打开链接」）、结果窗、设置窗、历史搜索面板（按需打开）
```

运行时数据（不随程序目录）：

| 内容 | 位置 |
|---|---|
| 日志 | `%LOCALAPPDATA%\SnapText\logs\app-yyyyMMdd.log` |
| 配置 | `%LOCALAPPDATA%\SnapText\settings.json` |
| 取字历史 | `%LOCALAPPDATA%\SnapText\history.jsonl`（明文 JSONL，最多 200 条） |
| 可选截图 | `图片\SnapText\yyyyMMdd-HHmmss.png` |

## 二、一次取字的完整链路

```
[热键 Ctrl+Alt+Q / IPC --grab]
  → 记录前台窗口（用于结束后归还焦点）
  → GDI 抓取整个虚拟桌面（冻结帧，多屏拼接为一张位图）        ~30–60ms
  → 每屏一个覆盖层窗口（SetWindowPos 铺满物理像素；遮罩 + 选区未变暗）
  → 用户框选（鼠标坐标一律取 GetCursorPos 的物理像素，规避混合 DPI 换算）
  → 松开鼠标：立即关闭覆盖层，从冻结帧裁剪选区
  → 并行执行：
      ├─ 二维码/条码扫描（ZXing，实测 ~47ms）
      └─ OCR：PP-OCRv5 本地（常驻热态 p50 ~406ms）或系统 OCR（~109ms）
  → 结果优先级：识别到码 → 以码的内容为准；否则用 OCR 文本
  → 文本净化（中文空格 / 合行 / 链接修复）
  → 写剪贴板（重试 + 读回校验）
  → 右下角轻提示（含「打开链接」按钮，若有链接；不抢焦点）
  → 归还焦点给原窗口（用户直接 Ctrl+V）
```

延迟预算：**常驻后 p50 约 450ms，p95 < 1s**（PP-OCR 首次调用需加载模型约 1.2s，之后复用；空闲 60s 自动释放内存，下次再加载）。

## 三、关键决策与理由

| 决策 | 理由 |
|---|---|
| **先冻结、再框选** | 视频在动，先在覆盖层上"停下来"才框得准；也避免选框期间的画面变化导致结果不符 |
| **鼠标坐标用物理像素** | 混合 DPI 多屏下最不容易错的方案：覆盖层用 `SetWindowPos` 铺物理像素，选区用 `GetCursorPos` 读物理像素，渲染时再换算成各窗口的 DIP |
| **双引擎 + 自动回落** | PP-OCR 中文/网址明显更准（实测 `bilibili` vs `biIibiIi`），但它需要模型；系统 OCR 零依赖、极快，适合纯英文/应急。`auto` 模式下 PP-OCR 失败自动回落 |
| **模型懒加载 + 空闲卸载** | 常驻内存 ≤60MB；空闲 60s 释放 ONNX 会话（借鉴 Zshot 的做法） |
| **二维码与 OCR 并行** | 扫码只花 ~47ms，并行后既不拖慢取字，也不丢"扫码"这个高频意图 |
| **写剪贴板后读回校验** | 避免"提示已复制、其实没写进去"（同类项目的真实踩坑）；读不到时不误报失败 |
| **归还焦点** | "一步到位"的关键：复制完焦点回到原窗口，下一个动作就能 Ctrl+V。若焦点已被用户切走则不强抢 |
| **提示不抢焦点** | Toast 用 `WS_EX_NOACTIVATE`+`ToolWindow`，可点击（含按钮）但不激活，不打断输入 |
| **文本净化** | 中文之间空格是 OCR 拆词的产物，直接删；字幕多行按标点合并成整句 |
| **链接修复只作用于"整段是链接"** | 最安全的边界：混合文本绝不改动原文，只在提示里提供「打开链接」；两段式（链接被空格断成两截）才合并，且第二段必须"像链接碎片"（含数字或点） |
| **扫码与 OCR 各用独立位图** | 两条路径并行读同一张 GDI+ 位图会抛 `Object is currently in use elsewhere`（实测导致 PP-OCR 静默回落到系统 OCR、或二维码漏检）；扫码线程改用 `Clone()` 副本，并行度不变、线程安全 |

### 自适应取字（原"连拍取字"，M5-A 起并入主流程）

框选完成后先抓两帧探测：**画面静止 → 只识别一帧**（和单帧取字同速，实测 frames=2 / ocr=1 / conf≈0.999，只多约 0.1 秒探测）；**画面在动 → 继续采满 6 帧**（间隔 90ms）→ 相邻帧 16×16 灰度差异去重 → 逐帧 OCR → 打分 `置信度×100 + min(字数,60)` 取最高分（实测画面每 80ms 变化时：frames=6 / ocr=5 / 约 1.8 秒）。二维码扫描仍用"框选时看到的冻结帧"，与文字识别并行。

- **为什么并入 `Ctrl+Alt+Q` 而不留单独热键**：两个热键意味着要记住"先 Q 再 B"，与"一步到位"相悖。单帧随时可能抓到切换/模糊的一瞬，让用户判断"什么时候该按哪个键"是把这个责任推给他；合并后只有一个心智模型：框选即得最稳结果，静止画面不为多帧付代价。
- **为什么不做"多数投票"**：滚动/切换中的字幕，不同帧内容本来就不同，投票会选出"上一句"；用户要的始终是"此刻屏幕上是什么"。
- **延迟上限**：画面剧烈变化时最多 6 帧、每帧一次 OCR（≈2 秒），此时提示里会显示「多帧选优…」。曾评估"相邻帧文本一致就提前收工"（可把常见视频场景压到约 1 秒），但它会引入"接受半截字幕"的风险，暂不做——先有数据再调。
- **已知不做**：把跨帧滚动的文字拼成一整句（需要按文本行位置对齐 + 重叠检测，收益低、复杂度高）。

### 取字历史（M5-B）

每次"真正交付"的取字结果（静默复制、连拍、二维码；非静默模式在用户点「复制」时）追加到本地 `history.jsonl`：

- **存储**：一行一条 JSON（`ts` / `text` / `source`），**不引入数据库依赖**（自包含体积零增量，文件几十 KB 封顶）。超过 200 条裁剪最旧的；与最近一条完全相同则跳过（重复取字/连拍不会灌满历史）；读写用命名互斥量跨进程保护（应用与 CLI 并发安全）；坏行跳过、任何失败只记日志，绝不影响取字主流程。
- **入口**：托盘右键 →「最近取字」子菜单直接列最新 15 条（点一条即复制回剪贴板 + 轻提示）；子菜单首项「搜索历史…」打开**搜索面板**（搜索过滤 / 全文预览 / Enter 复制并关闭 / 两步清空）。**面板只在用户点击时出现**——和「设置」窗口同性质的按需面板，不自动弹出、不进主流程；主流程仍然只有「热键 → 框选」两步。
- **关于搜索面板与红线的裁决**：红线禁的是"打断主流程 / 自动弹窗"，不是"用户主动打开的面板"（设置窗口一直如此）。也评估过"把搜索框内嵌进托盘右键菜单"的零窗口方案，但 WPF 菜单弹层里的键盘焦点与**中文/日文输入法（IME）不可靠**，属于会持续出小毛病的黑科技；因此采用按需面板（普通窗口里的搜索框，IME 行为正常）。
- **隐私**：只存本机；设置里可关闭记录；子菜单与面板里都可一键清空；文件是明文 JSONL，用户可自行查看和删除。
- **检索更早记录**：面板里直接搜；脚本可用 CLI `--history search`。

### 界面语言（i18n）

设置里可选「跟随系统 / 中文 / 日本語 / English」，覆盖托盘菜单、轻提示、设置/结果/历史窗口、框选提示与 CLI 输出。

- **为什么是编译进程序的字典，而不是 .resx/附属程序集**：只有三种语言、127 个键，规模很小；字典（`Localization/Strings.cs`）没有打包与加载失败面，也避开了 `dotnet publish` 的 `SatelliteResourceLanguages=en` 可能过滤 zh/ja 附属程序集的问题。缺键时 `Loc.T` 回退 en → 键名并记一条 WARN 日志，界面永不空白。
- **怎么做到"改完即生效"**：所有窗口都是按需新建的（XAML 里 `{loc:Loc Key}` 在窗口构造时取值），常驻的只有托盘菜单——它暴露 `ApplyLanguage()`，由控制器在设置保存后刷新文案；语言在 `ApplySettings()` 里最先初始化，后续提示就是新语言。
- **日志不本地化**：日志保持中文（排查手册、issue 模板都按中文日志编写）。
- **验证**：`SnapText.exe --loc check` 校验三语言键集合一致（缺键列出、退出码 1）；`tools/smoke-loc.ps1` 再校验三语言 CLI 输出互不相同、且三种语言各启动一次应用且日志零 `Missing UI string`。
- **临时强制语言**：环境变量 `SNAPTEXT_LANG=zh|ja|en`（优先于设置，脚本/回归用）。

## 四、并发与线程模型

- UI 线程（STA）：托盘、覆盖层、Toast、结果窗、剪贴板写入（WPF `Clipboard` 要求 STA）。
- OCR：`Task.Run` 到线程池（CPU 密集且是同步流程）。
- PP-OCR 会话：`lock` 串行化推理；空闲卸载与推理共用同一把锁，避免用已释放会话。
- IPC 信号：后台线程 `WaitOne(1s)` 循环，收到信号后 `Dispatcher.Invoke` 切回 UI 线程执行取字。

## 五、构建与发布

```powershell
# 依赖：.NET 10 SDK（也可装在用户目录 %USERPROFILE%\.dotnet，免管理员权限）
dotnet build src/SnapText/SnapText.csproj -c Release

# 自包含发布（目标机器无需安装 .NET）
dotnet publish src/SnapText/SnapText.csproj -c Release -r win-x64 --self-contained true -o dist/SnapText
```

- 检测/方向模型来自 NuGet 包 `RapidOcrNet`（构建时自动复制到输出 `models/v5/`）；
- 中文识别模型 `ch_PP-OCRv5_rec_mobile.onnx` + `ppocrv5_dict.txt` **随仓库提交**（Apache-2.0，SHA256 校验通过），避免依赖国内访问不稳的下载源。

## 六、已知限制

- 屏幕抓取用 GDI：HDR 显示器和独占全屏游戏可能偏色/抓不到（后续可换 Windows.Graphics.Capture，参考 Zshot 路线）；
- 跨屏拖拽时，选区高亮只在起始屏完整渲染（数据裁剪正确，仅视觉反馈受限）；
- 锁屏/安全桌面下，全局热键与剪贴板对整个会话不可用（Windows 行为，非本工具限制）；
- OCR 对艺术字、极端低对比度、被弹幕遮挡的文字仍可能出错——这是当前 OCR 模型的边界，不是参数问题。
