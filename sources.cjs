'use strict';
const path = require('node:path');
const os = require('node:os');
const fs = require('node:fs');
const { readCodex } = require('./codex.cjs');
const { readClaude, readGemini, readCopilot } = require('./transcripts.cjs');
const { readOpenCode } = require('./opencode.cjs');
const { readFeed } = require('./feed.cjs');
const { demo } = require('./demo.cjs');

const readers = {
  codex: ['Codex', readCodex],
  claude: ['Claude Code', readClaude],
  gemini: ['Gemini CLI', readGemini],
  copilot: ['Copilot CLI', readCopilot],
  opencode: ['OpenCode', readOpenCode],
  feed: ['Custom', readFeed],
};
const names = Object.keys(readers);
function settings(options = {}, env = process.env, home = os.homedir()) {
  const folder = (v, ...fallback) => path.resolve(v || path.join(...fallback));
  const data = folder(env.THREADKITE_HOME, home, '.threadkite');
  const locations = {
    codex: folder(env.CODEX_HOME, home, '.codex'),
    claude: folder(env.CLAUDE_CONFIG_DIR, home, '.claude'),
    gemini: folder(env.THREADKITE_GEMINI_HOME, home, '.gemini'),
    copilot: folder(env.COPILOT_HOME, home, '.copilot'),
    opencode: folder(env.THREADKITE_OPENCODE_DIR, data, 'opencode'),
    feed: folder(env.THREADKITE_FEED, data, 'events.jsonl'),
  };
  const selected = options.sources ?? env.THREADKITE_SOURCES ?? names.join(',');
  const sources = options.demo
    ? names
    : [...new Set(selected.split(',').map((k) => k.trim().toLowerCase()))];
  if (sources.some((k) => !names.includes(k)))
    throw new Error('Choose sources from ' + names.join(', ') + '.');
  const port = Number(options.port ?? (options.demo ? 42318 : 42317));
  const limit = Number(options.limit ?? 120);
  if (!Number.isInteger(port) || port < 1 || port > 65535)
    throw new Error('Port must be an integer between 1 and 65535.');
  if (!Number.isInteger(limit) || limit < 1 || limit > 500)
    throw new Error('Limit must be an integer between 1 and 500.');
  return {
    data,
    locations,
    sources,
    port,
    limit,
    host: '127.0.0.1',
    demo: !!options.demo,
    started: Date.now(),
    database: env.THREADKITE_OPENCODE_DB ? path.resolve(env.THREADKITE_OPENCODE_DB) : null,
  };
}

function snapshot(cfg, now = Date.now()) {
  const reports = [],
    allowReveal = new Map(),
    tasks = [];
  const samples = cfg.demo ? demo(cfg.started) : null;
  for (const id of cfg.sources) {
    const [name, read] = readers[id];
    const report = { id, name, available: false, count: 0, errors: 0, limited: false, format: '' };
    reports.push(report);
    try {
      let sessions;
      if (samples) {
        report.available = true;
        report.format = 'Demo';
        sessions = samples.filter((s) => s.source === id);
      } else {
        const file = cfg.locations[id];
        const db = id === 'opencode' ? cfg.database : null;
        report.available = !!db || fs.existsSync(file);
        if (!report.available) continue;
        sessions = read(file, report, cfg.limit, db);
      }
      const unique = new Map();
      for (const session of sessions) {
        const old = unique.get(session.id);
        if (!old || session.activity > old.activity) unique.set(session.id, session);
      }
      if (unique.size > cfg.limit) report.limited = true;
      const sorted = [...unique.values()].sort((a, b) => b.activity - a.activity).slice(0, cfg.limit);
      for (const s of sorted) {
        const task = s.task(now, allowReveal);
        tasks.push(task);
        report.count++;
      }
    } catch {
      report.errors++;
    }
  }
  tasks.sort((a, b) => b.activity - a.activity);
  return { payload: { at: now, demo: cfg.demo, limit: cfg.limit, reports, tasks }, allowReveal };
}
module.exports = { settings, snapshot, names };
