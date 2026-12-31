# ThreadKite · 纸鸢看板

[English](README.md) · [Windows 桌面版](https://github.com/Nominalmagician/threadkite/releases/tag/desktop-v1.2.1) · [下载源码](https://github.com/Nominalmagician/threadkite/archive/refs/heads/main.zip) · [适配器文档](ADAPTERS.md) · [安全说明](SECURITY.md)

ThreadKite 用于集中跟踪多个 AI 编程助手的本地会话。看板从会话日志和本地数据库中读取记录，按项目、工具和状态展示任务进度、待答复的问题及执行结果。可选择 Windows 桌面版或网页版。

内置 Codex、Claude Code、Gemini CLI、Copilot CLI 和 OpenCode 适配器。其他工具可通过 JSONL 事件文件接入。

## Windows 桌面版

[下载 Windows x64 便携包](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.2.1/ThreadKite-Desktop-1.2.1-win-x64.zip) · [单文件 EXE](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.2.1/ThreadKite.exe) · [校验文件](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.2.1/SHA256SUMS.txt) · [使用说明](desktop/README.md) · [构建与测试](desktop/BUILDING.md)

在 Windows 11 x64 上解压便携包，双击 `ThreadKite.exe`。桌面版使用 WPF 和 Windows 自带的 SQLite 组件，需要 .NET Framework 4.8 或更高版本。无需浏览器、Node.js 或本地 HTTP 服务。

- 单击总览栏中的状态可筛选会话。默认字号和卡片大小下，1280 × 832 逻辑像素的窗口可显示四行共 16 张卡片。
- 在「外观」中选择预设配色或输入十六进制色值，可实时预览主题色、底色浓度和字体。卡片大小可在 80% 至 125% 之间单独调整。选择「适合窗口」可根据当前窗口和筛选结果计算卡片大小。
- 「设置 → 外观」支持跟随系统、浅色和深色。深色时点击顶栏的太阳切换到浅色，浅色时点击月亮切换到深色。
- 界面字号可在 80% 至 140% 之间调整。使用 `Ctrl` 加 `+` 或 `-` 调整，`Ctrl+0` 还原。
- `Ctrl+M` 切换迷你窗口，`Ctrl+Q` 退出。默认关闭窗口后驻留系统托盘。

![纸鸢看板 Windows 桌面版深色主题，使用 16 个模拟会话展示总览栏和四行卡片。](desktop/preview-dark.png)

[浅色主题预览](desktop/preview-light.png) · [调色盘与卡片大小设置](desktop/preview-palette.png)

下文介绍网页版的运行方式、参数和存储位置。桌面版的配置和快捷键见[桌面版使用说明](desktop/README.md)。

## 网页版安装与启动

运行看板需要 [Node.js 24 或更高版本](https://nodejs.org/zh-cn) 和现代浏览器。服务端仅使用 Node.js 内置模块，无需安装第三方依赖或配置 API 密钥。

### 命令行启动

```sh
git clone https://github.com/Nominalmagician/threadkite.git
cd threadkite
node threadkite.cjs
```

启动后，浏览器自动打开 [http://127.0.0.1:42317/](http://127.0.0.1:42317/)。服务在当前终端运行，按 `Ctrl+C` 停止。再次启动时，在项目根目录执行 `node threadkite.cjs` 即可。

Windows 用户也可[下载 ZIP 压缩包](https://github.com/Nominalmagician/threadkite/archive/refs/heads/main.zip)，解压后双击 `start.cmd` 启动。运行期间需保持命令行窗口打开。

### 演示模式

```sh
node threadkite.cjs --demo
```

演示模式使用模拟会话，不读取本机编程助手的记录。默认地址为 [http://127.0.0.1:42318/](http://127.0.0.1:42318/)。演示中的备注、星标和已读状态仅保存在内存中，服务停止后清空。

## 数据源配置

启动时，ThreadKite 按下表中的路径查找会话记录。`~` 表示运行 Node.js 的用户主目录。更改环境变量后需重启服务。

| 数据源 | `--sources` 标识 | 默认读取位置 | 环境变量 |
| --- | --- | --- | --- |
| Codex 桌面版及 CLI | `codex` | `~/.codex/` 下的 SQLite 索引和 `sessions/` 日志 | `CODEX_HOME` |
| Claude Code | `claude` | `~/.claude/projects/*/*.jsonl` | `CLAUDE_CONFIG_DIR` |
| Gemini CLI | `gemini` | `~/.gemini/tmp/*/chats/` 下的会话 JSON 和 JSONL 文件 | `THREADKITE_GEMINI_HOME` |
| Copilot CLI | `copilot` | `~/.copilot/session-state/*/events.jsonl` | `COPILOT_HOME` |
| OpenCode | `opencode` | `~/.threadkite/opencode/*.json` | `THREADKITE_OPENCODE_DIR` |
| 自定义事件 | `feed` | `~/.threadkite/events.jsonl` | `THREADKITE_FEED` |

- Codex、Claude Code、Gemini CLI 和 Copilot CLI 的环境变量指向各自的配置根目录。例如，`CLAUDE_CONFIG_DIR` 应指向包含 `projects` 的目录。
- OpenCode 默认读取导出的会话快照。要查看后续进展，需重新导出会话，或将 `THREADKITE_OPENCODE_DB` 设为兼容的 SQLite 数据库文件的完整路径。

以下命令仅加载 Codex 和 Claude Code 的记录，每个来源最多读取 60 个近期文件或会话。

```sh
node threadkite.cjs --sources codex,claude --limit 60
```

`--sources` 控制实际读取的数据源。侧栏中的「来源」筛选仅改变当前页面的显示范围。

Codex 桌面版已通过本机实际会话验证，其他适配器使用模拟数据测试。不同版本的日志格式可能存在差异。各适配器支持的事件、数据库结构和读取限制见[适配器文档](ADAPTERS.md)。

## 看板操作

![ThreadKite 分栏视图，按进行中、待处理和已有结果分组。截图使用模拟数据。](preview-zh.png)

| 功能 | 操作与行为 |
| --- | --- |
| 任务总览 | 显示近七天的会话，以及仍在进行、待答复、已加星标或有备注的会话。可在卡片、列表和分栏视图之间切换。 |
| 筛选与搜索 | 按项目、来源或状态筛选。按 `Ctrl+K`（macOS 为 `⌘K`）搜索标题、项目、消息和备注。 |
| 会话详情 | 点击卡片查看本轮目标、最近进展和历史记录。部分 Codex 会话还可查看子任务、定位交付文件或跳转到原会话。 |
| 待答复问题 | 点击「等我答复」查看待处理的问题。「标记已处理」仅更新看板中的提醒，实际答复需在原工具中提交。 |
| 进度回顾 | 在「离开后回顾」中按近一小时、今天或近七天查看更新。选择「全部来源」后可点击「全部标为已读」，下次通过「上次回顾后」查看新增进展。 |
| 会话整理 | 支持星标、修改看板标题和保存备注。「收好本轮」将当前结果移出总览。会话开始新一轮或结果更新后，卡片会重新显示。 |

页面处于前台时，每 10 秒刷新一次。切回看板标签页时会立即刷新。界面语言可在侧栏底部切换。

## 状态判定

每张卡片对应一个会话，状态由最近一轮的记录决定。不同工具提供的状态信息有所差异。

| 状态 | 判定依据 |
| --- | --- |
| 排队中 | 数据源中有尚未执行的请求。 |
| 进行中 | 已记录任务开始或执行活动，尚未收到结束信号。 |
| 等我答复 | 检测到尚未处理的提问。根据消息措辞推断的请求会标为「可能待答复」。 |
| 等待唤醒 | Codex 记录了计划唤醒时间，当前仍处于等待期。 |
| 较久无更新 | 进行中的会话连续 15 分钟没有新活动。仅凭这一状态无法判断任务是否失败。 |
| 已回复 | 已收到助手的文字回复，尚未确认本轮结束。 |
| 本轮完成 | 已收到本轮结束信号。该状态不保证测试通过或交付结果符合要求。 |
| 已中断 / 失败 | 数据源记录了中断、取消或执行错误。 |
| 状态未知 | 现有记录不足以判断当前进度。 |

## 命令行参数

| 参数 | 默认值 | 说明 |
| --- | --- | --- |
| `--sources <列表>` | 全部数据源 | 多个标识用英文逗号分隔。命令行参数优先于环境变量 `THREADKITE_SOURCES`。 |
| `--limit <数量>` | `120` | 每个数据源的读取上限，取值范围为 1–500。 |
| `--port <端口>` | `42317` | 指定本机端口。演示模式默认使用 `42318`。 |
| `--no-open` | 关闭 | 启动服务时不自动打开浏览器。 |
| `--demo` | 关闭 | 使用内置模拟数据。 |
| `--check` | 关闭 | 列出数据源、会话数量、记录格式和读取错误数后退出，不输出对话正文。 |
| `-h`、`--help` | — | 显示命令行帮助。 |

## 接入自定义任务

`emit` 子命令从标准输入读取一个 UTF-8 编码的 JSON 对象，并将事件追加到本地文件。看板需启用 `feed` 数据源。

以下 PowerShell 示例依次写入同一任务的开始和完成事件。

```powershell
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

'{"id":"docs","turn":"1","title":"文档链接检查","status":"running","summary":"已检查 42 页，共 50 页"}' | node threadkite.cjs emit

'{"id":"docs","turn":"1","status":"done","summary":"检查完成，发现 3 个失效链接"}' | node threadkite.cjs emit
```

- `id` 和 `status` 为必填字段。`harness` 与 `id` 共同标识一个会话，`turn` 区分同一会话的不同轮次。
- `status` 可取 `queued`、`running`、`waiting`、`reply`、`done`、`interrupted` 或 `failed`。状态为 `waiting` 时还需提供 `question`。
- 事件默认写入 `~/.threadkite/events.jsonl`。`emit` 与看板服务需使用相同的事件文件路径。完整字段定义及 Python 示例见[自定义事件格式](ADAPTERS.md#send-events-from-any-tool)。

## 数据存储与隐私

- 服务仅监听 `127.0.0.1`。ThreadKite 以只读方式访问编程助手的会话记录，不向助手发送指令。
- 看板标题、星标、备注及回顾状态默认保存在 `~/.threadkite/preferences.sqlite`。可通过 `THREADKITE_HOME` 更改数据目录，目录须位于源码目录之外。
- 备注和自定义事件以明文保存在本机。界面中的隐藏按钮仅遮挡屏幕内容。公开截图或提交问题报告时，请使用 `--demo` 模式。详见[安全说明](SECURITY.md)。

## 故障排查

| 现象 | 排查方法 |
| --- | --- |
| 未显示预期会话 | 在「全部会话」中搜索，运行 `node threadkite.cjs --check` 核对读取结果。使用 WSL、容器或其他系统账号时，检查数据源路径是否可访问。 |
| 检查结果显示 `not found` | 对应目录或文件不存在。未使用的数据源可忽略，已安装的工具需核对路径配置。 |
| 会话历史不完整 | 使用 `--limit` 调高会话数量上限。大型日志只读取末尾的部分记录，调高此参数不会增加单个文件的读取长度。详见[读取限制](ADAPTERS.md#limits)。 |
| 端口被占用 | 运行 `node threadkite.cjs --port 43100`，使用终端输出的新地址访问看板。 |
| 无法加载 `node:sqlite` | 运行 `node --version`，确认使用 Node.js 24 或更高版本。部分版本会显示实验性功能警告，该警告本身不影响启动。 |

## 开发与许可

在项目根目录运行 `node --test`。测试使用临时目录和模拟数据。新增数据源的实现步骤见[适配器开发指南](ADAPTERS.md#adding-a-reader)。

本项目采用 [MIT 许可证](LICENSE)。
