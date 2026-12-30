'use strict';

const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawn } = require('node:child_process');
const { DatabaseSync } = require('node:sqlite');
const { snapshot, settings } = require('./sources.cjs');
const { safeFile } = require('./model.cjs');
const { runtimePath } = require('./feed.cjs');

const assets = new Map([
  ['/', ['index.html', 'text/html; charset=utf-8']],
  ['/style.css', ['style.css', 'text/css; charset=utf-8']],
  ['/app.js', ['app.js', 'text/javascript; charset=utf-8']],
  ['/mark.svg', ['mark.svg', 'image/svg+xml']],
  ['/landscape.svg', ['landscape.svg', 'image/svg+xml']],
]);
const headers = {
  'X-Content-Type-Options': 'nosniff',
  'X-Frame-Options': 'DENY',
  'Referrer-Policy': 'no-referrer',
  'Cache-Control': 'no-store',
  'Cross-Origin-Resource-Policy': 'same-origin',
  'Cross-Origin-Opener-Policy': 'same-origin',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=(), payment=(), usb=()',
  'Content-Security-Policy':
    "default-src 'none'; style-src 'self'; script-src 'self'; img-src 'self' data:; connect-src 'self'; base-uri 'none'; frame-ancestors 'none'; form-action 'none'; object-src 'none'",
};

function preferences(dir) {
  const file = dir ? runtimePath(path.join(dir, 'preferences.sqlite')) : ':memory:';
  const db = new DatabaseSync(file, { timeout: 1200 });
  if (dir && process.platform !== 'win32') fs.chmodSync(file, 0o600);
  db.exec(`CREATE TABLE IF NOT EXISTS board_items (id TEXT PRIMARY KEY, pref TEXT NOT NULL);
           CREATE TABLE IF NOT EXISTS config (key TEXT PRIMARY KEY, value TEXT NOT NULL);`);
  const one = db.prepare('SELECT pref FROM board_items WHERE id=?');
  const write = db.prepare(
    'INSERT INTO board_items (id,pref) VALUES (?,?) ON CONFLICT(id) DO UPDATE SET pref=excluded.pref'
  );
  const read = (id) => JSON.parse(one.get(id)?.pref || '{}');
  function patch(id, changes) {
    const next = { ...read(id), ...changes };
    write.run(id, JSON.stringify(next));
    return next;
  }
  return {
    attach(payload) {
      for (const t of payload.tasks) t.pref = read(t.id);
      payload.reviewedAt = Number(
        db.prepare("SELECT value FROM config WHERE key='reviewedAt'").get()?.value || 0
      );
      return payload;
    },
    update(action, t, value) {
      switch (action) {
        case 'star':
          return patch(t.id, { star: !!value });
        case 'note':
          if (typeof value !== 'string' || value.length > 600) return null;
          return patch(t.id, { note: value.trim() });
        case 'alias':
          if (typeof value !== 'string' || value.length > 60) return null;
          return patch(t.id, { alias: value.trim() });
        case 'collect':
          if (value && !['done', 'reply', 'interrupted', 'failed', 'history'].includes(t.status))
            return null;
          if (value && t.pending.some((q) => !read(t.id).handled?.includes(q.key))) return null;
          return patch(t.id, { collected: value ? t.revision : null, seen: t.revision });
        case 'handled':
          if (typeof value?.key !== 'string' || !t.pending.some((p) => p.key === value.key)) return null;
          const old = read(t.id);
          const set = new Set(old.forTurn === t.turn ? old.handled : []);
          value.on ? set.add(value.key) : set.delete(value.key);
          return patch(t.id, { forTurn: t.turn, handled: [...set] });
        case 'seen':
          return patch(t.id, { seen: t.revision });
        default:
          return null;
      }
    },
    markAll(tasks, at) {
      db.exec('BEGIN IMMEDIATE');
      try {
        for (const t of tasks) patch(t.id, { seen: t.revision });
        db.prepare(
          "INSERT INTO config(key,value) VALUES('reviewedAt',?) ON CONFLICT(key) DO UPDATE SET value=excluded.value"
        ).run(String(at));
        db.exec('COMMIT');
      } catch (e) {
        db.exec('ROLLBACK');
        throw e;
      }
    },
    close() {
      db.close();
    },
  };
}

function reply(res, code, data, type = 'application/json; charset=utf-8') {
  if (res.writableEnded) return;
  res.writeHead(code, { ...headers, 'Content-Type': type });
  res.end(type.startsWith('application/json') ? JSON.stringify(data) : data);
}
async function readBody(req) {
  let total = 0;
  const buffers = [];
  for await (const part of req) {
    if ((total += part.length) > 480_000) return null;
    buffers.push(part);
  }
  try {
    return JSON.parse(Buffer.concat(buffers).toString('utf8'));
  } catch {
    return null;
  }
}

function launch(command, args) {
  return new Promise((resolve) => {
    const child = spawn(command, args, { shell: false, detached: true, stdio: 'ignore' });
    child.once('error', () => resolve(false));
    child.once('spawn', () => {
      child.unref();
      resolve(true);
    });
  });
}
function systemFile(name) {
  return path.join(process.env.SystemRoot || 'C:\\Windows', name);
}
function openBrowser(port) {
  const url = 'http://127.0.0.1:' + port + '/';
  if (process.platform === 'win32')
    return launch(systemFile('System32\\rundll32.exe'), ['url.dll,FileProtocolHandler', url]);
  return launch(process.platform === 'darwin' ? 'open' : 'xdg-open', [url]);
}
function reveal(info) {
  if (!info || !safeFile(info.file, info.root)) return false;
  if (process.platform === 'win32') return launch(systemFile('explorer.exe'), ['/select,', info.file]);
  if (process.platform === 'darwin') return launch('open', ['-R', info.file]);
  return launch('xdg-open', [path.dirname(info.file)]);
}
function createServer(cfg = settings()) {
  const prefs = preferences(cfg.demo ? null : cfg.data);
  const sessionKey = crypto.randomBytes(24).toString('hex');
  let cached;
  function getData(force = false) {
    if (!cached || force || Date.now() - cached.payload.at > 900) cached = snapshot(cfg);
    return cached;
  }
  const server = http.createServer(
    { maxHeaderSize: 12000, requestTimeout: 9000, headersTimeout: 7000 },
    async (req, res) => {
      try {
        const ip = '127.0.0.1:' + req.socket.localPort;
        if (req.headers.host !== ip || req.socket.remoteAddress !== '127.0.0.1')
          return reply(res, 403, { error: 'local_only' });
        const route = req.url;
        if (req.method === 'GET' && route === '/api/health')
          return reply(res, 200, { app: 'ThreadKite', demo: cfg.demo });
        if (req.method === 'GET' && assets.has(route)) {
          const [file, mime] = assets.get(route);
          return reply(res, 200, fs.readFileSync(path.join(__dirname, file)), mime);
        }
        if (!['/api/board', '/api/action', '/api/reveal'].includes(route))
          return reply(res, 404, { error: 'not_found' });
        const origin = req.headers.origin;
        if (
          (origin && origin !== 'http://' + ip) ||
          req.headers['x-board-client'] !== 'threadkite' ||
          (req.headers['sec-fetch-site'] && req.headers['sec-fetch-site'] !== 'same-origin')
        )
          return reply(res, 403, { error: 'same_origin' });
        if (req.method === 'GET' && route === '/api/board') {
          const { payload } = getData();
          return reply(res, 200, { ...prefs.attach(payload), sessionKey });
        }
        if (req.method !== 'POST' || route === '/api/board') return reply(res, 405, { error: 'method' });
        if (
          req.headers['x-board-key'] !== sessionKey ||
          origin !== 'http://' + ip ||
          !/^application\/json(?:;|$)/i.test(req.headers['content-type'] || '')
        )
          return reply(res, 403, { error: 'refresh' });
        const data = await readBody(req);
        if (!data || typeof data !== 'object') return reply(res, 400, { error: 'input' });
        if (route === '/api/reveal') {
          const info = getData().allowReveal.get(data.key);
          if (cfg.demo || !(await reveal(info))) return reply(res, 404, { error: 'missing_file' });
          return reply(res, 200, { ok: true });
        }
        const { payload } = getData(['collect', 'markAll', 'handled', 'seen'].includes(data.action));
        if (data.action === 'markAll') {
          if (
            !Array.isArray(data.items) ||
            !Number.isFinite(data.at) ||
            data.at < 0 ||
            data.at > payload.at + 1000
          )
            return reply(res, 400, { error: 'input' });
          const matches = new Map(data.items.filter((v) => Array.isArray(v) && v.length === 2));
          const tasks = payload.tasks.filter((t) => matches.get(t.id) === t.revision);
          prefs.markAll(tasks, Math.min(data.at, payload.at));
          return reply(res, 200, { ok: true, changed: tasks.length });
        }
        const task = payload.tasks.find((t) => t.id === data.id);
        if (
          !task ||
          data.turn !== task.turn ||
          (['seen', 'handled', 'collect'].includes(data.action) && data.revision !== task.revision)
        )
          return reply(res, 409, { error: 'changed' });
        const pref = prefs.update(data.action, task, data.value);
        if (!pref) return reply(res, 400, { error: 'unresolved' });
        return reply(res, 200, { pref });
      } catch {
        reply(res, 503, { error: 'unavailable' });
      }
    }
  );
  server.keepAliveTimeout = 4000;
  server.on('clientError', (_, socket) => socket.destroy());
  server.once('close', () => prefs.close());
  return server;
}
module.exports = { createServer, preferences, openBrowser };
