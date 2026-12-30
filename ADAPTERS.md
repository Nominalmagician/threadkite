# Connecting a harness

[English quickstart](README.md) · [中文快速上手](README.zh-CN.md) · [Privacy](SECURITY.md)

ThreadKite reads local files. It does not require an agent plugin, access token or background service. Default discovery uses the home directory of the account running Node. Use absolute paths when overriding locations.

## Locations

| ID for `--sources` | Default input | Override |
| --- | --- | --- |
| `codex` | `~/.codex/` | `CODEX_HOME` |
| `claude` | `~/.claude/projects/*/*.jsonl` | `CLAUDE_CONFIG_DIR` points to the parent of `projects` |
| `gemini` | `~/.gemini/tmp/*/chats/session-*.json` or `.jsonl` | `THREADKITE_GEMINI_HOME` points to the parent of `tmp` |
| `copilot` | `~/.copilot/session-state/*/events.jsonl` | `COPILOT_HOME` points to the parent of `session-state` |
| `opencode` | `~/.threadkite/opencode/*.json` | `THREADKITE_OPENCODE_DIR` for exports, `THREADKITE_OPENCODE_DB` for an optional database file |
| `feed` | `~/.threadkite/events.jsonl` | `THREADKITE_FEED` |

`THREADKITE_HOME` moves the default data folder for preferences, OpenCode exports and the custom feed. Keep it outside this repository. `THREADKITE_SOURCES` selects comma-separated source IDs. The `--sources` flag takes precedence. Set the same environment variables for the emitter and the server.

PowerShell example

```powershell
$env:THREADKITE_HOME = Join-Path $HOME ".threadkite"
$env:THREADKITE_SOURCES = "codex,claude,feed"
node threadkite.cjs --check
node threadkite.cjs
```

macOS or Linux example

```sh
export THREADKITE_HOME="$HOME/.threadkite"
export THREADKITE_SOURCES=codex,claude,feed
node threadkite.cjs --check
node threadkite.cjs
```

## Send events from any tool

An external runner can pipe **one UTF-8 JSON object** to `node threadkite.cjs emit`. Each successful call appends a local event. A writer that manages its own file may append newline-delimited JSON directly. Use a dedicated file and one serialized writer. Direct writers must provide `at` for reliable timestamps.

Run `node threadkite.cjs --sources feed` in one terminal. In another terminal, use PowerShell or a POSIX shell from the same checkout.

```sh
echo '{"harness":"runner","id":"release","turn":"1","project":"Cedar","title":"Build packages","status":"running","summary":"Compiling"}' | node threadkite.cjs emit
echo '{"harness":"runner","id":"release","turn":"1","status":"waiting","question":"Include the optional examples?"}' | node threadkite.cjs emit
echo '{"harness":"runner","id":"release","turn":"1","status":"done","summary":"Four packages built"}' | node threadkite.cjs emit
```

The same card moves from running to waiting to completed. Start the next run with `"turn":"2"` to keep the note and clear prior progress. A later event without a waiting state clears the old question. Use UTF-8 when piping non-ASCII text, for example `$OutputEncoding = [Text.UTF8Encoding]::new($false)` in Windows PowerShell.

| Field | Required | Meaning |
| --- | --- | --- |
| `id` | Yes | Opaque session key, unique within a harness |
| `status` | Yes | `queued`, `running`, `waiting`, `reply`, `done`, `interrupted` or `failed` |
| `harness` | No | Stable source label, defaults to `Custom` |
| `turn` | No | String identifying one run, defaults to `"1"` |
| `project`, `title` | No | Display labels, retained across updates |
| `summary` | No | A short, user-visible update. Keep tool arguments and secrets out |
| `question` | For `waiting` | A question for the operator |
| `at` | No | ISO 8601, epoch seconds or milliseconds. The emitter adds the current time when omitted |

`harness`, `id` and `turn` are strings matching `^[a-zA-Z0-9][a-zA-Z0-9_.:-]{0,95}$`. Use opaque, non-sensitive values. Unknown fields and commands are rejected. The text fields are abbreviated for display. Older events with timestamps earlier than the most recent recorded activity are ignored. Remove or rotate the feed only when no writer is active. The feed is a local journal and can contain sensitive text.

### Python integration

This example uses the standard library and runs from the checkout. Replace the sample summary with a short progress description you control.

```python
import json
import subprocess

event = dict(harness="pipeline", id="docs", turn="3", project="Atlas",
             status="done", summary="Checked 42 pages")
subprocess.run(
    ["node", "threadkite.cjs", "emit"],
    input=json.dumps(event).encode("utf-8"),
    check=True,
)
```

## Reader behavior

- **Codex** tries the latest numbered `state_*.sqlite` and `thread_history_*.sqlite`. It can merge a newer journal tail when the index supplies a byte offset. It falls back to `sessions/YYYY/MM/DD/rollout-*.jsonl`. Desktop-only fields can be absent. [Codex rollout recorder](https://github.com/openai/codex/blob/main/codex-rs/rollout/src/recorder.rs)
- **Claude Code** reads top-level project transcripts. It recognizes `AskUserQuestion` and a matching tool result without showing the result body. Nested worker transcripts are excluded. [Claude Code session storage](https://code.claude.com/docs/en/how-claude-code-works)
- **Gemini CLI** reads snapshots and replays journal metadata, message patches and rewinds. Project directories may be opaque, so some labels are shortened. [Session management](https://geminicli.com/docs/cli/session-management/) and [recording format](https://github.com/google-gemini/gemini-cli/blob/main/packages/core/src/services/chatRecordingService.ts)
- **Copilot CLI** reads persisted session events. A model turn ending can still leave tools running. Only a recognized task completion event marks the task completed. [CLI storage](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-config-dir-reference) and [agent loop](https://docs.github.com/en/copilot/how-tos/copilot-sdk/features/agent-loop)
- **OpenCode** expects a JSON object with `info` or `session` metadata and `messages` entries containing `info` and `parts`. Place one export per file in the export directory. Exports are snapshots. Re-export to update them. Check [the CLI command reference](https://opencode.ai/docs/cli/commands) for your version. If your export format differs, the custom feed is available.

For OpenCode versions supporting `session export`, use a session ID from `opencode session list`. The following example is for a POSIX shell with the default location.

```sh
mkdir -p "$HOME/.threadkite/opencode"
opencode session export YOUR_SESSION_ID > "$HOME/.threadkite/opencode/sample.json"
node threadkite.cjs --sources opencode --check
```

Direct database reading is opt-in. Set `THREADKITE_OPENCODE_DB` to an existing local SQLite file only if it uses the classic `session`, `message` and `part` tables. The adapter reads selected metadata and text parts from those tables. It never requests provider credentials. A schema mismatch is reported as a read error. Remove the override to return to exports only.

## Limits

- `--limit` accepts 1–500 and defaults to 120 recent files or sessions per source. Invalid, duplicate or nested records can reduce the number of cards. The custom feed keeps the newest sessions within the loaded tail.
- Journal readers normally use the last 8 MiB and retain a small header where applicable. A pending Codex desktop tail uses up to 32 MiB. Lines over 2 MiB and JSON snapshots over 16 MiB are skipped. Very long conversations can lose earlier context.
- The classic OpenCode reader takes the last 100 messages per session and up to 16 visible text parts per message. A card keeps up to 60 short updates and three previous turns.
- A source with no matching records can report zero sessions. `--check` exits with code 1 on detected read errors. Missing optional sources are normal.
- Running and quiet are activity estimates. Replied indicates a visible message without a definite completion signal. A recognized end marker completes only the current turn. Some Codex prompts are inferred from wording and marked as possible requests. A human must verify results in the original tool.

## Adding a reader

1. Add a source ID and root location in `sources.cjs`. Register a function receiving `(location, report, limit)` and returning `Session[]`.
2. Use `readers.cjs` for bounded JSON, JSONL or read-only SQLite access. Skip nested agents and hidden reasoning. Pass only user-visible text to `Session`.
3. Create a stable session ID. Use `start(turn, time, prompt)` for a new request, `say(text, time)` for visible progress, `ask(key, time, questions)` and `answered(key, time)` for questions. Send `end(status, time)` only for an explicit terminal signal. Times in the model use milliseconds.
4. Add synthetic tests to `adapters.test.cjs` for malformed records, state transitions and private fields. Run `node --test`. Do not commit live exports or sample session IDs from your own account.
