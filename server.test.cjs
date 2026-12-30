'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const http = require('node:http');
const { spawnSync } = require('node:child_process');
const { settings } = require('./sources.cjs');
const { appendEvent } = require('./feed.cjs');
const { createServer } = require('./server.cjs');

function temp(t) {
  const base = path.resolve(os.tmpdir()),
    home = fs.mkdtempSync(path.join(base, 'threadkite-web-'));
  t.after(() => {
    if (path.dirname(home) === base && path.basename(home).startsWith('threadkite-web-'))
      fs.rmSync(home, { recursive: true, force: true });
  });
  return home;
}
async function serve(t, cfg = settings({ demo: true })) {
  const server = createServer(cfg);
  await new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(0, cfg.host, resolve);
  });
  async function close() {
    if (server.listening) {
      const ended = new Promise((resolve) => server.close(resolve));
      server.closeAllConnections();
      await ended;
    }
  }
  t.after(close);
  const origin = 'http://127.0.0.1:' + server.address().port;
  const headers = { 'X-Board-Client': 'threadkite' };
  const board = async () => await (await fetch(origin + '/api/board', { headers })).json();
  const data = await board();
  const post = (body, options = {}, route = '/api/action') =>
    fetch(origin + route, {
      method: 'POST',
      headers: {
        ...headers,
        origin,
        'X-Board-Key': data.sessionKey,
        'Content-Type': 'application/json',
        ...options,
      },
      body: JSON.stringify(body),
    });
  return { server, origin, data, headers, board, post, close };
}
const action = (t, action, value) => ({ id: t.id, turn: t.turn, revision: t.revision, action, value });

test('only the UI assets are served and cross-origin readers are denied', async (t) => {
  const { server, origin, headers } = await serve(t);
  assert.equal(server.address().address, '127.0.0.1');
  for (const route of ['/', '/mark.svg', '/app.js', '/style.css', '/landscape.svg']) {
    const response = await fetch(origin + route);
    assert.equal(response.status, 200);
    assert.match(response.headers.get('Content-Security-Policy'), /frame-ancestors 'none'/);
    assert.equal(response.headers.get('Cache-Control'), 'no-store');
  }
  for (const route of [
    '/server.cjs',
    '/.git/config',
    '/events.jsonl',
    '/preferences.sqlite',
    '/preview.png',
    '/api/board?raw=1',
  ]) {
    assert.equal((await fetch(origin + route)).status, 404);
  }
  const code = async (h) => (await fetch(origin + '/api/board', { headers: h })).status;
  assert.equal(await code({}), 403);
  assert.equal(await code({ ...headers, Origin: 'https://example.invalid' }), 403);
  const status = await new Promise((resolve, reject) => {
    http
      .get(origin + '/api/board', { headers: { ...headers, host: 'example.invalid' } }, (r) => {
        r.resume();
        resolve(r.statusCode);
      })
      .on('error', reject);
  });
  assert.equal(status, 403);
  assert.equal(await code(headers), 200);
});

test('writes require the current capability, origin, revision and task identity', async (t) => {
  const { data, post } = await serve(t);
  const task = data.tasks.find((t) => t.status === 'running');
  const star = action(task, 'star', true);
  assert.equal((await post(star, { 'X-Board-Key': 'wrong' })).status, 403);
  assert.equal((await post(star, { Origin: 'https://example.invalid' })).status, 403);
  assert.equal((await post(star, { 'Content-Type': 'text/plain' })).status, 403);
  assert.equal((await post({ ...star, turn: 'old' })).status, 409);
  assert.equal((await post({ ...star, action: 'seen', revision: 'old' })).status, 409);
  assert.equal((await post(action(task, 'note', 'z'.repeat(601)))).status, 400);
  assert.equal((await post(action(task, 'collect', true))).status, 400);
  assert.equal((await post({ key: 'not-a-file' }, {}, '/api/reveal')).status, 404);
  assert.equal((await post(star)).status, 200);
});

test('reviewing a question is local and reversible, and mark-all skips stale revisions', async (t) => {
  const { data, post, board } = await serve(t);
  const task = data.tasks.find((t) => t.pending.length),
    key = task.pending[0].key;
  for (const on of [true, false]) {
    const result = await (await post(action(task, 'handled', { key, on }))).json();
    assert.equal(result.pref.handled.includes(key), on);
    assert.equal((await board()).tasks.find((t) => t.id === task.id).pending.length, 1);
  }
  const items = data.tasks.map((t) => [t.id, t.id === task.id ? 'changed' : t.revision]);
  const result = await (await post({ action: 'markAll', items, at: data.at })).json();
  assert.equal(result.changed, data.tasks.length - 1);
  const updated = await board();
  assert.equal(updated.reviewedAt, data.at);
  assert.ok(!updated.tasks.find((t) => t.id === task.id).pref.seen);
});

test('notes survive restart, filed results return when a new turn starts, and old actions fail', async (t) => {
  let active;
  t.after(async () => {
    if (active) await active.close();
  });
  const cfg = settings({ sources: 'feed' }, {}, temp(t));
  const event = { id: 'sample', status: 'done', summary: 'Ready', turn: 'one' };
  appendEvent(cfg.locations.feed, event);
  const a = await serve(t, cfg),
    task = a.data.tasks[0];
  active = a;
  assert.equal((await a.post(action(task, 'note', 'Review later'))).status, 200);
  assert.equal((await a.post(action(task, 'collect', true))).status, 200);
  await a.close();
  const b = await serve(t, cfg);
  active = b;
  assert.notEqual(a.data.sessionKey, b.data.sessionKey);
  assert.equal(b.data.tasks[0].pref.note, 'Review later');
  assert.equal(b.data.tasks[0].pref.collected, task.revision);
  appendEvent(cfg.locations.feed, { ...event, turn: 'two', status: 'running' });
  assert.equal((await b.post(action(task, 'collect', true))).status, 409);
  const current = (await b.board()).tasks[0];
  assert.notEqual(current.pref.collected, current.revision);
  assert.equal(current.pref.note, 'Review later');
  await b.close();
});

test('CLI can emit an event without exposing its contents in the health report', (t) => {
  const dir = temp(t);
  const run = (args, input) =>
    spawnSync(process.execPath, [path.join(__dirname, 'threadkite.cjs'), ...args], {
      input,
      encoding: 'utf8',
      env: { ...process.env, THREADKITE_HOME: dir, THREADKITE_SOURCES: 'feed', THREADKITE_FEED: '' },
    });
  const data = { harness: 'runner', id: 'abc', summary: 'NEVER_EXPOSE', status: 'running' };
  const saved = run(['emit'], JSON.stringify(data));
  assert.equal(saved.status, 0);
  assert.equal(run(['emit'], 'invalid').status, 1);
  const check = run(['--check']);
  assert.equal(check.status, 0);
  assert.match(check.stdout, /Custom\s+1 sessions?/);
  assert.doesNotMatch(saved.stdout + check.stdout, /NEVER_EXPOSE/);
  assert.equal(run(['--demo', 'emit'], JSON.stringify(data)).status, 1);
  assert.equal(run(['--help']).status, 0);
});
