'use strict';
const path = require('node:path');
const { Session, clean, textParts, timestamp, shortPath, leaf, inside } = require('./model.cjs');
const {
  parse,
  database,
  columns,
  versioned,
  optionalDB,
  safeStat,
  discover,
  lines,
  readMany,
  MiB,
} = require('./readers.cjs');

const endStates = {
  completed: 'done',
  interrupted: 'interrupted',
  failed: 'failed',
  cancelled: 'interrupted',
  canceled: 'interrupted',
};
function internal(s) {
  return typeof s === 'object'
    ? !!s?.subagent
    : /"subagent"|guardian_review|memory_consolidation/.test(s || '');
}
function prompt(raw) {
  if (typeof raw !== 'string') return '';
  const user = raw
    .split(/## My request:\s*/i)
    .pop()
    .trim();
  return user.startsWith('<') ? '' : user;
}
function visibleItem(session, it, at) {
  if (!it) return;
  const isUser = /^userMessage$/i.test(it.type);
  const text = it.text || textParts(it.content);
  if (isUser) {
    const answers = String(text).match(
      /<send_user_message_question_reply>\s*([\s\S]*?)\s*<\/send_user_message_question_reply>/
    );
    if (answers) {
      const values = parse(answers[1]);
      if (Array.isArray(values))
        for (const value of values) {
          const id = parse(value?.questionItemId);
          if (Array.isArray(id) && id.length >= 3) session.answered(id[1] + ':' + id[2], at);
        }
    } else {
      const goal = clean(prompt(text), 260);
      if (goal) {
        session.goal ||= goal;
        session.title ||= clean(goal, 64);
        session.awaitingUpdate = !!session.log.length;
        session.pending = session.pending.filter((q) => !q.soft);
      }
    }
    session.eventTime = Math.max(session.eventTime, at);
    session.tick(at);
    return;
  }
  if (!/^agentMessage$/i.test(it.type) || typeof text !== 'string') return;
  if (Array.isArray(it.questions) && it.questions.length) {
    it.questions.forEach((q, i) => session.ask(it.id + ':' + i, at, [q.title || text]));
    return;
  }
  const final = it.phase === 'final_answer' && it.delivery !== 'async';
  session.say(text, at, final ? 'result' : it.delivery === 'async' ? 'notice' : 'update');
  if (final) session.pending = session.pending.filter((q) => !q.soft);
  if (
    (final || it.delivery === 'async') &&
    !session.pending.length &&
    /(?:需要你|请你|请确认|请回复|请手动|请在原|请提供|请直接|还差.{0,25}验证|\bplease (?:confirm|reply|approve|sign in|choose)\b|\bwaiting for your\b)/i.test(
      text
    ) &&
    !/无需|不用|不需要|已完成验证|no (?:action|reply) needed/i.test(text)
  ) {
    session.ask(it.id || at, at, [text], true);
  }
}

// Understand both the classic CLI log and the desktop event projection.
// Read event envelopes and visible messages only. Ignore tools and analysis.
function applyEvents(session, events, seed = '') {
  let turn = seed;
  for (const entry of events) {
    const event = entry.payload,
      at = timestamp(entry.timestamp, session.activity);
    if (!event) continue;
    if (entry.type === 'response_item' && event.type === 'message') {
      const content = textParts(event.content);
      if (event.role === 'user' && prompt(content) && !session.goal) {
        if (!turn) {
          turn = event.id || at;
          session.start(turn, at);
        }
        visibleItem(session, { type: 'userMessage', text: content }, at);
      }
      if (event.role === 'assistant' && ['commentary', 'final_answer', undefined].includes(event.phase)) {
        visibleItem(session, { type: 'agentMessage', text: content, phase: event.phase }, at);
        if (event.phase === 'final_answer' && session.status === 'running') session.status = 'reply';
      }
      continue;
    }
    if (
      entry.type !== 'event_msg' ||
      (event.thread_id && event.thread_id !== session.nativeId && session.nativeId)
    )
      continue;
    if (
      ![
        'task_started',
        'turn_started',
        'task_complete',
        'turn_complete',
        'turn_aborted',
        'task_failed',
        'turn_failed',
        'item_completed',
        'user_message',
        'agent_message',
      ].includes(event.type)
    )
      continue;
    const started = ['task_started', 'turn_started'].includes(event.type);
    const key = event.turn_id || (started ? String(at) : turn || String(at));
    if (started || !turn || key !== turn) {
      turn = key;
      session.start(turn, timestamp(event.started_at, at));
    }
    switch (event.type) {
      case 'user_message':
        if (!event.turn_id && session.ended) {
          turn = String(at);
          session.start(turn, at);
        }
        visibleItem(session, { type: 'userMessage', text: event.message }, at);
        break;
      case 'agent_message':
        visibleItem(session, { type: 'agentMessage', text: event.message, phase: event.phase }, at);
        break;
      case 'item_completed':
        visibleItem(session, event.item, at);
        session.tick(at);
        break;
      case 'task_complete':
      case 'turn_complete':
        if (event.last_agent_message && session.log[0]?.text !== clean(event.last_agent_message))
          session.say(event.last_agent_message, at, 'result');
        session.end('done', timestamp(event.completed_at, at));
        break;
      case 'turn_aborted':
        session.end('interrupted', at);
        break;
      case 'turn_failed':
      case 'task_failed':
        session.end('failed', at);
        break;
    }
  }
  return turn;
}

function accept(line) {
  return (
    /"type"\s*:\s*"(?:session_meta|event_msg|response_item)"/.test(line) &&
    !/"type"\s*:\s*"(?:reasoning|function_call(?:_output)?|token_count|image_generation_call|raw_response_completed)"/.test(
      line
    )
  );
}
function readRollout(file, stat, report) {
  const iter = lines(file, stat, report, { accept });
  const first = iter.next().value;
  if (first?.type !== 'session_meta') return null;
  const meta = first.payload;
  if (
    !meta?.id ||
    internal(meta.source) ||
    internal(meta.thread_source) ||
    (meta.agent_path && meta.agent_path !== '/root')
  )
    return null;
  const s = new Session('codex', meta.id, {
    id: meta.id,
    cwd: meta.cwd,
    title: meta.title,
    at: timestamp(first.timestamp),
  });
  applyEvents(s, iter);
  if (!s.goal && !s.log.length && !s.started) return null;
  if (!s.activity) s.tick(Math.trunc(stat.mtimeMs));
  return s;
}

function readCatalog(db) {
  try {
    return db
      .prepare(
        'SELECT p.id,p.name,r.path FROM projects p JOIN project_roots r ON p.id=r.project_id ORDER BY length(r.path) DESC,p.position'
      )
      .all();
  } catch {
    return [];
  }
}
function projectFor(row, catalog) {
  const cwd = shortPath(row.cwd);
  const matches = catalog.filter((p) => {
    const dir = shortPath(p.path);
    return dir.length > 2 && (cwd === dir || inside(dir, cwd));
  });
  const explicit = catalog.find((p) => p.id === row.project_id);
  // A shared folder alone cannot identify its project. Avoid guessing.
  const named =
    explicit || (matches.length === 1 || matches[0]?.path !== matches[1]?.path ? matches[0] : null);
  return named ? { project: named.name, projectKey: named.id } : { project: leaf(cwd) };
}
function desktop(dir, dbFile, historyFile, report, limit) {
  let db, hist;
  try {
    db = database(dbFile);
    hist = database(historyFile);
    const names = columns(db, 'threads');
    const select = [
      'name',
      'title',
      'cwd',
      'source',
      'thread_source',
      'updated_at',
      'updated_at_ms',
      'originator',
      'agent_path',
      'agent_nickname',
      'is_pinned',
      'project_id',
      'rollout_path',
    ]
      .map((n) => (names.has(n) ? n : 'NULL AS ' + n))
      .join(',');
    const catalog = readCatalog(db);
    const rows = db
      .prepare(
        'SELECT id,' +
          select +
          ' FROM threads ' +
          (names.has('archived') ? 'WHERE archived=0 ' : '') +
          'ORDER BY updated_at DESC'
      )
      .all();
    const edges = columns(db, 'thread_spawn_edges').size
      ? db.prepare('SELECT parent_thread_id parent,child_thread_id child FROM thread_spawn_edges').all()
      : [];
    const childIds = new Set(edges.map((e) => e.child));
    const byId = new Map(rows.map((row) => [row.id, row]));
    const unread = columns(db, 'thread_read_receipts').has('first_unread_turn')
      ? new Set(
          db
            .prepare('SELECT thread_id FROM thread_read_receipts WHERE first_unread_turn IS NOT NULL')
            .all()
            .map((x) => x.thread_id)
        )
      : new Set();
    const queued = optionalDB(
      versioned(dir, 'queue'),
      (q) =>
        new Map(
          q
            .prepare('SELECT thread_id,count(*) AS n FROM queued_items GROUP BY thread_id')
            .all()
            .map((x) => [x.thread_id, x.n])
        ),
      new Map()
    );
    const turns = hist.prepare(
      'SELECT turn_id,status,started_at,completed_at,rollout_ordinal,root_turn_id FROM thread_turns WHERE thread_id=? ORDER BY rollout_ordinal DESC LIMIT 4'
    );
    const messages = hist.prepare(
      "SELECT item_json,created_at_ms FROM thread_items WHERE thread_id=? AND turn_id=? AND item_type IN ('agentMessage','userMessage') ORDER BY rollout_ordinal"
    );
    const last = hist.prepare(
      `SELECT created_at_ms, completed_at_ms, CASE WHEN item_type='sleep' THEN json_extract(item_json,'$.durationMs') END AS sleep_ms FROM thread_items WHERE thread_id=? AND turn_id=? ORDER BY rollout_ordinal DESC LIMIT 1`
    );
    const lastText = hist.prepare(
      `SELECT substr(json_extract(item_json,'$.text'),1,1200) AS text FROM thread_items WHERE thread_id=? AND turn_id=? AND item_type='agentMessage' AND coalesce(json_extract(item_json,'$.delivery'),'')!='async' ORDER BY rollout_ordinal DESC LIMIT 1`
    );
    const position = columns(hist, 'thread_history_projection_state').has('next_rollout_byte_offset')
      ? hist.prepare(
          'SELECT next_rollout_byte_offset pos FROM thread_history_projection_state WHERE thread_id=?'
        )
      : null;
    const main = rows.filter(
      (r) =>
        !childIds.has(r.id) &&
        r.thread_source !== 'subagent' &&
        !internal(r.source) &&
        !internal(r.thread_source)
    );
    if (main.length > limit) report.limited = true;
    const loaded = [];
    for (const r of main.slice(0, limit)) {
      const [turn, ...prior] = turns.all(r.id);
      const updated = timestamp(r.updated_at_ms || r.updated_at);
      const s = new Session('codex', r.id, {
        id: r.id,
        cwd: r.cwd,
        ...projectFor(r, catalog),
        title: prompt(r.name || r.title),
      });
      s.nativePin = !!r.is_pinned;
      s.unread = unread.has(r.id);
      s.queued = queued.get(r.id) || 0;
      let key = '';
      if (turn) {
        key = turn.turn_id;
        s.start(key, timestamp(turn.started_at));
        for (const it of messages.all(r.id, key))
          visibleItem(s, parse(it.item_json), timestamp(it.created_at_ms));
        const item = last.get(r.id, key);
        s.tick(
          Math.max(timestamp(item?.created_at_ms), timestamp(item?.completed_at_ms), s.activity || updated)
        );
        if (turn.status === 'inProgress') {
          if (item?.sleep_ms && !item.completed_at_ms)
            s.sleepUntil = timestamp(item.created_at_ms) + item.sleep_ms;
          s.status = 'running';
        } else s.end(endStates[turn.status] || 'unknown', timestamp(turn.completed_at, s.activity));
        s.older = prior
          .filter((t) => t.started_at)
          .map((t) => ({
            status: endStates[t.status] || 'unknown',
            at: timestamp(t.completed_at || t.started_at),
            text: clean(lastText.get(r.id, t.turn_id)?.text, 200),
          }));
      }
      if (r.originator === 'local_history_transfer' && !turn?.started_at) {
        s.status = 'history';
        s.pending = [];
      }
      // If SQLite trails the journal, reduce just the bytes missing from the index.
      const file = r.rollout_path && path.resolve(r.rollout_path.replace(/^\\\\\?\\/, ''));
      if (file && path.basename(file).includes(r.id) && (position || !turn)) {
        const stat = safeStat(path.join(dir, 'sessions'), file);
        const offset = position?.get(r.id)?.pos ?? 0;
        if (stat && stat.size > offset) {
          key = applyEvents(
            s,
            lines(file, stat, report, { offset, keepHeader: false, cap: 32 * MiB, accept }),
            key
          );
        }
      }
      if (!s.activity) s.activity = updated;
      if (s.queued && !['running', 'history'].includes(s.status)) s.status = 'queued';
      for (const edge of edges.filter((e) => e.parent === r.id)) {
        const child = byId.get(edge.child);
        if (!child) continue;
        const t = turns.get(child.id);
        if (
          !t ||
          (t.root_turn_id && t.root_turn_id !== key) ||
          (!t.root_turn_id && timestamp(t.started_at) < s.started)
        )
          continue;
        const data = last.get(child.id, t.turn_id);
        const at = timestamp(t.completed_at || data?.created_at_ms || t.started_at);
        s.children.push({
          name: clean(leaf(child.agent_path) || child.agent_nickname || 'Agent', 50),
          status: endStates[t.status] || (t.status === 'inProgress' ? 'running' : 'unknown'),
          time: at,
          text: clean(lastText.get(child.id, t.turn_id)?.text, 240),
        });
      }
      loaded.push(s);
    }
    return loaded;
  } finally {
    hist?.close();
    db?.close();
  }
}
function readCodex(dir, report, limit) {
  const state = versioned(dir, 'state'),
    hist = versioned(dir, 'thread_history');
  if (state && hist) {
    try {
      const sessions = desktop(dir, state, hist, report, limit);
      if (sessions.length) {
        report.format = 'SQLite + JSONL';
        return sessions;
      }
    } catch {
      report.errors++;
    }
  }
  report.format = 'JSONL';
  const files = discover(
    path.join(dir, 'sessions'),
    [/^\d{4}$/, /^\d\d$/, /^\d\d$/],
    /^rollout-.*\.jsonl$/,
    limit,
    report
  );
  return readMany(files, report, readRollout);
}

module.exports = { readCodex, applyEvents, visibleItem, projectFor };
