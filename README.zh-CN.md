# ThreadKite · 纸鸢看板

[English](README.md) · [适配与事件格式](ADAPTERS.md) · [隐私说明](SECURITY.md) · [MIT 许可](LICENSE)

同时跑着多个编程助手时，把会话放到一张本地看板里。回来先看谁在等你答复、哪些任务长时间没有动静，再检查已经交付的结果。

![纸鸢看板分栏视图，使用虚构的演示项目与任务](preview-zh.png)

## 一分钟试用

准备 [Node.js 24 或更高版本](https://nodejs.org/zh-cn) 和现代浏览器。无需安装 npm 依赖，也不需要提供 API 密钥。

```sh
git clone https://github.com/Nominalmagician/threadkite.git
cd threadkite
node threadkite.cjs --demo
```

演示版会打开 [127.0.0.1:42318](http://127.0.0.1:42318/)，显示十条虚构任务。它不会读取编程助手的记录，演示备注随服务停止而清空。按 **Ctrl+C** 停止服务。

要看自己的任务，在同一目录执行以下两条命令。

```sh
node threadkite.cjs --check
node threadkite.cjs
```

第一条命令只列出来源、数量和读取情况，方便排查问题。第二条命令打开 [127.0.0.1:42317](http://127.0.0.1:42317/)。使用期间请保持终端窗口打开。

**Windows 用户**也可以[下载 ZIP](https://github.com/Nominalmagician/threadkite/archive/refs/heads/main.zip)，解压后双击 `start.cmd` 直接进入本机看板。浏览器语言为中文时默认显示中文，也可以在侧栏底部切换界面语言。

## 吃完饭回来，先看哪些任务

1. **离开前**，打开「离开后回顾」，点「全部标为已读」。这会记录一个回顾时间。回来选择「上次回顾后」，忘了标记也能直接选「近一小时」。
2. **先处理问题**。在「待我处理」中查看提问，回到原工具作答。「标记已处理」只更新本机提醒。Codex 的「原会话」按钮需要系统已注册 `codex://` 协议。
3. **再看进度**。点击顶部数字按状态筛选，或按来源、项目过滤。可以在卡片、列表、分栏看板之间切换。用 **Ctrl/⌘ K** 搜索标题、消息和备注。
4. **记录下一步**。给重要任务加星、修改本机标题或写备注。验收后点「收好本轮」。新一轮开始或记录到结果变化时，任务会重新出现。

总览以最近七天的任务为主，保留仍在进行、有星标或备注的会话。更早的记录可在「全部会话」中查找，受每个来源读取上限约束。页面可见时每十秒刷新一次，切回标签页时也会同步。

## 支持的工具

| 来源 | 读取方式 | 目前识别的内容 |
| --- | --- | --- |
| Codex | 桌面端本机索引、CLI 会话日志 | 轮次、进度、问题、子任务、部分交付文件 |
| Claude Code | 项目目录下的 JSONL | 消息、提问工具、结束原因 |
| Gemini CLI | JSON 快照或 JSONL 日志 | 可见消息、批量修改和撤回 |
| Copilot CLI | 每个会话的事件日志 | 工具活动、回复、失败和明确的完成事件 |
| OpenCode | 导出的 JSON 或手动指定的经典 SQLite 数据库 | 文本、结束原因和错误 |
| 其他工具 | 自定义 JSONL 事件 | 主动上报状态、摘要和待答复问题 |

Codex 已用桌面端本地记录验证。其余适配器使用合成样本测试，助手升级后本地格式可能变化。详见[各来源路径、格式和接入方法](ADAPTERS.md)。

「进行中」来自记录推断。持续 15 分钟没有新活动会显示「较久无更新」。「已回复」表示读到了文字，尚无明确结束信号。「本轮完成」表示当前轮次结束，项目是否验收由你决定。

## 只接入需要的来源

```sh
node threadkite.cjs --sources codex,claude --limit 60
node threadkite.cjs --sources feed --port 43100 --no-open
node threadkite.cjs --help
```

默认每个来源最多查看 120 个近期文件或会话。启动参数 `--sources` 决定实际读取哪些来源，侧栏筛选只改变显示范围。

其他 harness 也可以通过命令行写入一条本机事件。在 PowerShell 或常见 Unix 终端里执行以下示例，下次刷新就能看到新增的示例任务。

```sh
echo '{"harness":"runner","id":"build-7","turn":"1","project":"Cedar","status":"running","summary":"Checking packages"}' | node threadkite.cjs emit
```

## 隐私与常见问题

看板仅监听 `127.0.0.1`，不需要云端服务。默认将备注、星标、别名和回顾状态写入 `~/.threadkite/preferences.sqlite`。眼睛按钮只负责屏幕遮挡，真实摘要可能包含敏感内容。**公开截图和反馈请使用 `--demo` 演示模式。** 更多边界见[隐私与安全说明](SECURITY.md)。

- **没有任务**。查看「数据源与使用说明」、运行 `--check`，再到「全部会话」中查找。WSL、容器和不同系统账号的用户目录可能不同。
- **端口被占用**。用 `--port` 换一个端口。用 `--no-open` 启动时，在浏览器打开终端打印的完整本机地址。
- **看到 SQLite 提示**。部分 Node 版本会提示 `node:sqlite` 仍为实验性功能。若模块不可用，请检查 `node --version`，使用完整的 Node.js 24+ 发行版。
- **进度不完整**。为限制资源消耗，较大的日志只读末尾，部分超大记录、嵌套会话和未知格式会被跳过。见[读取限制](ADAPTERS.md#limits)。

## 开发

在仓库根目录运行 `node --test`。测试会自动创建虚构数据和临时目录。新增适配器可参考[接入说明](ADAPTERS.md#adding-a-reader)。提交测试或截图前请确认其中没有真实项目数据。

本项目独立开发，采用 [MIT 开源许可](LICENSE)。
