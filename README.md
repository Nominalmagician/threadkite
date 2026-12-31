# ThreadKite

[简体中文](README.zh-CN.md) · [Windows desktop](https://github.com/Nominalmagician/threadkite/releases/tag/desktop-v1.2.1) · [Adapter guide](ADAPTERS.md) · [Privacy](SECURITY.md) · [MIT](LICENSE)

ThreadKite groups local coding sessions by project, tool and status. Both the Windows desktop app and the web dashboard read local records from Codex, Claude Code, Gemini CLI, Copilot CLI, OpenCode and custom JSONL feeds.

## Windows desktop

[Portable x64 ZIP](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.2.1/ThreadKite-Desktop-1.2.1-win-x64.zip) · [Standalone EXE](https://github.com/Nominalmagician/threadkite/releases/download/desktop-v1.2.1/ThreadKite.exe) · [Release notes and checksums](https://github.com/Nominalmagician/threadkite/releases/tag/desktop-v1.2.1) · [Source](desktop/) · [中文使用说明](desktop/README.md)

Extract the archive and run `ThreadKite.exe` on Windows 11 x64 with .NET Framework 4.8 or later. The WPF app reads local records through Windows SQLite. It runs without a browser, Node.js or a local HTTP server. The desktop interface is in Simplified Chinese.

- Select a status in the overview to filter sessions. At the default text and card sizes, a 1280 × 832 window fits 16 cards in four rows.
- Open **外观** to preview a theme color, adjust the background tint, or select a font. Resize cards independently from 80% to 125%. **适合窗口** calculates a card size for the current results and window.
- The title bar shows the destination theme. Select the sun for light mode or the moon for dark mode. Choose **跟随系统** in Settings or the tray menu to resume following the Windows app theme.
- Use `Ctrl` with `+` or `-` to adjust text size from 80% to 140%. Press `Ctrl+0` to reset.
- Press `Ctrl+M` for the compact window and `Ctrl+Q` to quit. Closing the window keeps the app in the system tray by default.

[Dark preview](desktop/preview-dark.png) · [Light preview](desktop/preview-light.png) · [Appearance controls](desktop/preview-palette.png) · [Build instructions](desktop/BUILDING.md)

## Web dashboard

![ThreadKite showing ten fictional sessions, a request for input and recent activity](preview.png)

### Run the web dashboard

Use [Node.js 24 or newer](https://nodejs.org/) and a modern browser. No package install, API key or dashboard account is required.

```sh
git clone https://github.com/Nominalmagician/threadkite.git
cd threadkite
node threadkite.cjs --demo
```

The demo opens [127.0.0.1:42318](http://127.0.0.1:42318/) with ten fictional sessions. It reads no agent logs and keeps notes in memory. Stop it with **Ctrl+C**.

For your own sessions, run these commands from the same directory.

```sh
node threadkite.cjs --check
node threadkite.cjs
```

The first command prints source counts and read errors without conversation text. The second opens [127.0.0.1:42317](http://127.0.0.1:42317/). Keep the terminal open while you use the board. On Windows, double-click `start.cmd` for the live board. You can also [download the ZIP](https://github.com/Nominalmagician/threadkite/archive/refs/heads/main.zip) and extract it before starting.

## A review routine

1. **Before a break**, open **Catch up** and select **Mark all read**. This records a review point across all sources. When you return, select **Since review** or **1 hour**.
2. **Triage questions** in **Needs attention**. Reply in the original tool. **Mark reviewed** only clears the local reminder. Codex links require a desktop app that handles `codex://`.
3. **Follow the work.** Filter by project, harness or status. Switch between cards, a compact list and Kanban columns. Search titles, messages and notes with **Ctrl/⌘ K**.
4. **Leave a next step.** Rename a card, star it or add a note. File away a reviewed result. A new turn or a change to the recorded result brings it back.

The overview includes the last seven days, ongoing work, starred sessions and notes. **All sessions** includes older records within the read limit. The board refreshes every ten seconds while visible and on return to the tab. The language switch is at the bottom of the sidebar.

## What the board can read

| Source | Input | Signals |
| --- | --- | --- |
| Codex | Local desktop indexes and CLI rollout journals | Turns, visible updates, questions, child progress and some file links |
| Claude Code | Project transcripts | Requests, replies, `AskUserQuestion` and stop reasons |
| Gemini CLI | Chat snapshots and journals | Visible messages, changes and rewinds |
| Copilot CLI | Session events | Tool activity, replies, errors and explicit task completion |
| OpenCode | Session JSON exports or an opt-in classic SQLite database | Text parts, finish reasons and errors |
| Other tools | A local JSONL event feed | Explicit status, summary and questions |

These are independent, best-effort readers. Codex was checked with a local desktop installation. The remaining formats are covered by synthetic fixtures. A harness update can change its local format. See [adapter setup, file locations and examples](ADAPTERS.md).

**Running** is inferred from activity. **Quiet** means a running session has had no recorded activity for 15 minutes. **Replied** means visible text was found without a confirmed end signal. **Completed** refers to the latest turn. Check the result before treating a project as finished.

## Choose your sources

```sh
node threadkite.cjs --sources codex,claude --limit 60
node threadkite.cjs --sources feed --port 43100 --no-open
node threadkite.cjs --help
```

The default is up to 120 recent files or sessions **per source**. Use `--sources` to limit what is read. The sidebar filter changes what is shown after reading.

To add a custom run, send a single JSON object on standard input from another terminal. The next refresh picks it up.

```sh
echo '{"harness":"runner","id":"build-7","turn":"1","project":"Cedar","status":"running","summary":"Checking packages"}' | node threadkite.cjs emit
```

## Privacy and troubleshooting

ThreadKite binds to `127.0.0.1` and needs no cloud service. Agent data is read locally. Notes, stars and review state live in `~/.threadkite/preferences.sqlite` by default. The eye button hides text on screen. Real session excerpts can contain confidential information. **Use `--demo` for screenshots and public issues.** See [the privacy and security notes](SECURITY.md) before sharing anything.

- **Empty board** — open **Sources & guide**, run `--check`, verify the configured paths and check **All sessions**. Running in a container, WSL or another account changes the home directory.
- **Port busy** — select a different `--port`. With `--no-open`, open the exact loopback address printed in the terminal.
- **SQLite warning** — some Node versions report `node:sqlite` as experimental. If it is unavailable, check `node --version` and use a standard Node.js 24+ distribution.
- **Missing or partial records** — the readers use bounded tails and omit nested sessions, large records and unsupported formats. Check the [limits](ADAPTERS.md#limits).

## Development

Run `node --test` from the repository root. Tests use generated fixtures and temporary directories. [Adding a reader](ADAPTERS.md#adding-a-reader) explains the session model. Contributions should use fictional examples.

Released under the [MIT License](LICENSE). ThreadKite is an independent project.
