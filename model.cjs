'use strict';
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const MINUTE = 60_000;
const digest = (...keys) =>
  crypto.createHash('sha256').update(JSON.stringify(keys)).digest('hex').slice(0, 24);
const clip = (s, n) => (s.length > n ? s.slice(0, n - 1).trimEnd() + '…' : s);
const shortPath = (s) =>
  String(s || '')
    .replace(/^\\\\\?\\/, '')
    .replace(/[\\/]+$/, '');
const leaf = (s) => shortPath(s).split(/[\\/]/).pop() || '';
function timestamp(v, fallback = 0) {
  const n = typeof v === 'number' ? (v < 1e11 ? v * 1000 : v) : Date.parse(v);
  return Number.isFinite(n) && n > 0 && n <= 8.64e15 ? Math.trunc(n) : fallback;
}

// Defense in depth for local display. Never assume an excerpt is safe to publish.
function clean(text, max = 640) {
  if (typeof text !== 'string') return '';
  return clip(
    text
      .slice(0, 24_000)
      .replace(
        /<(?:system-reminder|environment_context|local-command-stdout|command-message|context|think|thinking|analysis|reasoning|tool_result)\b[^>]*>[\s\S]*?(?:<\/(?:system-reminder|environment_context|local-command-stdout|command-message|context|think|thinking|analysis|reasoning|tool_result)>|$)/gi,
        ' '
      )
      .replace(/:codex-file-citation\{[^}\n]*\}|::browser-complete\{[^}\n]*\}|\uE200[^\uE201]*\uE201/g, ' ')
      .replace(/```[\s\S]*?(?:```|$)/g, '[code]')
      .replace(/!?\[([^\]]{1,256})\]\((?:[^()\n]|\([^()\n]*\))+\)/g, '$1')
      .replace(/(?:https?|file|codex):\/\/[^\s)>\]]+/gi, '[link]')
      .replace(/(?:[a-z]:[\\/]|\/(?:home|Users|mnt|private|var|tmp|opt)\/)[^,\r\n，。；<>"`]*/gi, '[path]')
      .replace(/-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*/g, '[redacted]')
      .replace(/\b(?:sk-|gh[pousr]_|github_pat_|AKIA|xox[baprs]-|AIza)[\w-]{10,}/gi, '[redacted]')
      .replace(/\beyJ[\w-]{6,}\.[\w-]+\.[\w-]+\b/g, '[redacted]')
      .replace(
        /(?:authorization|password|passwd|secret|token|api[_-]?key|验证码|密码|动态码|verification code|otp)["'\s:=：为]+(?:bearer\s+)?[^\s"'，,]+/gi,
        '[redacted]'
      )
      .replace(/\bbearer\s+\S+/gi, '[redacted]')
      .replace(/[\w.+-]+@[\w.-]+\.[a-z]{2,}/gi, '[email]')
      .replace(/(?<!\d)1[3-9]\d{9}(?!\d)/g, '[phone]')
      .replace(/^\s*\d{4,8}\s*$/, '[redacted]')
      .replace(/(?:\*\*|__|`)/g, '')
      .replace(/[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/g, ' ')
      .replace(/\s+/g, ' ')
      .trim(),
    max
  );
}
function textParts(v) {
  if (typeof v === 'string') return v;
  const list = Array.isArray(v) ? v : v?.parts || [v];
  if (!Array.isArray(list)) return '';
  return list
    .filter(
      (p) =>
        p && !p.thought && !p.thinking && (!p.type || /^(?:text|input_text|output_text)$/i.test(p.type))
    )
    .map((p) => (typeof p === 'string' ? p : typeof p.text === 'string' ? p.text : ''))
    .join('\n');
}
function inside(root, file) {
  if (!root || !file || !path.isAbsolute(root) || !path.isAbsolute(file)) return false;
  const rel = path.relative(path.resolve(root), path.resolve(file));
  return rel !== '' && rel !== '..' && !rel.startsWith('..' + path.sep) && !path.isAbsolute(rel);
}
function localPath(s) {
  return (
    typeof s === 'string' &&
    path.isAbsolute(s) &&
    !/^[\\/]{2}|[\u0000-\u001f"*?<>|]/.test(s) &&
    !s.replace(/^[a-z]:/i, '').includes(':') &&
    !s.split(/[\\/]/).includes('..')
  );
}
function safeFile(file, root) {
  if (!localPath(root) || !localPath(file) || !inside(root, file)) return false;
  if (
    !/\.(?:html?|md|pdf|xlsx?|pptx?|docx?|png|jpe?g|webp|gif|svg|zip|csv|txt|mp[34]|mov|webm|wav|flac|json|epub|odt)$/i.test(
      file
    )
  )
    return false;
  if (
    path
      .relative(root, file)
      .split(path.sep)
      .some((p) => p.startsWith('.'))
  )
    return false;
  try {
    const real = fs.realpathSync.native(root);
    if (real === path.parse(real).root || real === os.homedir()) return false;
    return inside(real, fs.realpathSync.native(file)) && fs.statSync(file).isFile();
  } catch {
    return false;
  }
}
function links(raw, root) {
  if (typeof raw !== 'string' || !localPath(root)) return [];
  const result = [];
  const matches = raw
    .slice(0, 24000)
    .matchAll(
      /:codex-file-citation\{[^}\n]*?path="([^"]+)"[^}\n]*\}|!?\[([^\]]{1,170})\]\(([^)\n]{1,800})\)/g
    );
  for (const m of matches) {
    let file = (m[1] || m[3])
      .trim()
      .replace(/^<|>$/g, '')
      .replace(/^file:\/\/\//i, '/')
      .replace(/^\/(?=[a-z]:[\\/])/i, '');
    try {
      file = decodeURIComponent(file.split('#')[0]);
    } catch {
      continue;
    }
    if (!localPath(file) || !inside(root, file)) continue;
    result.push({ file: path.normalize(file), root, label: clean(m[2] || leaf(file), 72) });
    if (result.length === 12) break;
  }
  return result;
}
const terminal = ['done', 'failed', 'interrupted', 'history'];
function current(status, at, now) {
  if (status === 'running' && now - at >= 15 * MINUTE) return 'quiet';
  return status;
}
function keyForProject(v) {
  const base = shortPath(v).replaceAll('\\', '/');
  return digest('project', process.platform === 'win32' ? base.toLowerCase() : base);
}

// Adapters feed only public, user-visible fields to this reducer.
// A stable session key stores notes. A separate turn key controls resurfacing.
class Session {
  constructor(
    source,
    key,
    { cwd = '', project = '', projectKey = '', title = '', at = 0, id = '', label = '' } = {}
  ) {
    this.source = source;
    this.id = digest(source, key);
    this.nativeId = /^(?:[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}|ses_[a-z0-9_-]{5,100})$/i.test(id)
      ? id
      : '';
    this.label = clean(label, 30);
    this.cwd = shortPath(cwd);
    this.projectName = clean(project || leaf(this.cwd) || source, 60);
    this.project = keyForProject(projectKey || this.cwd || source + '/' + this.projectName);
    this.title = clean(title, 86);
    this.turn = digest(this.id, 'initial');
    this.goal = '';
    this.status = 'unknown';
    this.started = 0;
    this.ended = 0;
    this.activity = at;
    this.eventTime = 0;
    this.log = [];
    this.older = [];
    this.pending = [];
    this.children = [];
    this.files = [];
    this.unread = false;
    this.nativePin = false;
    this.queued = 0;
    this.sleepUntil = 0;
    this.awaitingUpdate = false;
  }
  start(key, time, prompt = '') {
    const turn = digest(this.id, String(key || time));
    if (this.turn !== turn) {
      if (this.log.length || this.started) {
        this.older.unshift({
          at: this.eventTime || this.activity,
          status: this.status,
          text: this.log[0]?.text || this.goal,
        });
        this.older.length = Math.min(3, this.older.length);
      }
      this.turn = turn;
      this.started = time;
      this.ended = 0;
      this.log = [];
      this.files = [];
      this.pending = [];
      this.children = [];
      this.goal = '';
      this.awaitingUpdate = false;
    }
    this.goal = clean(prompt, 260) || this.goal;
    if (!this.title && this.goal) this.title = clip(this.goal, 64);
    this.tick(time, 'running');
    this.eventTime = Math.max(this.eventTime, time);
  }
  tick(time, status) {
    if (time) this.activity = Math.max(this.activity, time);
    if (status) this.status = status;
  }
  say(raw, time, type = 'update') {
    const text = clean(raw);
    this.tick(time);
    if (!text) return;
    this.awaitingUpdate = false;
    this.eventTime = Math.max(time, this.eventTime);
    if (this.log[0]?.text !== text) this.log.unshift({ time, type, text });
    if (this.log.length > 60) this.log.length = 60;
    this.files = [...links(raw, this.cwd).map((f) => ({ ...f, at: time })), ...this.files].slice(0, 32);
  }
  ask(key, time, questions, soft = false) {
    const text = questions
      .map((q) => clean(q, 420))
      .filter(Boolean)
      .slice(0, 8);
    if (!text.length) return;
    const k = digest(this.turn, key);
    this.pending = this.pending.filter((q) => q.key !== k);
    this.pending.unshift({ key: k, at: time, soft, title: clip(text[0], 68), questions: text });
    this.tick(time);
    this.eventTime = Math.max(time, this.eventTime);
  }
  answered(key, time) {
    const k = digest(this.turn, key);
    if (!this.pending.some((p) => p.key === k)) {
      this.tick(time);
      return;
    }
    this.pending = this.pending.filter((p) => p.key !== k);
    this.tick(time, 'running');
    this.awaitingUpdate = true;
    this.eventTime = Math.max(time, this.eventTime);
  }
  end(status, time) {
    this.tick(time, status);
    this.eventTime = Math.max(time, this.eventTime);
    this.ended = time;
    this.awaitingUpdate = false;
  }
  task(now, allowReveal) {
    const files = [],
      seen = new Set();
    for (const f of this.files) {
      if (files.length >= 12) break;
      if (seen.has(f.file) || !safeFile(f.file, f.root)) continue;
      const key = digest(this.id, f.file);
      seen.add(f.file);
      allowReveal.set(key, { file: f.file, root: f.root });
      files.push({ key, name: clean(leaf(f.file), 120), label: f.label, at: f.at });
    }
    const status = this.sleepUntil > now ? this.status : current(this.status, this.activity, now);
    const revision = digest(
      this.turn,
      status,
      this.eventTime,
      this.log[0]?.text,
      this.queued,
      this.pending.map((q) => [q.key, q.questions]),
      this.children.map((c) => [c.status, c.text])
    );
    const result = {
      id: this.id,
      source: this.source,
      label: this.label,
      nativeId: this.nativeId,
      project: this.project,
      projectName: this.projectName,
      turn: this.turn,
      revision,
      title: this.title || clip(this.goal || this.log[0]?.text || this.projectName, 66),
      status,
      goal: this.goal,
      text: this.log[0]?.text || this.goal,
      activity: this.activity,
      eventTime: this.eventTime || this.activity,
      started: this.started,
      ended: this.ended,
      pending: this.pending,
      log: this.log,
      older: this.older,
      children: this.children,
      files,
      unread: this.unread,
      nativePin: this.nativePin,
      queued: this.queued,
      sleepUntil: this.sleepUntil,
      awaitingUpdate: this.awaitingUpdate,
    };
    return result;
  }
}
module.exports = {
  Session,
  clean,
  clip,
  textParts,
  shortPath,
  leaf,
  inside,
  safeFile,
  timestamp,
  terminal,
  current,
  digest,
  keyForProject,
  MINUTE,
};
