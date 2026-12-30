# Privacy Policy / 隐私政策

**SnapText** — 屏幕取字软件 / on-screen text grabber
Effective date / 生效日期：2026-12-17 (updated / 更新：2026-12-30)
Applies to / 适用范围：SnapText 0.2.0 (the release distributed via winget) and later builds on `main`; where behaviour differs between 0.2.0 and newer builds, both are noted. / 适用于通过 winget 分发的 SnapText 0.2.0 及 `main` 上的后续构建；0.2.0 与较新版本行为有差异处，均已分别注明。

---

## English

SnapText is a local, offline Windows utility. It does not operate any servers and makes no network connections. This policy describes what the software handles on your own computer, where it is stored, how long it is kept, and how you can delete it.

### 1. No collection, no transmission

- SnapText does **not** collect, transmit, upload, sell or share any data.
- There is **no telemetry, no analytics, no crash reporting, no account system, and no cloud OCR**.
- All recognition runs locally with bundled models. The software works with the network disconnected.

### 2. What the software processes, where it is stored, and how long it is kept

| Data | When | Where | Retention / deletion |
|---|---|---|---|
| Screen content | Only when you trigger a grab (hotkey, tray icon, or CLI). Captured into memory, recognized, then discarded. | Memory only | Not persisted, unless you enable the optional screenshot saving described below |
| Recognized text | Written to the clipboard so you can paste it | Windows clipboard | Managed by Windows / your clipboard tools |
| Grab history (optional, on by default) | Every successful grab appends one record | `%LOCALAPPDATA%\SnapText\history.jsonl` (plain text) | At most 200 entries; oldest removed automatically. Turn off in Settings, or clear anytime from the tray menu (Recent grabs → Clear history) or the history search panel; deleting the file also works |
| Logs | Operational events while the app runs | `%LOCALAPPDATA%\SnapText\logs\app-yyyyMMdd.log` (plain text; may contain fragments of grabbed text, e.g. an opened URL) | **v0.2.0:** kept until you delete them — this release does not remove old logs automatically. **Newer builds (0.3.0 and later on `main`):** logs older than 30 days are deleted automatically. You can delete the log files at any time |
| Settings | When you change a setting | `%LOCALAPPDATA%\SnapText\settings.json` | Kept until you delete it |
| Screenshots (optional, off by default) | Only if you enable "Also save screenshot as PNG" | `Pictures\SnapText\yyyyMMdd-HHmmss.png` | Kept until you delete them |
| Run-at-login entry (optional, off by default) | Only if you enable "Start with Windows" | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\SnapText` | Removed when you turn the option off |

### 3. Clipboard

SnapText writes recognized text to the clipboard when you grab. Immediately after writing, it reads the clipboard back to verify that the write succeeded. It does **not** monitor, log, or collect clipboard contents at any other time.

### 4. Network

The application itself performs no network requests. If a grabbed text contains a link and you click the **Open link** button, the link is opened in your browser (or the program you chose in Settings) at your explicit action — that is your browser's normal network access, not SnapText's. Installing the app through a package manager (such as winget) downloads the package via that package manager, not via SnapText.

### 5. Third parties

No data is shared with any third party. The bundled OCR models and libraries are open source; they run locally and do not transmit data.

### 6. Your controls

- Turn **Save grab history** off in Settings (stops recording immediately).
- Clear history from the tray menu (Recent grabs → Clear history) or the history search panel.
- Keep **Also save screenshot as PNG** off (the default) to avoid writing screenshots.
- Turn **Start with Windows** off to remove the run-at-login entry.
- Uninstall: exit SnapText from the tray menu, delete the program folder, and delete `%LOCALAPPDATA%\SnapText` (settings, logs, history). Screenshots in `Pictures\SnapText`, if any, are deleted by you.

### 7. Changes and contact

Any change to this policy will be published in this file in the public repository. Questions about privacy can be raised via GitHub Issues: https://github.com/Linmman/SnapText/issues

---

## 中文

SnapText 是一款本地离线的 Windows 小工具，不运营任何服务器，也不发起任何网络连接。本政策说明软件在你自己的电脑上处理哪些数据、存放在哪里、保留多久，以及如何删除。

### 一、不收集、不传输

- SnapText **不收集、不上传、不出售、不共享**任何数据。
- **没有遥测、没有统计、没有崩溃上报、没有账号系统、没有云端识别**。
- 全部识别都在本机用随程序分发的模型完成，断网也能正常使用。

### 二、软件处理的数据、存放位置与保留期限

| 数据 | 何时产生 | 存放位置 | 保留与删除 |
|---|---|---|---|
| 屏幕画面 | 仅在你触发取字时（热键、托盘图标或命令行）。截取到内存、识别后即丢弃 | 仅内存 | 不落盘（除非你开启下文的可选截图保存） |
| 识别出的文字 | 写入剪贴板供你粘贴 | Windows 剪贴板 | 由 Windows 与你自己的剪贴板工具管理 |
| 取字历史（可选，默认开启） | 每次成功取字追加一条记录 | `%LOCALAPPDATA%\SnapText\history.jsonl`（明文） | 最多 200 条，超出自动删最旧的；可在设置里关闭记录，或随时在托盘菜单「最近取字 → 清空历史」、历史搜索面板清空；直接删除该文件亦可 |
| 日志 | 软件运行中的运行事件 | `%LOCALAPPDATA%\SnapText\logs\app-yyyyMMdd.log`（明文；可能包含取到的文字片段，例如打开的网址） | **v0.2.0：** 保留至你手动删除——该版本不会自动清理旧日志。**较新构建（0.3.0 及 `main` 后续版本）：** 超过 30 天的日志自动删除。可随时手动删除日志文件 |
| 设置 | 修改设置时 | `%LOCALAPPDATA%\SnapText\settings.json` | 保留至你删除 |
| 截图（可选，默认关闭） | 仅当你开启「同时把截图保存为 PNG」 | `图片\SnapText\yyyyMMdd-HHmmss.png` | 保留至你删除 |
| 开机自启项（可选，默认关闭） | 仅当你开启「开机自动启动」 | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\SnapText` | 关闭选项时移除 |

### 三、剪贴板

SnapText 在你取字时把识别出的文字写入剪贴板；写入后会立即读回一次，确认写入成功。除此之外不会监控、记录或收集剪贴板内容。

### 四、网络

软件本身不发起任何网络请求。如果取到的文字包含链接、并且你点击了提示条上的「打开链接」按钮，链接会在你的浏览器（或你在设置里指定的程序）中打开——那是浏览器自身的网络访问，不是 SnapText 的行为。通过 winget 等包管理器安装时，下载安装包的是包管理器，也不是 SnapText。

### 五、第三方

不会向任何第三方提供数据。随程序分发的识别模型与第三方库均为开源组件，在本机运行、不传输数据。

### 六、你的控制方式

- 在设置里关闭「保存取字历史」，立即停止记录。
- 在托盘菜单「最近取字 → 清空历史」或历史搜索面板里清空历史。
- 保持「同时把截图保存为 PNG」关闭（默认），就不会写入截图。
- 关闭「开机自动启动」，即移除自启项。
- 卸载：从托盘菜单退出 SnapText，删除程序文件夹，并删除 `%LOCALAPPDATA%\SnapText`（配置、日志、历史）；`图片\SnapText` 中若有截图请自行删除。

### 七、变更与联系

本政策的任何变更都会在本仓库的此文件中发布。隐私相关问题可通过 GitHub Issues 反馈：https://github.com/Linmman/SnapText/issues
