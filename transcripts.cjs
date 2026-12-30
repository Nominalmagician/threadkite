'use strict';
const path = require('node:path');
const { Session, textParts, timestamp, clean, leaf } = require('./model.cjs');
const { discover, lines, jsonFile, readMany } = require('./readers.cjs');

function readClaude(dir, report, limit) {
  report.format = 'JSONL';
  const files = discover(path.join(dir, 'projects'), [/./], /^(?!agent-).+\.jsonl$/, limit, report);
  return readMany(files, report, (file, stat, local) => {
    let s, title;
    for (const entry of lines(file, stat, local)) {
      if (entry.isSidechain || entry.agentId) continue;
      if (entry.type === 'custom-title') title = clean(entry.customTitle, 86);
      if (!['assistant', 'user'].includes(entry.type) || entry.isMeta) continue;
      const m = entry.message;
      if (!m || m.role !== entry.type) continue;
      const at = timestamp(entry.timestamp, Math.trunc(stat.mtimeMs));
      const key = entry.sessionId || path.basename(file, '.jsonl');
      s ||= new Session('claude', key, { id: key, cwd: entry.cwd });
      const blocks = Array.isArray(m.content) ? m.content : [];
      const text = textParts(m.content);
      if (m.role === 'user') {
        const results = blocks.filter((b) => b?.type === 'tool_result');
        for (const item of results) {
          if (item.tool_use_id && s.pending.length) s.answered(item.tool_use_id, at);
          else s.tick(at, 'running');
        }
        if (
          !results.length &&
          text &&
          !/^\s*<(?:local-command|command-name|system-reminder|task-notification)/.test(text)
        )
          s.start(entry.uuid || at, at, text);
        continue;
      }
      if (entry.isApiErrorMessage) {
        s.end('failed', at);
        continue;
      }
      const tools = blocks.filter((b) => b?.type === 'tool_use');
      const done = ['end_turn', 'stop_sequence'].includes(m.stop_reason);
      if (text) s.say(text, at, done ? 'result' : 'update');
      for (const tool of tools) {
        if (tool.name === 'AskUserQuestion' && Array.isArray(tool.input?.questions)) {
          s.ask(
            tool.id || at,
            at,
            tool.input.questions.map((q) => q?.question)
          );
        }
      }
      if (done) s.end('done', at);
      else if (m.stop_reason === 'max_tokens') s.end('interrupted', at);
      else
        s.tick(at, tools.length || m.stop_reason === 'tool_use' ? 'running' : text ? 'reply' : 'running');
    }
    if (!s || !(s.started || s.log.length || s.pending.length)) return null;
    s.title = title || s.title;
    return s;
  });
}

// Gemini CLI supports snapshots and journals. Replay corrections before
// selecting the latest turn so that rewound text never appears in the UI.
function geminiRecord(records) {
  let meta = {};
  const messages = new Map();
  const put = (m) => {
    if (m?.id) messages.set(m.id, m);
  };
  for (const r of records) {
    if (typeof r.$rewindTo === 'string') {
      if (!messages.has(r.$rewindTo)) {
        messages.clear();
        continue;
      }
      let remove = false;
      for (const k of messages.keys()) {
        if (k === r.$rewindTo) remove = true;
        if (remove) messages.delete(k);
      }
    } else if (r.$patch) {
      const patch = r.$patch;
      const apply = (change) => {
        const m = messages.get(change?.id);
        if (!m) return;
        for (const key of ['content', 'toolCalls', 'timestamp']) {
          if (change[key] !== undefined) m[key] = change[key];
        }
      };
      apply(patch);
      if (Array.isArray(patch.updates)) patch.updates.forEach(apply);
      if (Array.isArray(patch.removeIds)) patch.removeIds.forEach((id) => messages.delete(id));
      if (Array.isArray(patch.orderIds)) {
        for (const id of patch.orderIds) {
          const m = messages.get(id);
          if (m) {
            messages.delete(id);
            messages.set(id, m);
          }
        }
      }
    } else if (r.$set || (r.sessionId && !r.type) || Array.isArray(r.messages)) {
      const data = r.$set || r;
      meta = { ...meta, ...data };
      if (Array.isArray(data.messages)) {
        messages.clear();
        data.messages.forEach(put);
      }
    } else put(r);
  }
  return { ...meta, messages: [...messages.values()] };
}
function readGemini(dir, report, limit) {
  report.format = 'JSON / JSONL';
  const files = discover(path.join(dir, 'tmp'), [/./, /^chats$/], /^session-.*\.jsonl?$/, limit, report);
  return readMany(files, report, (file, stat, local) => {
    const record = file.endsWith('.json')
      ? jsonFile(file, stat, local)
      : geminiRecord(lines(file, stat, local));
    if (!Array.isArray(record?.messages) || record.kind === 'subagent') return null;
    const id = record.sessionId || file;
    const group = leaf(path.dirname(path.dirname(file)));
    const s = new Session('gemini', id, {
      id,
      projectKey: record.projectHash || group,
      project: /^[a-f0-9]{24,}$/i.test(group) ? 'Gemini · ' + group.slice(0, 6) : group,
      title: record.summary,
      at: timestamp(record.startTime),
    });
    for (const m of record.messages) {
      const at = timestamp(m?.timestamp, s.activity || Math.trunc(stat.mtimeMs));
      if (m?.type === 'user') s.start(m.id || at, at, textParts(m.content));
      if (m?.type === 'gemini') {
        const text = textParts(m.content);
        if (text) s.say(text, at);
        s.tick(at, m.toolCalls?.length || !text ? 'running' : 'reply');
      }
      if (m?.type === 'error') s.end('failed', at);
    }
    return s.started || s.log.length ? s : null;
  });
}

function readCopilot(dir, report, limit) {
  report.format = 'events.jsonl';
  const files = discover(path.join(dir, 'session-state'), [/./], /^events\.jsonl$/, limit, report);
  return readMany(files, report, (file, stat, local) => {
    let s;
    for (const e of lines(file, stat, local)) {
      if (e.agentId || e.data?.parentToolCallId || e.ephemeral) continue;
      const d = e.data || {};
      const id = d.sessionId || leaf(path.dirname(file));
      s ||= new Session('copilot', id, { id, cwd: d.context?.cwd || d.cwd });
      const at = timestamp(e.timestamp, s.activity || Math.trunc(stat.mtimeMs));
      switch (e.type) {
        case 'user.message':
          s.start(e.id || at, at, textParts(d.content));
          break;
        case 'assistant.turn_start':
        case 'tool.execution_start':
        case 'tool.execution_complete':
          s.tick(at, 'running');
          break;
        case 'assistant.message': {
          const text = textParts(d.content);
          if (text) s.say(text, at);
          s.tick(at, d.toolRequests?.length || !text ? 'running' : 'reply');
          break;
        }
        case 'session.task_complete':
          if (typeof d.summary === 'string') s.say(d.summary, at, 'result');
          s.end('done', at);
          break;
        case 'abort':
        case 'session.abort':
          s.end('interrupted', at);
          break;
        case 'session.error':
          s.end('failed', at);
          break;
        case 'session.shutdown':
          if (s.status === 'running') s.end('interrupted', at);
          break;
        // A model turn can finish while more tools or steps remain.
        case 'assistant.turn_end':
          s.tick(at);
          break;
      }
    }
    return s?.started || s?.log.length ? s : null;
  });
}

module.exports = { readClaude, readGemini, readCopilot, geminiRecord };
