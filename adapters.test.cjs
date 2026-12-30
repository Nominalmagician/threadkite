'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const { DatabaseSync } = require('node:sqlite');
const os = require('node:os');
const path = require('node:path');
const fs = require('node:fs');
const { snapshot, settings } = require('./sources.cjs');
const { Session, clean, safeFile, MINUTE, textParts } = require('./model.cjs');
const { lines } = require('./readers.cjs');
const { checkEvent, appendEvent, runtimePath } = require('./feed.cjs');
const { applyEvents } = require('./codex.cjs');

const now = Date.UTC(2026, 3, 6, 14);
const at = (n) => new Date(now + n * 1000).toISOString();
function fixture(t) {
  const tmp = path.resolve(os.tmpdir());
  const home = fs.mkdtempSync(path.join(tmp, 'threadkite-test-'));
  t.after(() => {
    if (path.dirname(home) === tmp && path.basename(home).startsWith('threadkite-test-'))
      fs.rmSync(home, { recursive: true, force: true });
  });
  const cfg = settings({}, {}, home);
  function file(relative, content) {
    const name = path.join(home, relative);
    fs.mkdirSync(path.dirname(name), { recursive: true });
    fs.writeFileSync(
      name,
      Array.isArray(content) ? content.map((r) => JSON.stringify(r)).join('\n') + '\n' : content
    );
    return name;
  }
  function get() {
    const { payload } = snapshot(cfg, now + 60000);
    assert.ok(!JSON.stringify(payload).includes('NEVER_EXPOSE'));
    assert.ok(!JSON.stringify(payload).includes(JSON.stringify(home).slice(1, -1)));
    return payload;
  }
  return { home, cfg, file, get };
}

test('demo ignores local sources, has no artifact handles, and does not create a data folder', (t) => {
  const { home, file } = fixture(t);
  file('.claude/projects/hidden/local.jsonl', '{');
  const cfg = settings({ demo: true }, { THREADKITE_SOURCES: 'invalid' }, home);
  const { payload, allowReveal } = snapshot(cfg);
  assert.equal(payload.tasks.length, 10);
  assert.equal(allowReveal.size, 0);
  assert.ok(payload.reports.every((r) => r.format === 'Demo' && !r.errors));
  assert.ok(!fs.existsSync(cfg.data));
});

test('Codex CLI shows visible text and ignores tool output, side agents and reasoning', (t) => {
  const { file, get } = fixture(t);
  const e = (n, type, payload) => ({ timestamp: at(n), type, payload });
  const dir = '.codex/sessions/2026/04/06/';
  file(dir + 'rollout-test.jsonl', [
    e(0, 'session_meta', { id: 'cli-run', cwd: '/workspace/spruce' }),
    e(1, 'event_msg', { type: 'task_started', turn_id: 'first' }),
    e(2, 'event_msg', { type: 'user_message', message: 'Write a guide' }),
    e(3, 'response_item', { type: 'reasoning', content: 'NEVER_EXPOSE' }),
    e(4, 'response_item', { type: 'function_call_output', output: 'NEVER_EXPOSE' }),
    e(5, 'response_item', {
      type: 'message',
      role: 'assistant',
      phase: 'analysis',
      content: 'NEVER_EXPOSE',
    }),
    e(6, 'event_msg', { type: 'agent_message', message: 'Draft ready' }),
    e(7, 'event_msg', { type: 'task_complete', last_agent_message: 'Ready for review' }),
  ]);
  file(dir + 'rollout-internal.jsonl', [
    e(0, 'session_meta', { id: 'internal', source: { subagent: {} } }),
    e(1, 'event_msg', { type: 'user_message', message: 'NEVER_EXPOSE' }),
  ]);
  const r = get();
  assert.equal(r.tasks.length, 1);
  assert.deepEqual(
    [r.tasks[0].goal, r.tasks[0].text, r.tasks[0].status],
    ['Write a guide', 'Ready for review', 'done']
  );
  assert.equal(r.tasks[0].log.length, 2);
});

test('Codex desktop groups child sessions and consumes journal events ahead of SQLite', (t) => {
  const { file, get, home } = fixture(t);
  const journal = file('.codex/sessions/2026/04/06/rollout-main.jsonl', [
    {
      timestamp: at(10),
      type: 'event_msg',
      payload: { type: 'item_completed', turn_id: 'root', item: { type: 'agentMessage', text: 'Newest' } },
    },
  ]);
  const db = new DatabaseSync(file('.codex/state_2.sqlite', ''));
  db.exec(`CREATE TABLE threads(id TEXT,title TEXT,cwd TEXT,archived INTEGER,updated_at INTEGER,rollout_path TEXT);
    CREATE TABLE thread_spawn_edges(parent_thread_id TEXT,child_thread_id TEXT);
    INSERT INTO thread_spawn_edges VALUES('main','child');
    INSERT INTO threads VALUES ('child','Worker','/workspace/spruce',0,1,NULL);
    INSERT INTO threads VALUES ('old','NEVER_EXPOSE','',1,0,NULL);`);
  db.prepare('INSERT INTO threads VALUES(?,?,?,0,?,?)').run('main', 'Write docs', home, now, journal);
  db.close();
  const h = new DatabaseSync(file('.codex/thread_history_1.sqlite', ''));
  h.exec(`CREATE TABLE thread_turns(thread_id TEXT, turn_id TEXT,status TEXT,started_at INTEGER,completed_at INTEGER,rollout_ordinal INTEGER,root_turn_id TEXT);
    CREATE TABLE thread_items(thread_id TEXT,turn_id TEXT,item_type TEXT,item_json TEXT,created_at_ms INTEGER,completed_at_ms INTEGER,rollout_ordinal INTEGER);
    CREATE TABLE thread_history_projection_state(thread_id TEXT,next_rollout_byte_offset INTEGER);
    INSERT INTO thread_history_projection_state VALUES('main',0);`);
  const turn = h.prepare('INSERT INTO thread_turns VALUES(?,?,?,?,?,1,?)');
  turn.run('main', 'root', 'inProgress', now, null, null);
  turn.run('child', 'branch', 'completed', now + 1000, now + 2000, 'root');
  const item = h.prepare('INSERT INTO thread_items VALUES(?,?,?,?,?,NULL,1)');
  item.run(
    'main',
    'root',
    'agentMessage',
    JSON.stringify({ type: 'agentMessage', text: 'Older' }),
    now + 1000
  );
  item.run(
    'child',
    'branch',
    'agentMessage',
    JSON.stringify({ type: 'agentMessage', text: 'Subtask ready' }),
    now + 2000
  );
  h.close();
  const r = get();
  assert.equal(r.reports[0].errors, 0);
  assert.equal(r.tasks.length, 1);
  assert.equal(r.tasks[0].status, 'running');
  assert.equal(r.tasks[0].text, 'Newest');
  assert.equal(r.tasks[0].children[0].text, 'Subtask ready');
});

test('Codex tracks separate questions and clears only the matching response', () => {
  const s = new Session('codex', 'example');
  const item = (n, it) => ({
    timestamp: at(n),
    type: 'event_msg',
    payload: { type: 'item_completed', turn_id: 'one', item: it },
  });
  applyEvents(s, [
    item(0, {
      id: 'choice',
      type: 'agentMessage',
      questions: [{ title: 'Pick a name' }, { title: 'Pick a color' }],
    }),
  ]);
  assert.equal(s.pending.length, 2);
  const reply = JSON.stringify([
    { questionItemId: JSON.stringify(['request_user_input_async', 'choice', 0]), answer: 'NEVER_EXPOSE' },
  ]);
  applyEvents(
    s,
    [
      item(1, {
        type: 'userMessage',
        text: '<send_user_message_question_reply>' + reply + '</send_user_message_question_reply>',
      }),
    ],
    'one'
  );
  assert.deepEqual(
    s.pending.map((q) => q.title),
    ['Pick a color']
  );
  assert.ok(!JSON.stringify(s).includes('NEVER_EXPOSE'));
});

test('Claude pairs question tools with results and excludes sidechains and hidden blocks', (t) => {
  const { get, file } = fixture(t);
  const msg = (n, role, content, reason) => ({
    type: role,
    sessionId: 'demo',
    cwd: '/workspace/pine',
    uuid: String(n),
    timestamp: at(n),
    message: { role, content, stop_reason: reason },
  });
  const records = [
    msg(0, 'user', 'Build a test'),
    msg(
      1,
      'assistant',
      [
        { type: 'thinking', thinking: 'NEVER_EXPOSE' },
        {
          type: 'tool_use',
          id: 'ask',
          name: 'AskUserQuestion',
          input: { questions: [{ question: 'Which color?' }] },
        },
      ],
      'tool_use'
    ),
  ];
  const fileName = file('.claude/projects/pine/main.jsonl', records);
  file('.claude/projects/pine/nested/subagents/agent-a.jsonl', [msg(0, 'user', 'NEVER_EXPOSE')]);
  file('.claude/projects/pine/other.jsonl', [{ ...msg(0, 'user', 'NEVER_EXPOSE'), isSidechain: true }]);
  const first = get().tasks;
  assert.equal(first.length, 1);
  assert.equal(first[0].pending[0].title, 'Which color?');
  fs.appendFileSync(
    fileName,
    [
      msg(2, 'user', [{ type: 'tool_result', tool_use_id: 'ask', content: 'NEVER_EXPOSE' }]),
      msg(3, 'assistant', [{ type: 'text', text: 'All green' }], 'end_turn'),
    ]
      .map((v) => JSON.stringify(v))
      .join('\n')
  );
  const next = get().tasks[0];
  assert.equal(next.pending.length, 0);
  assert.equal(next.text, 'All green');
  assert.equal(next.status, 'done');
  assert.equal(next.turn, first[0].turn);
});

test('Gemini reads both formats, applies patches and rewinds, and keeps replies separate from completion', (t) => {
  const { file, get } = fixture(t);
  const dir = '.gemini/tmp/maple/chats/session-';
  const m = (id, type, content) => ({ id, type, content, timestamp: at(5), thoughts: ['NEVER_EXPOSE'] });
  const user = m('question', 'user', 'Explain the tests');
  file(
    dir + 'snapshot.json',
    JSON.stringify({
      sessionId: 'one',
      messages: [
        user,
        m('answer', 'gemini', [{ thought: true, text: 'NEVER_EXPOSE' }, { text: 'Visible' }]),
      ],
    })
  );
  file(dir + 'log.jsonl', [
    { $set: { sessionId: 'two', kind: 'main' } },
    user,
    m('answer', 'gemini', 'Draft'),
    { $patch: { id: 'answer', content: 'Revised' } },
    m('next', 'user', 'NEVER_EXPOSE'),
    { $rewindTo: 'next' },
  ]);
  file(
    dir + 'side.json',
    JSON.stringify({ sessionId: 'other', kind: 'subagent', messages: [m('a', 'user', 'NEVER_EXPOSE')] })
  );
  const tasks = get().tasks;
  assert.deepEqual(tasks.map((t) => t.text).sort(), ['Revised', 'Visible']);
  assert.ok(tasks.every((t) => t.status === 'reply'));
});

test('Gemini batch edits remove obsolete messages and restore the requested order', (t) => {
  const { get, file } = fixture(t);
  file('.gemini/tmp/cedar/chats/session-edits.jsonl', [
    { $set: { sessionId: 'edited' } },
    { id: 'q', type: 'user', timestamp: at(0), content: 'Show the answer' },
    { id: 'a', type: 'gemini', timestamp: at(1), content: 'NEVER_EXPOSE' },
    { id: 'b', type: 'gemini', timestamp: at(2), content: 'Earlier' },
    { id: 'bad', type: 'user', timestamp: at(3), content: 'NEVER_EXPOSE' },
    { $patch: { updates: [{ id: 'a', content: 'Final' }], removeIds: ['bad'], orderIds: ['b', 'a'] } },
  ]);
  assert.equal(get().tasks[0].text, 'Final');
});

test('Copilot model turns and tool results do not imply task completion', (t) => {
  const { get, file } = fixture(t);
  const e = (n, type, data = {}) => ({ type, id: String(n), data, timestamp: at(n) });
  const journal = file('.copilot/session-state/example/events.jsonl', [
    e(1, 'session.start', { sessionId: 'tiny', context: { cwd: '/workspace/fern' } }),
    e(2, 'user.message', { content: 'Run checks' }),
    e(3, 'assistant.message', { content: 'Testing', toolRequests: [{ name: 'shell' }] }),
    e(4, 'tool.execution_complete', { result: 'NEVER_EXPOSE' }),
    e(5, 'assistant.turn_end'),
  ]);
  const status = () => get().tasks[0].status;
  assert.equal(status(), 'running');
  fs.appendFileSync(journal, JSON.stringify(e(6, 'assistant.message', { content: 'Looks good' })) + '\n');
  assert.equal(status(), 'reply');
  fs.appendFileSync(journal, JSON.stringify(e(7, 'session.task_complete', { summary: 'Passed' })) + '\n');
  assert.equal(status(), 'done');
});

test('OpenCode JSON and opt-in SQLite converge on visible messages and hide child sessions', (t) => {
  const { get, file, cfg } = fixture(t);
  const parts = [
    { type: 'reasoning', text: 'NEVER_EXPOSE' },
    { type: 'text', synthetic: true, text: 'NEVER_EXPOSE' },
    { type: 'text', text: 'Ready' },
  ];
  const record = {
    info: { id: 'ses_export', title: 'From JSON' },
    messages: [
      { info: { role: 'user', time: { created: now } }, parts: [{ type: 'text', text: 'Check' }] },
      { info: { role: 'assistant', finish: 'stop', time: { created: now + 1000 } }, parts },
    ],
  };
  file('.threadkite/opencode/sample.json', JSON.stringify(record));
  file(
    '.threadkite/opencode/child.json',
    JSON.stringify({ ...record, info: { id: 'ses_child', parentID: 'ses_export' } })
  );
  const dbFile = file('sessions.db', '');
  const db = new DatabaseSync(dbFile);
  db.exec(`CREATE TABLE session(id TEXT,title TEXT,directory TEXT,time_updated INTEGER,parent_id TEXT);
    CREATE TABLE message(id TEXT,session_id TEXT,time_created INTEGER,data TEXT);
    CREATE TABLE part(id TEXT,message_id TEXT,data TEXT);
    INSERT INTO session VALUES('ses_direct','From database','/workspace/ash',1,NULL);`);
  db.prepare('INSERT INTO message VALUES(?,?,?,?)').run(
    'm',
    'ses_direct',
    now,
    JSON.stringify({ role: 'assistant', finish: 'stop' })
  );
  parts.forEach((p, i) =>
    db.prepare('INSERT INTO part VALUES(?,?,?)').run(String(i), 'm', JSON.stringify(p))
  );
  db.close();
  assert.equal(get().tasks.length, 1);
  cfg.database = dbFile;
  const tasks = get().tasks;
  assert.equal(tasks.length, 2);
  assert.ok(tasks.every((t) => t.text === 'Ready' && t.status === 'done'));
});

test('custom feed validates fields, ignores out-of-order updates and resurfaces new turns', (t) => {
  const { cfg, get } = fixture(t);
  const event = {
    harness: 'Runner',
    id: 'job-1',
    turn: 'a',
    project: 'Cedar',
    status: 'waiting',
    question: 'Approve?',
    at: now,
  };
  const emit = (changes) => appendEvent(cfg.locations.feed, { ...event, ...changes });
  emit({});
  const first = get().tasks[0];
  assert.equal(first.pending[0].title, 'Approve?');
  emit({ status: 'done', summary: 'Passed', at: now + 2000 });
  emit({ status: 'failed', at: now + 1000 });
  const next = get().tasks[0];
  assert.equal(next.pending.length, 0);
  assert.equal(next.status, 'done');
  assert.equal(first.turn, next.turn);
  assert.notEqual(first.revision, next.revision);
  emit({ turn: 'b', status: 'running', at: now + 3000, summary: 'Retest' });
  const last = get().tasks[0];
  assert.notEqual(last.turn, next.turn);
  assert.equal(last.id, next.id);
  assert.throws(() => checkEvent({ ...event, question: '' }));
  assert.throws(() => checkEvent({ ...event, command: 'not accepted' }));
  assert.throws(() => checkEvent({ ...event, id: '../unsafe' }));
  assert.throws(() => runtimePath(path.join(__dirname, 'example.jsonl')));
});

test('unreadable sources and incomplete lines are isolated, and source selection is explicit', (t) => {
  const { cfg, get, file } = fixture(t);
  file('.codex/state_1.sqlite', 'corrupt');
  file('.codex/thread_history_1.sqlite', 'corrupt');
  const feed = file('.threadkite/events.jsonl', 'broken\n{"id":"other","status":"running"}\n{"id":"test",');
  const r = get();
  assert.equal(r.tasks.length, 1);
  assert.equal(r.reports.find((q) => q.id === 'codex').errors, 1);
  assert.equal(r.reports.find((q) => q.id === 'feed').errors, 1);
  fs.appendFileSync(feed, '"status":"done"}\n');
  cfg.sources = ['feed'];
  cfg.limit = 1;
  assert.equal(get().reports.length, 1);
  assert.equal(get().reports[0].limited, true);
  cfg.limit = 5;
  assert.equal(get().tasks.length, 2);
  assert.throws(() => settings({ sources: 'feed,missing' }));
  assert.throws(() => settings({ port: -1 }));
});

test('the bounded reader retains metadata and only complete tail records', (t) => {
  const { file } = fixture(t);
  const name = file('long.jsonl', [{ id: 'meta' }, { text: 'x'.repeat(200) }, { id: 'tail' }]);
  const report = { errors: 0 };
  const records = [...lines(name, fs.statSync(name), report, { cap: 25 })];
  assert.deepEqual(
    records.map((v) => v.id),
    ['meta', 'tail']
  );
  assert.equal(report.limited, true);
});

test('private blocks, common identifiers and secrets are masked before display', () => {
  const sensitive = [
    'password=NEVER_EXPOSE',
    '<think>NEVER_EXPOSE</think>',
    '/home/NEVER_EXPOSE/private.txt',
    'https://example.invalid/NEVER_EXPOSE',
    'NEVER_EXPOSE@example.invalid',
    'Bearer NEVER_EXPOSE',
  ];
  for (const raw of sensitive) assert.ok(!clean(raw).includes('NEVER_EXPOSE'));
  assert.equal(
    textParts([
      { type: 'thinking', text: 'NEVER_EXPOSE' },
      { type: 'text', text: 'Safe' },
    ]),
    'Safe'
  );
});

test('only visible in-project deliverables get opaque file handles', (t) => {
  const { home, file } = fixture(t);
  const doc = file('project/out/guide.md', 'Sample');
  const root = path.join(home, 'project');
  assert.ok(safeFile(doc, root));
  assert.ok(!safeFile(file('outside.md', ''), root));
  assert.ok(!safeFile(file('project/.secret.md', ''), root));
  assert.ok(!safeFile(file('project/run.cmd', ''), root));
  const s = new Session('codex', 'guide', { cwd: root });
  s.start('one', now, 'Draft a guide');
  s.say('[Guide](' + doc + ')', now + 1000);
  const keys = new Map();
  const task = s.task(now + 16 * MINUTE, keys);
  assert.equal(task.status, 'quiet');
  assert.equal(task.files.length, 1);
  assert.equal(keys.get(task.files[0].key).file, doc);
  assert.ok(!JSON.stringify(task).includes(JSON.stringify(home).slice(1, -1)));
});
