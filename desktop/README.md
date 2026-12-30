# 纸鸢看板 · ThreadKite Desktop 1.1

纸鸢看板是 Windows 本地会话管理工具，按项目汇总 Codex、Claude Code、Gemini CLI、Copilot CLI、OpenCode 和自定义事件。每张卡片对应一个会话，默认显示当前轮次的状态与最近一条文字进展。

桌面版使用 WPF 绘制界面，通过 Windows 自带的 SQLite 组件和本地日志读取会话。程序无需浏览器、WebView、Node.js 或本地 HTTP 服务。

[下载 Windows x64 便携包](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.1.0/ThreadKite-Desktop-1.1.0-win-x64.zip) · [更新记录与校验文件](https://github.com/Nominalmagician/threadkite/releases/tag/desktop-v1.1.0)

## 运行要求

- Windows 11 x64，.NET Framework 4.8 或更高版本，系统提供 `winsqlite3.dll`。
- 运行账户需要对相应的会话目录有读取权限。
- 解压后双击 `ThreadKite.exe`。主程序可以单独运行，无需管理员权限。安装了快捷方式时，也可从桌面或开始菜单打开「纸鸢看板」。

## 窗口和主题

| 操作 | 方法 |
| --- | --- |
| 选择主题 | 在「设置 → 外观」中选择「跟随系统」「浅色」或「深色」。 |
| 跟随系统 | 首次启动默认启用。程序读取 Windows 的应用模式。系统的任务栏与应用分别使用不同配色时，以应用模式为准。 |
| 快速切换 | 顶栏按钮显示目标主题。深色下点击太阳切换为浅色，浅色下点击月亮切换为深色。点击后固定所选主题。 |
| 恢复自动切换 | 在「设置 → 外观」或托盘右键菜单中重新选择「跟随系统」。 |
| 调整字号 | 进入「设置 → 外观 → 界面字号」，使用加减按钮在 80% 至 140% 之间调整，每次变化 5 个百分点。选择「还原」重置为 100%。 |
| 使用迷你窗口 | 单击标题栏的小窗图标，或按 `Ctrl+M`。图钉控制置顶。单击会话可展开主窗口并查看详情。 |
| 收进托盘 | 默认点击关闭按钮后继续在后台运行。可在「设置 → 窗口与看板」中关闭此行为。 |
| 再次打开 | 单击系统托盘中的纸飞机图标，或再次启动程序。Windows 可能将图标折叠到任务栏的隐藏图标菜单。 |
| 完全退出 | 右键单击托盘图标并选择「退出纸鸢看板」，或在看板内按 `Ctrl+Q`。 |

字号和主题在重启后保留。字号调整适用于总览、会话卡片、详情、设置和迷你窗口。卡片列数随可用空间和字号自动调整。程序不更改 Windows 配色，不注册全局快捷键，不添加开机启动项。

## 会话状态与操作

任务总览默认排除迁入的历史会话和已收好的轮次。单击顶部的状态统计可筛选当前范围，再次单击取消筛选。项目列表与「全部会话」可用于查找历史记录。

| 分类 | 判定依据 |
| --- | --- |
| 进行中 | 最近一轮仍在执行、排队或处于定时等待状态。 |
| 待回复 | 来源报告了尚未处理的明确问题。托盘图标显示红点。 |
| 需跟进 | 会话中断、失败、状态未知、运行中超过 15 分钟无新活动，或文字内容提示可能需要用户操作。推测出的请求标记为「待确认」。 |
| 已有结果 | 本轮结束、已有可见回复，或属于历史记录。「已有回复」只代表找到助手消息，无法据此判断整个任务已经完成。 |

- 单击会话打开详情。Codex 会话支持「在 Codex 中打开」，需要本机应用已注册 `codex://` 协议。
- 「标为已处理」只清除当前看板提醒，可在详情中撤销。需要答复时，在原编程助手中操作。
- 星标、个人备注和自定义标题按会话保存。清空自定义标题后恢复原始标题。
- 「收好」用于已结束且没有未处理问题的轮次。新一轮开始后，会话自动回到总览。
- 在「进展回顾」中可查看最近一小时、今天或近七天的文字更新。单击「记录查看时间」保存时间点，下次可选择「上次查看后」。
- 相关文件限于已识别项目目录中的常用文档与媒体文件。单击后在文件资源管理器中定位文件。程序不会执行会话中的命令。
- 在卡片、列表和分栏视图之间切换时，已选主题和星标不变。窗口过窄或只筛选一个状态时，分栏视图自动显示为卡片。

## 快捷键

| 按键 | 功能 |
| --- | --- |
| `Ctrl` + `+` 或 `Ctrl` + `-` | 放大或缩小字号，支持数字小键盘 |
| `Ctrl+0` | 将字号重置为 100% |
| `Ctrl+K` 或 `Ctrl+F` | 搜索会话、项目、最新摘要和备注 |
| `F5` | 立即重新读取数据 |
| `Ctrl+M` | 切换主窗口与迷你窗口 |
| `Ctrl+P` | 切换隐私模式 |
| `Ctrl+,` | 打开设置 |
| `Esc` | 关闭菜单或详情、清空搜索、退出设置页 |
| `Ctrl+Q` | 退出程序 |

## 数据来源

程序启动时自动检测本机目录。下表中的 `~` 表示当前用户的主目录。要覆盖默认位置，可在启动前设置对应的环境变量。已启动的实例需要完全退出后重新打开。

| 来源 | 默认读取位置 | 自定义路径 |
| --- | --- | --- |
| Codex | `~/.codex/state_*.sqlite`、`thread_history_*.sqlite`、可选队列及 `sessions` 日志 | `CODEX_HOME` |
| Claude Code | `~/.claude/projects/*/*.jsonl` | `CLAUDE_CONFIG_DIR` |
| Gemini CLI | `~/.gemini/tmp/*/chats/session-*.json` 或 `.jsonl` | `THREADKITE_GEMINI_HOME` |
| Copilot CLI | `~/.copilot/session-state/*/events.jsonl` | `COPILOT_HOME` |
| OpenCode | `~/.threadkite/opencode/*.json` | `THREADKITE_OPENCODE_DIR` 或显式指定经典 SQLite 数据库 `THREADKITE_OPENCODE_DB` |
| 自定义事件 | `~/.threadkite/events.jsonl` | `THREADKITE_FEED` |

可用 `THREADKITE_SOURCES` 指定启用的数据源，多个名称以英文逗号分隔。默认值为 `codex,claude,gemini,copilot,opencode,feed`。`THREADKITE_HOME` 可更改默认的 `~/.threadkite` 数据源目录。

自定义事件文件使用 UTF-8 编码，每行一个 JSON 对象。同一 `harness`、`id` 组合标识同一个会话，`turn` 标识轮次。`at` 可使用带时区的 ISO 8601 时间或 Unix 毫秒数。支持的状态为 `queued`、`running`、`waiting`、`reply`、`done`、`interrupted` 和 `failed`。`waiting` 需要提供 `question` 字段。

```json
{"harness":"BuildKit","id":"build-01","turn":"2","project":"示例项目","title":"编译客户端","status":"running","summary":"正在编译桌面模块","at":"2026-12-30T10:20:00+08:00"}
```

## 刷新与数据边界

窗口可见时，程序约每 12 秒读取一次数据。最小化或收进托盘后，间隔约为 60 秒。读取在后台执行，实际延时还取决于源程序写入日志的时间和磁盘负载。看板显示的是基于本机记录判断的状态，无法验证远程任务是否实际完成。

Codex 优先读取当前版本的会话数据库。数据库尚未索引的可见消息会从日志末尾补充。缺少数据库时尝试读取会话日志。文件型适配器通常选取各来源最近 120 个文件，超大日志只读取有限长度的尾部，较早的记录可能省略。各编程助手的本地格式可能随版本变化。

程序只读访问来源数据库。不会向原始会话写消息、修改 Windows 主题或将会话上传到远端。桌面版不启动网页服务器。

| 本机文件 | 用途 |
| --- | --- |
| `%LOCALAPPDATA%\ThreadKite\Desktop\state.dpapi` | 主题、字号、窗口、星标、备注、别名和查看记录 |
| `%LOCALAPPDATA%\ThreadKite\Desktop\catalog.dpapi` | 可选的本机项目名称和任务说明映射 |
| `%LOCALAPPDATA%\ThreadKite\Desktop\startup.log` | 仅在启动异常时写入错误类型和方法名 |

前两项使用当前 Windows 用户的 DPAPI 加密。首次运行时尝试读取已有网页版偏好，此后两版独立保存设置。隐私模式隐藏项目名称、标题、正文和备注，但仍显示会话数量、状态和更新时间。分享界面时建议使用 `--demo` 演示模式。

## 命令行选项

```powershell
.\ThreadKite.exe
.\ThreadKite.exe --tray
.\ThreadKite.exe --demo
```

`--tray` 仅启动托盘实例，不弹出主窗口。`--demo` 使用内置示例，不读取个人会话或持久化偏好。演示实例与正常实例相互独立。

## 故障排查

- **会话未出现**　检查是否选中了项目、来源或状态筛选器。切换到「全部会话」，清空搜索并按 `F5`。若仍未出现，检查数据源目录及读取权限。
- **配色未随 Windows 变化**　在「设置 → 外观」中选中「跟随系统」，检查 Windows 的应用模式。托盘后台检测可能有数秒延迟。
- **设置无法解密**　请使用保存设置的 Windows 账户。程序会保留无法读取的文件并停止覆盖。需要重置时，先完全退出并备份数据目录，再将 `state.dpapi` 重命名。
- **卸载**　完全退出后删除主程序和快捷方式。如需清除偏好，可另行删除上述桌面版数据目录。原始编程助手的会话目录和网页版设置不受影响。

## 更新与校验

从 [GitHub Releases](https://github.com/Nominalmagician/threadkite/releases) 下载便携包与 `SHA256SUMS.txt`。本版程序未做 Authenticode 签名。可使用 PowerShell 核对压缩包的 SHA-256 值。

```powershell
Get-FileHash .\ThreadKite-Desktop-1.1.0-win-x64.zip -Algorithm SHA256
```

更新前从托盘完全退出旧版，再替换 `ThreadKite.exe`。原有的主题、星标、备注等设置保留。由 1.0 升级时，新增的字号设置默认为 100%。

## 许可

MIT，参见 `LICENSE`。
