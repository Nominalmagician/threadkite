'use strict';

const fs = require('node:fs');
const path = require('node:path');
const { DatabaseSync } = require('node:sqlite');
const { inside } = require('./model.cjs');
const MiB = 1024 * 1024;

function parse(s) {
  try {
    return JSON.parse(s);
  } catch {
    return null;
  }
}
function database(file) {
  const db = new DatabaseSync(file, {
    readOnly: true,
    timeout: 400,
    enableDoubleQuotedStringLiterals: false,
  });
  try {
    db.exec('PRAGMA query_only=ON; PRAGMA trusted_schema=OFF; PRAGMA busy_timeout=400;');
    return db;
  } catch (e) {
    db.close();
    throw e;
  }
}
function versioned(dir, prefix) {
  const re = new RegExp('^' + prefix + '_(\\d+)\\.sqlite$');
  const files = fs
    .readdirSync(dir, { withFileTypes: true })
    .filter((e) => e.isFile() && re.test(e.name))
    .sort((a, b) => Number(b.name.match(re)[1]) - Number(a.name.match(re)[1]));
  return files.length ? path.join(dir, files[0].name) : null;
}
function optionalDB(file, fn, fallback) {
  if (!file) return fallback;
  let db;
  try {
    db = database(file);
    return fn(db);
  } catch {
    return fallback;
  } finally {
    db?.close();
  }
}
function columns(db, table) {
  return new Set(
    db
      .prepare('SELECT name FROM pragma_table_info(?)')
      .all(table)
      .map((r) => r.name)
  );
}
function safeStat(root, file) {
  try {
    if (!inside(root, file) || !fs.lstatSync(file).isFile()) return null;
    if (!inside(fs.realpathSync.native(root), fs.realpathSync.native(file))) return null;
    return fs.statSync(file);
  } catch {
    return null;
  }
}
// Match exact directory depth. Do not walk workspace files or follow symlinks.
function discover(root, dirs, pattern, limit, report) {
  const files = [];
  if (!fs.existsSync(root)) return files;
  function walk(folder, level) {
    let entries;
    try {
      entries = fs.readdirSync(folder, { withFileTypes: true });
    } catch {
      report.errors++;
      return;
    }
    for (const e of entries) {
      if (e.name.startsWith('.') || e.isSymbolicLink()) continue;
      const file = path.join(folder, e.name);
      if (level < dirs.length) {
        if (e.isDirectory() && dirs[level].test(e.name)) walk(file, level + 1);
      } else if (e.isFile() && pattern.test(e.name)) {
        try {
          files.push({ file, stat: fs.statSync(file) });
        } catch {
          report.errors++;
        }
      }
    }
  }
  walk(root, 0);
  const found = files.sort((a, b) => b.stat.mtimeMs - a.stat.mtimeMs);
  if (found.length > limit) report.limited = true;
  return found.slice(0, limit);
}
function readSpan(file, position, n) {
  if (n <= 0) return Buffer.alloc(0);
  const fd = fs.openSync(file, 'r');
  try {
    const buf = Buffer.alloc(n);
    const count = fs.readSync(fd, buf, 0, n, position);
    return buf.subarray(0, count);
  } finally {
    fs.closeSync(fd);
  }
}
function jsonFile(file, stat, report) {
  if (stat.size > 16 * MiB) {
    report.limited = true;
    return null;
  }
  const obj = parse(
    readSpan(file, 0, stat.size)
      .toString('utf8')
      .replace(/^\uFEFF/, '')
  );
  if (!obj) report.errors++;
  return obj;
}
// Retain the session header and a bounded tail. A partially written final record
// is retried on the next poll. Skip oversized lines (e.g. embedded screenshots).
function* lines(file, stat, report, { offset = 0, cap = 8 * MiB, keepHeader = true, accept = null } = {}) {
  if (!Number.isSafeInteger(offset) || offset < 0) {
    report.errors++;
    return;
  }
  const start = Math.max(offset, stat.size - cap);
  if (start > offset) {
    report.limited = true;
    if (keepHeader && !offset) {
      const head = readSpan(file, 0, Math.min(128 * 1024, start));
      const end = head.indexOf(10);
      if (end > 0) {
        const first = parse(
          head
            .subarray(0, end)
            .toString('utf8')
            .replace(/^\uFEFF/, '')
        );
        if (first) yield first;
      }
    }
  }
  if (start >= stat.size) return;
  const buf = readSpan(file, start, stat.size - start);
  let index = 0;
  if (start > offset && readSpan(file, start - 1, 1)[0] !== 10) {
    index = buf.indexOf(10) + 1;
    if (!index) return;
  }
  while (index < buf.length) {
    const end = buf.indexOf(10, index);
    const row = buf.subarray(index, end === -1 ? buf.length : end);
    index = end === -1 ? buf.length : end + 1;
    if (row.length > 2 * MiB) {
      report.limited = true;
      continue;
    }
    if (accept && !accept(row.subarray(0, 512).toString('utf8'))) continue;
    const raw = row.toString('utf8').trim();
    if (!raw) continue;
    const value = parse(raw);
    if (value && typeof value === 'object' && !Array.isArray(value)) yield value;
    else if (end >= 0) report.errors++;
  }
}

// Cache projections only. The input records, including possible tool payloads,
// are deliberately not retained between requests.
const memo = new Map();
function cached(key, stat, report, fn) {
  const fingerprint = [stat.mtimeMs, stat.ctimeMs, stat.size, stat.ino].join(':');
  const old = memo.get(key);
  if (old?.fingerprint === fingerprint) {
    report.errors += old.errors;
    if (old.limited) report.limited = true;
    return old.value;
  }
  const local = { errors: 0, limited: false };
  const value = fn(local);
  memo.set(key, { fingerprint, value, ...local });
  if (memo.size > 800) memo.delete(memo.keys().next().value);
  if (local.limited) report.limited = true;
  report.errors += local.errors;
  return value;
}
function readMany(files, report, read) {
  const result = [];
  for (const { file, stat } of files) {
    try {
      const session = cached(file, stat, report, (local) => read(file, stat, local));
      if (session) result.push(session);
    } catch {
      report.errors++;
    }
  }
  return result;
}
module.exports = {
  parse,
  database,
  versioned,
  optionalDB,
  columns,
  safeStat,
  discover,
  lines,
  jsonFile,
  cached,
  readMany,
  MiB,
};
