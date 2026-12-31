# Privacy and security

ThreadKite is designed for one person on a trusted computer. Treat the live board, data folder and browser session as private.

## Windows desktop app

The WPF app reads local agent databases and journals without starting an HTTP listener. It stores settings, review markers, notes and aliases in `%LOCALAPPDATA%\ThreadKite\Desktop\state.dpapi`. An optional `catalog.dpapi` contains local project mappings. Windows DPAPI protects these files for the current user. Programs running as that same user can still access them.

On first run, the app can import existing board preferences. It leaves the original files intact. Later changes in the two editions are independent. The privacy toggle masks on-screen text while leaving counts and times visible. Use `ThreadKite.exe --demo` for screenshots. The release previews show synthetic records only.

Preview builds keep their own settings in `%LOCALAPPDATA%\ThreadKite\DesktopPreview`. On first run, the preview copies existing desktop preferences and uses the same read-only session sources and project mappings.

Check the SHA-256 digest in each [release](https://github.com/Nominalmagician/threadkite/releases) before running a downloaded binary. Desktop 1.2.1 does not have an Authenticode signature.

## What the web dashboard stores on disk

- Agent journals, exports and databases are read locally. SQLite readers request read-only access. The board does not send prompts, approve actions or write to an agent's own session store.
- `~/.threadkite/preferences.sqlite` stores board titles, notes, stars, question review markers and review state. This data is **unencrypted**. Browser storage holds interface preferences such as language and display mode.
- The optional `emit` command appends to `~/.threadkite/events.jsonl`. OpenCode exports are also local files. Keep these files in a private directory outside the checkout. Review backup and folder-sync settings on your computer.
- `--demo` uses fictional sessions and an in-memory preference store. UI preferences can persist in the browser. The repository previews use only the demo.
- To reset local preferences, stop ThreadKite and move `preferences.sqlite` to a private backup location. Agent transcripts and custom events are separate from these preferences.

## What the browser sees

The board serves a local projection that includes project labels, message excerpts, status, optional session identifiers and file names. It excludes raw tool output and reasoning blocks where those fields are recognized. A small set of patterns masks common credentials and paths. **This cannot guarantee anonymization.** Names, internal details and private data may still appear in ordinary text.

The eye button is a visual mask. The local API still supplies session information. Never publish the API response, browser trace, storage files or a live screenshot. Reproduce problems with invented values using `--demo` or an isolated test feed.

## Network boundary

The CLI listens only on `127.0.0.1`. The browser UI uses local assets, no analytics and no remote fonts. Host and origin checks, same-origin headers, a restrictive content policy and a per-start write key reduce accidental access from other sites. Other processes on the machine may still be able to read the local API. The board does not authenticate local users.

- Use `--sources` to control which sources are read. UI filters only change what is displayed.
- Avoid port forwarding, public tunnels, reverse proxies and shared machines. Keep browser extensions and configured source folders within your trust boundary.
- `codex://` links ask the desktop app to open a session. File actions ask the operating system to reveal an existing, permitted file in the recorded workspace. The browser cannot supply arbitrary paths. Use only trusted session data.
- Do not submit credentials, private file paths or transcript dumps in issues. If private vulnerability reporting is available for the repository, use that for sensitive reports. Otherwise, share only a minimal, non-sensitive description and ask for a private contact channel.

## 中文摘要

请仅在可信的单用户电脑上运行。看板会在本机读取会话摘要，备注和自定义事件以明文保存在本地数据目录。来源筛选只影响显示，限制读取范围请用 `--sources`。眼睛按钮只负责屏幕遮挡，文本过滤无法保证去除所有敏感内容。请勿转发端口、公开本机 API 响应或上传真实记录。公开截图请用 `--demo`，反馈问题请使用虚构样本。
