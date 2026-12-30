'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { Session, clean, digest, timestamp, terminal, inside } = require('./model.cjs');
const { cached, lines } = require('./readers.cjs');
const states = ['queued', 'running', 'waiting', 'reply', 'done', 'interrupted', 'failed'];
const invalid = () => {
  throw new Error('Invalid event. Check the event format in ADAPTERS.md.');
};
function checkEvent(raw, now = Date.now()) {
  if (
    !raw ||
    typeof raw !== 'object' ||
    Array.isArray(raw) ||
    Object.keys(raw).some(
      (k) =>
        !['harness', 'id', 'turn', 'project', 'title', 'status', 'summary', 'question', 'at'].includes(k)
    )
  )
    invalid();
  const out = {};
  for (const k of ['harness', 'id', 'turn']) {
    const v = raw[k] ?? (k === 'harness' ? 'Custom' : k === 'turn' ? '1' : null);
    if (typeof v !== 'string' || !/^[a-z0-9][a-z0-9_.:-]{0,95}$/i.test(v)) invalid();
    out[k] = v;
  }
  if (!states.includes(raw.status)) invalid();
  out.status = raw.status;
  for (const [k, n] of Object.entries({ title: 86, project: 60, summary: 640, question: 420 })) {
    if (raw[k] === undefined) continue;
    if (typeof raw[k] !== 'string' || raw[k].length > 4096) invalid();
    out[k] = clean(raw[k], n);
  }
  if (raw.status === 'waiting' && !out.question) invalid();
  out.at = raw.at === undefined ? now : timestamp(raw.at);
  if (!out.at) invalid();
  return out;
}
function reduceEvent(map, e) {
  const key = digest(e.harness, e.id);
  let s = map.get(key);
  if (!s) {
    s = new Session('feed', key, { project: e.project || e.harness, label: e.harness, title: e.title });
    map.set(key, s);
  }
  if (e.at < s.activity) return;
  if (e.title) s.title = e.title;
  if (e.project) {
    s.projectName = e.project;
    s.project = digest('feed', e.harness, e.project);
  }
  s.start(e.turn, e.at);
  s.pending = [];
  if (e.summary) s.say(e.summary, e.at, e.status === 'done' ? 'result' : 'update');
  if (e.status === 'waiting') s.ask(digest(e.question), e.at, [e.question]);
  if (terminal.includes(e.status)) s.end(e.status, e.at);
  else {
    s.ended = 0;
    s.tick(e.at, e.status);
  }
}
function readFeed(file, report, limit) {
  report.format = 'JSONL';
  const stat = fs.lstatSync(file);
  if (!stat.isFile()) throw new Error();
  const sessions = cached('feed:' + file, stat, report, (local) => {
    const map = new Map();
    for (const row of lines(file, stat, local, { keepHeader: false })) {
      try {
        reduceEvent(map, checkEvent(row, Math.trunc(stat.mtimeMs)));
      } catch {
        local.errors++;
      }
    }
    return [...map.values()].sort((a, b) => b.activity - a.activity);
  });
  if (sessions.length > limit) report.limited = true;
  return sessions.slice(0, limit);
}

// Do not write runtime data into the published checkout, even via a symlink.
function runtimePath(file) {
  let parent = path.dirname(path.resolve(file));
  const source = fs.realpathSync(__dirname);
  while (!fs.existsSync(parent)) {
    const next = path.dirname(parent);
    if (parent === next) throw new Error('The chosen data location is unavailable.');
    parent = next;
  }
  const actual = path.resolve(fs.realpathSync(parent), path.relative(parent, path.resolve(file)));
  if (inside(source, actual) || actual === source)
    throw new Error('Choose a data directory outside the ThreadKite source folder.');
  fs.mkdirSync(path.dirname(file), { recursive: true, mode: 0o700 });
  const stat = fs.lstatSync(file, { throwIfNoEntry: false });
  if (stat && (!stat.isFile() || stat.nlink > 1)) throw new Error('Use a regular local data file.');
  return file;
}
function appendEvent(file, raw) {
  const event = checkEvent(raw);
  if (!/\.(?:jsonl|ndjson)$/i.test(file)) throw new Error('The feed file must end in .jsonl or .ndjson.');
  fs.appendFileSync(runtimePath(file), JSON.stringify(event) + '\n', { encoding: 'utf8', mode: 0o600 });
}
module.exports = { checkEvent, reduceEvent, readFeed, appendEvent, runtimePath, states };
