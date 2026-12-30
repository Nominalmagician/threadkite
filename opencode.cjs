'use strict';
const { Session, textParts, timestamp } = require('./model.cjs');
const { database, columns, discover, readMany, jsonFile } = require('./readers.cjs');
const fs = require('node:fs');

function openSession(record) {
  const info = record?.info || record?.session;
  if (!info?.id || info.parentID || info.time?.archived || !Array.isArray(record?.messages)) return null;
  const s = new Session('opencode', info.id, { id: info.id, title: info.title, cwd: info.directory });
  for (const message of record.messages) {
    const m = message?.info;
    if (!m || !Array.isArray(message.parts)) continue;
    const at = timestamp(m.time?.completed || m.time?.created, timestamp(info.time?.updated));
    const text = textParts(message.parts.filter((p) => p?.type === 'text' && !p.synthetic && !p.ignored));
    if (m.role === 'user') s.start(m.id || at, at, text);
    if (m.role !== 'assistant') continue;
    const done = ['stop', 'end_turn'].includes(m.finish);
    if (text) s.say(text, at, done ? 'result' : 'update');
    if (m.error) s.end(/abort|cancel/i.test(m.error.name) ? 'interrupted' : 'failed', at);
    else if (done) s.end('done', at);
    else if (m.finish === 'length') s.end('interrupted', at);
    else s.tick(at, m.finish === 'tool-calls' || !text ? 'running' : 'reply');
  }
  return s.started || s.log.length ? s : null;
}

// An explicit, optional path is required for direct database access. Only read
// session metadata, message metadata and text parts from the classic schema.
function classic(file, limit, report) {
  const db = database(file);
  try {
    const fields = columns(db, 'session');
    const archived = fields.has('time_archived') ? ' AND time_archived IS NULL' : '';
    const sessions = db
      .prepare(
        'SELECT id,title,directory,time_updated FROM session WHERE parent_id IS NULL' +
          archived +
          ' ORDER BY time_updated DESC LIMIT ?'
      )
      .all(limit + 1);
    if (sessions.length > limit) report.limited = true;
    const messages = db.prepare(`SELECT id,time_created,
        json_extract(data,'$.role') AS role,json_extract(data,'$.finish') AS finish,
        json_extract(data,'$.time.completed') AS completed,json_extract(data,'$.error.name') AS error
      FROM message WHERE session_id=? ORDER BY time_created DESC,id DESC LIMIT 101`);
    const parts = db.prepare(`SELECT substr(json_extract(data,'$.text'),1,24000) AS text FROM part
      WHERE message_id=? AND json_extract(data,'$.type')='text'
      AND coalesce(json_extract(data,'$.synthetic'),0)=0 AND coalesce(json_extract(data,'$.ignored'),0)=0
      ORDER BY id LIMIT 16`);
    return sessions
      .slice(0, limit)
      .map((row) => {
        const rows = messages.all(row.id);
        if (rows.length > 100) report.limited = true;
        return openSession({
          info: row,
          messages: rows
            .slice(0, 100)
            .reverse()
            .map((m) => ({
              info: {
                id: m.id,
                role: m.role,
                finish: m.finish,
                error: m.error ? { name: m.error } : null,
                time: { created: m.time_created, completed: m.completed },
              },
              parts: parts.all(m.id).map((p) => ({ type: 'text', text: p.text })),
            })),
        });
      })
      .filter(Boolean);
  } finally {
    db.close();
  }
}
function readOpenCode(dir, report, limit, dbFile) {
  const sessions = [];
  report.format = 'JSON';
  if (dbFile) {
    report.format = 'SQLite + JSON';
    try {
      if (!fs.lstatSync(dbFile).isFile()) throw new Error();
      sessions.push(...classic(dbFile, limit, report));
    } catch {
      report.errors++;
    }
  }
  const files = discover(dir, [], /\.json$/, limit, report);
  sessions.push(
    ...readMany(files, report, (file, stat, local) => {
      const data = jsonFile(file, stat, local);
      if (!data) return null;
      if (!(data.info || data.session)?.id || !Array.isArray(data.messages)) local.errors++;
      return openSession(data);
    })
  );
  return sessions;
}
module.exports = { readOpenCode, openSession };
