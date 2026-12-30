'use strict';
const iconPaths = {
  grid: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
  list: '<path d="M8 5h13M8 12h13M8 19h13M3 5h.5M3 12h.5M3 19h.5"/>',
  columns: '<rect x="2" y="4" width="20" height="16" rx="2"/><path d="M9 4v16m6-16v16"/>',
  recall: '<path d="M3 11a9 9 0 1 1 2 7M3 5v6h5M12 7v5l3 2"/>',
  star: '<path d="m12 2.6 3 6.1 6.7 1-4.9 4.7 1.2 6.7-6-3.2-6 3.2 1.2-6.7-4.9-4.7 6.7-1Z"/>',
  archive:
    '<rect x="3" y="4" width="18" height="4" rx="1.3"/><path d="M5 8v10.5A1.5 1.5 0 0 0 6.5 20h11a1.5 1.5 0 0 0 1.5-1.5V8m-9 5h4"/>',
  layers: '<path d="m3 7 9-4 9 4-9 4zM3 12l9 4 9-4M3 17l9 4 9-4"/>',
  folder: '<path d="M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  briefcase:
    '<rect x="3" y="7" width="18" height="13" rx="2"/><path d="M9 7V5a2 2 0 0 1 2-2h2a2 2 0 0 1 2 2v2m-12 5q9 3 18 0m-9 0v3"/>',
  pencil: '<path d="M4 20l4-1L21 6l-3-3L5 16l-1 4ZM15 6l3 3"/>',
  pen: '<path d="m4 20 3-12 8-3 4 4-3 8zM15 5l2-2 4 4-2 2M4 20l6-6"/><circle cx="11.6" cy="12.4" r="2"/>',
  code: '<path d="m7 7-5 5 5 5M17 7l5 5-5 5M14 4l-4 16"/>',
  note: '<path d="M9 17V5l11-2v12M9 9l11-2"/><ellipse cx="6" cy="17.5" rx="3" ry="2.5"/><ellipse cx="17" cy="15.5" rx="3" ry="2.5"/>',
  game: '<path d="M8 6h8q4 0 5 5l1 6q0 4-4 2l-3-3H9l-3 3q-4 2-4-2l1-6q1-5 5-5ZM6 11h4M8 9v4m7-1h.1m2.9-2h.1"/>',
  mic: '<rect x="9" y="2" width="6" height="13" rx="3"/><path d="M5 10v1a7 7 0 0 0 14 0v-1M12 18v4M9 22h6"/>',
  box: '<path d="m3 7 9-4 9 4v10l-9 4-9-4zM3 7l9 4 9-4M12 11v10M7 5l9 4"/>',
  window: '<rect x="3" y="4" width="18" height="13" rx="2"/><path d="M8 21h8m-4-4v4M3 8h18"/>',
  leaves: '<path d="M20 3Q2 3 4 14q1 8 10 5 7-3 6-16ZM3 21 15 9"/>',
  home: '<path d="M3 10 12 3l9 7v9a2 2 0 0 1-2 2h-5v-7h-4v7H5a2 2 0 0 1-2-2Z"/>',
  search: '<circle cx="10.7" cy="10.7" r="7.3"/><path d="m16 16 5 5"/>',
  arrow: '<path d="M5 12h14m-6-6 6 6-6 6"/>',
  upRight: '<path d="M6 18 18 6M7 6h11v11"/>',
  right: '<path d="m9 6 6 6-6 6"/>',
  down: '<path d="m6 9 6 6 6-6"/>',
  x: '<path d="m6 6 12 12M6 18 18 6"/>',
  help: '<circle cx="12" cy="12" r="9.4"/><path d="M9.3 9a2.7 2.7 0 1 1 4 2.5Q12 12.3 12 14m0 3h.02"/>',
  shield: '<path d="M12 2 4 5v6q0 7 8 11 8-4 8-11V5ZM8 12l3 3 5-6"/>',
  refresh: '<path d="M20 9a8.4 8.4 0 0 0-14.1-3L3 9m0-5v5h5m-4 6a8.4 8.4 0 0 0 14.1 3l2.9-3m0 5v-5h-5"/>',
  eye: '<path d="M2 12q10-15 20 0-10 15-20 0Z"/><circle cx="12" cy="12" r="3"/>',
  eyeOff: '<path d="m3 3 18 18M6 7q-2 2-4 5 6 9 14 6M10 5q7-1 12 7l-3 4M10 10a3 3 0 0 0 4 4"/>',
  menu: '<path d="M3 5h18M3 12h18M3 19h18"/>',
  pulse: '<path d="M2 12h5l3-9 4 18 3-9h5"/>',
  run: '<path d="M20.5 12a8.5 8.5 0 1 1-8.5-8.5"/><path d="M16 4.5l.01.01M19.5 7.8l.01.01" stroke-width="2.5"/>',
  reply: '<path d="M5 4h14q2 0 2 2v10q0 2-2 2H9l-5 3v-4q-1-.5-1-2V6q0-2 2-2ZM8 9h8m-8 4h5"/>',
  alert: '<circle cx="12" cy="12" r="9"/><path d="M12 7v6m0 4v.1"/>',
  ok: '<circle cx="12" cy="12" r="9"/><path d="m8 12 3 3 5-6"/>',
  check: '<path d="m4 12 5 5L20 6"/>',
  checkAll: '<path d="m2 12 5 5L17 6m-6 9 2 2L23 6"/>',
  pause: '<circle cx="12" cy="12" r="9"/><path d="M9.5 9v6m5-6v6"/>',
  time: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  file: '<path d="M5 3h10l4 4v14H5zM14 3v5h5M9 12h6m-6 4h5"/>',
  copy: '<rect x="8" y="8" width="12" height="13" rx="2"/><path d="M16 5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v9q0 2 2 2"/>',
  flag: '<path d="M5 21V4q3-2 7 0 4 2 8 0v10q-4 2-8 0-4-2-7 0"/>',
  people: '<circle cx="9" cy="8" r="3.3"/><path d="M2 20v-2q0-4 7-4t7 4v2M16 5q5 3 0 6m2 3q4 1 4 5"/>',
  sort: '<path d="M4 7h16M4 12h11M4 17h6"/>',
  bookmark: '<path d="M6 4a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v17l-6-4-6 4Z"/>',
};
const I = (name, sz = 18) =>
  `<svg width="${sz}" height="${sz}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">${iconPaths[name] || iconPaths.folder}</svg>`;
document.querySelectorAll('[data-icon]').forEach((el) => (el.innerHTML = I(el.dataset.icon)));

const $ = (id) => document.getElementById(id);
const esc = (v) =>
  String(v ?? '').replace(
    /[&<>"']/g,
    (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]
  );
const storage = {
  get(k, fallback) {
    try {
      return localStorage.getItem('tk.' + k) ?? fallback;
    } catch {
      return fallback;
    }
  },
  set(k, v) {
    try {
      localStorage.setItem('tk.' + k, v);
    } catch {}
  },
};
function choice(key, options, fallback) {
  const v = storage.get(key, fallback);
  return options.includes(v) ? v : fallback;
}
let lang = choice('lang', ['zh', 'en'], navigator.language.startsWith('zh') ? 'zh' : 'en');
let hidden = storage.get('hide', '0') === '1';
let mode = choice('mode', ['grid', 'list', 'columns'], 'grid');
let sort = choice('sort', ['smart', 'time', 'project'], 'smart');
let db = { tasks: [], reports: [], reviewedAt: 0, at: 0 },
  isOffline = false,
  loading = false,
  generation = 0;
let opened = '',
  view = 'home',
  projectId = '',
  query = '',
  source = '',
  filter = '',
  range = 'hour',
  pageSize = 48;
const tr = (zh, en) => (lang === 'zh' ? zh : en);
const DAY = 86400000;
const hm = (t, secs = false) =>
  t
    ? new Date(t).toLocaleTimeString('en-GB', {
        hour12: false,
        hour: '2-digit',
        minute: '2-digit',
        ...(secs ? { second: '2-digit' } : {}),
      })
    : '—';
const full = (t) =>
  t ? new Date(t).toLocaleString(tr('zh-CN', 'en-GB'), { dateStyle: 'medium', timeStyle: 'short' }) : '—';
function ago(t) {
  if (!t) return '—';
  const min = Math.floor((Date.now() - t) / 60000);
  if (min < 1) return tr('刚刚', 'now');
  if (min < 60) return min + tr(' 分钟前', 'm ago');
  if (min < 1440) return Math.floor(min / 60) + tr(' 小时前', 'h ago');
  return Math.floor(min / 1440) + tr(' 天前', 'd ago');
}
function setHTML(el, html) {
  if (el.dataset.rendered === 'yes' && el.lastHTML === html) return;
  el.innerHTML = html;
  el.lastHTML = html;
  el.dataset.rendered = 'yes';
}
function label(el, s) {
  el.title = s;
  el.setAttribute('aria-label', s);
}
let timer;
function message(s) {
  $('toast').textContent = s;
  $('toast').hidden = false;
  clearTimeout(timer);
  timer = setTimeout(() => ($('toast').hidden = true), 3000);
}
const byId = (id) => db.tasks.find((t) => t.id === id);
const starred = (t) => t.pref.star ?? t.nativePin;
const saved = (t) => t.pref.collected === t.revision;
const handled = (t, q) => t.pref.forTurn === t.turn && t.pref.handled?.includes(q.key);
const waiting = (t) => t.pending.find((q) => !handled(t, q));
const fresh = (t) =>
  t.pref.seen !== t.revision &&
  !!(t.pref.seen || t.unread || (db.reviewedAt && t.eventTime > db.reviewedAt));
const closed = (t) => ['done', 'reply', 'interrupted', 'failed', 'history'].includes(t.status);
const working = (t) =>
  !saved(t) &&
  t.status !== 'history' &&
  (Date.now() - t.activity < 7 * DAY || !closed(t) || waiting(t) || starred(t) || t.pref.note);
const needs = (t) => ['failed', 'quiet', 'unknown', 'interrupted'].includes(t.status);
const attention = (t) => !!waiting(t) || needs(t);
const stateKey = (t) => (waiting(t) ? 'waiting' : t.status === 'waiting' ? 'ack' : t.status);
const textOf = (t) =>
  t.awaitingUpdate
    ? tr('你已回复，等待新进展。', 'Your reply was sent. Waiting for an update.')
    : waiting(t)?.questions[0] || t.text || tr('尚无文字进展。', 'No visible update yet.');
const matches = (t) => !source || t.source === source;
const masked = () => tr('内容已隐藏', 'Content hidden');
const show = (v) => (hidden ? masked() : esc(v));
const title = (t) =>
  hidden ? tr('会话 ', 'Session ') + (db.tasks.indexOf(t) + 1) : t.pref.alias || t.title;
const harness = (t) => t.label || db.reports.find((x) => x.id === t.source)?.name || t.source;
function statuses() {
  return {
    running: [tr('进行中', 'Running'), 'run', 'green'],
    queued: [tr('排队中', 'Queued'), 'time', 'violet'],
    quiet: [tr('较久无更新', 'Quiet'), 'pause', 'gold'],
    waiting: [tr('等我答复', 'Needs input'), 'reply', 'coral'],
    ack: [tr('已标记处理', 'Reviewed'), 'check', 'slate'],
    done: [tr('本轮完成', 'Completed'), 'ok', 'blue'],
    reply: [tr('已回复', 'Replied'), 'check', 'blue'],
    failed: [tr('失败', 'Failed'), 'alert', 'red'],
    interrupted: [tr('已中断', 'Interrupted'), 'pause', 'gold'],
    unknown: [tr('状态未知', 'Unknown'), 'help', 'slate'],
    history: [tr('历史记录', 'History'), 'archive', 'slate'],
  };
}
const filters = () => ({
  active: [tr('进行中', 'Active'), 'run', (t) => ['running', 'queued'].includes(t.status) && !waiting(t)],
  ask: [tr('等我答复', 'Needs input'), 'reply', waiting],
  needs: [tr('需检查', 'To review'), 'alert', (t) => needs(t) && !waiting(t)],
  done: [tr('已有结果', 'Results'), 'ok', (t) => ['done', 'reply'].includes(t.status) && !waiting(t)],
});
const panels = () => ({
  home: [tr('任务总览', 'Overview'), 'grid', working],
  recap: [tr('离开后回顾', 'Catch up'), 'recall', () => true],
  starred: [tr('星标关注', 'Starred'), 'star', starred],
  saved: [tr('已收好', 'Filed away'), 'archive', saved],
  all: [tr('全部会话', 'All sessions'), 'layers', () => true],
});
function state(t) {
  const k = stateKey(t),
    [label, icon, color] = statuses()[k] || statuses().unknown;
  const text = waiting(t)?.soft
    ? tr('可能待答复', 'Check reply')
    : t.sleepUntil > Date.now() && k === 'running'
      ? tr('等待唤醒', 'Sleeping')
      : label;
  return `<span class="state ${color} ${k}">${I(icon, 15)}${text}</span>`;
}
function star(t) {
  const on = starred(t),
    txt = on ? tr('取消星标', 'Unstar') : tr('加星标', 'Star');
  return `<button class="bare star ${on ? 'on' : ''}" aria-label="${txt}" title="${txt}" aria-pressed="${!!on}" data-do="star" data-id="${t.id}">${I('star', 17)}</button>`;
}
function projects() {
  const all = new Map(),
    palette = [
      ['layers', 'green'],
      ['code', 'violet'],
      ['note', 'blue'],
      ['box', 'gold'],
      ['window', 'coral'],
      ['folder', 'purple'],
    ];
  for (const t of db.tasks) {
    if (!all.has(t.project)) {
      const i = all.size,
        [icon, color] = palette[i % palette.length];
      all.set(t.project, {
        id: t.project,
        name: hidden ? tr('项目 ', 'Project ') + (i + 1) : t.projectName,
        icon,
        color,
        n: 0,
      });
    }
    if (matches(t)) all.get(t.project).n++;
  }
  return all;
}
let groups;
function pill(t) {
  const p = groups.get(t.project);
  return `<span class="tag ${p.color}">${I(p.icon, 14)}<span>${esc(p.name)}</span></span>`;
}
function localize() {
  document.documentElement.lang = tr('zh-CN', 'en');
  document.title = 'ThreadKite · ' + tr('纸鸢看板', 'Agent dashboard');
  $('skip').textContent = tr('跳转到任务', 'Skip to tasks');
  $('lang').textContent = tr('English', '简体中文');
  $('local').textContent = tr('仅本机访问', 'Local only');
  $('subtitle').textContent = db.demo
    ? tr('纸鸢看板 · 模拟数据', 'Demo workspace')
    : tr('纸鸢看板 · 本地', 'Local workspace');
  $('about').textContent = tr('数据源与使用说明', 'Sources & guide');
  $('search').placeholder = hidden
    ? tr('隐私模式', 'Privacy mode')
    : tr('搜索会话或项目', 'Search sessions');
  $('search').disabled = hidden;
  $('shortcut').textContent = /Mac/.test(navigator.platform) ? '⌘ K' : 'Ctrl K';
  label($('search'), $('search').placeholder);
  label($('refresh'), tr('立即刷新', 'Refresh now'));
  label($('privacy'), hidden ? tr('显示内容', 'Show content') : tr('隐藏内容', 'Hide content'));
  $('privacy').setAttribute('aria-pressed', hidden);
  setHTML($('privacy'), I(hidden ? 'eyeOff' : 'eye'));
  $('date').textContent = new Date().toLocaleDateString(tr('zh-CN', 'en-US'), {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
  });
  $('sync-time').textContent = isOffline
    ? tr('离线', 'Offline')
    : db.at
      ? hm(db.at, true)
      : tr('同步中', 'Syncing');
  document.body.classList.toggle('offline', isOffline);
  const errors = db.reports.filter((r) => r.errors);
  $('notice').hidden = !isOffline && !errors.length;
  $('notice').textContent = isOffline
    ? tr(
        '同步失败，正在显示最后一次的本机记录。请检查服务是否仍在运行。',
        'Offline. Showing the last snapshot. Check that ThreadKite is still running.'
      )
    : tr(
        '部分记录读取失败，请查看「数据源与使用说明」。',
        'Some records could not be read. See Sources & guide. '
      ) + errors.map((r) => r.name).join(', ');
}
function drawNav() {
  const subset = db.tasks.filter(matches);
  setHTML(
    $('nav'),
    Object.entries(panels())
      .map(([k, [name, ico, test]]) => {
        const on = !query && view === k;
        return `<button data-do="nav" data-value="${k}" class="nav-btn ${on ? 'selected' : ''}" ${on ? 'aria-current="page"' : ''}>${I(ico)}<span>${name}</span>${k === 'recap' ? '' : '<b>' + subset.filter(test).length + '</b>'}</button>`;
      })
      .join('')
  );
  setHTML(
    $('source-picker'),
    `<label for="source">${tr('来源', 'Harness')}</label><select id="source"><option value="">${tr('全部来源', 'All harnesses')}</option>${db.reports.map((r) => `<option value="${r.id}" ${source === r.id ? 'selected' : ''}>${esc(r.name)} (${r.count})</option>`).join('')}</select>`
  );
  const visible = [...groups.values()].filter((p) => p.n || p.id === projectId);
  setHTML(
    $('project-list'),
    `<div class="side-label"><span>${tr('项目', 'Projects')}</span><span>${visible.length}</span></div>` +
      visible
        .map((p) => {
          const on = !query && view === 'project' && projectId === p.id;
          return `<button class="nav-btn proj ${on ? 'selected' : ''}" data-do="project" data-id="${p.id}" ${on ? 'aria-current="page"' : ''}><span class="proj-dot ${p.color}">${I(p.icon, 17)}</span><span>${esc(p.name)}</span><b>${p.n}</b></button>`;
        })
        .join('')
  );
}

function matching() {
  return db.tasks.filter(matches).filter((t) => {
    if (query)
      return (
        !hidden &&
        [
          t.pref.note,
          t.pref.alias,
          t.title,
          t.goal,
          t.projectName,
          harness(t),
          ...t.log.map((e) => e.text),
          ...t.pending.map((q) => q.title),
        ]
          .join(' ')
          .toLowerCase()
          .includes(query)
      );
    return view === 'project' ? t.project === projectId : panels()[view][2](t);
  });
}
function drawHero(scope) {
  $('banner').hidden = !!query || view === 'recap';
  if ($('banner').hidden) return;
  setHTML(
    $('banner'),
    `<div class="stats" role="group" aria-label="${tr('按状态筛选', 'Filter by status')}">${Object.entries(
      filters()
    )
      .map(
        ([k, [s, i, fn]]) =>
          `<button class="stat ${k} ${filter === k ? 'chosen' : ''}" data-do="filter" data-value="${k}" aria-pressed="${filter === k}"><span>${I(i, 17)}${s}</span><strong>${scope.filter(fn).length}</strong></button>`
      )
      .join('')}</div>`
  );
}
function controls(scope, list) {
  const selected =
    filters()[filter]?.[0] || { fresh: tr('新动态', 'New'), attention: tr('待处理', 'Attention') }[filter];
  const toggles = [
    ['grid', tr('卡片', 'Grid')],
    ['list', tr('列表', 'List')],
    ['columns', tr('分栏看板', 'Kanban')],
  ];
  const n = scope.filter(fresh).length;
  const opts = [
    ['smart', tr('智能排序', 'Priority')],
    ['time', tr('最近更新', 'Latest')],
    ['project', tr('按项目', 'Project')],
  ];
  setHTML(
    $('controls'),
    `<div class="row-head"><h2>${query ? tr('搜索结果', 'Matches') : tr('任务', 'Sessions')}<span class="quantity">${list.length}</span></h2>
    ${selected ? `<button class="chip" data-do="filter" data-value="">${selected}${I('x', 14)}</button>` : n ? `<button class="fresh-only" data-do="filter" data-value="fresh"><i class="new-dot"></i>${tr('新动态', 'New')} ${n}</button>` : ''}</div>
    <div class="switches"><div class="sort">${I('sort', 16)}<select aria-label="${tr('排序', 'Sort')}" id="sort">${opts.map(([k, s]) => `<option value="${k}" ${sort === k ? 'selected' : ''}>${s}</option>`).join('')}</select>${I('down', 13)}</div>
    <div class="switch" role="group" aria-label="${tr('视图', 'View')}">${toggles.map(([k, s]) => `<button class="bare ${mode === k ? 'on' : ''}" data-do="mode" data-value="${k}" aria-pressed="${mode === k}" aria-label="${s}" title="${s}">${I(k, 16)}</button>`).join('')}</div></div>`
  );
}
function openLink(t, detail = false) {
  const cls = detail ? 'primary-btn' : 'link';
  if (!hidden && !db.demo && t.source === 'codex' && /^[0-9a-f-]{36}$/i.test(t.nativeId))
    return `<a href="codex://threads/${t.nativeId}" class="${cls}">${tr('原会话', 'Codex')}${I('upRight', 14)}</a>`;
  if (detail)
    return !hidden && !db.demo && t.nativeId
      ? `<button class="small-btn" data-do="copy" data-id="${t.id}">${I('copy', 15)}${tr('复制会话 ID', 'Copy session ID')}</button>`
      : '';
  return `<button class="link" data-id="${t.id}" data-do="detail" aria-label="${tr('查看详情', 'Open details')}">${I('arrow', 16)}</button>`;
}
function card(t) {
  const n = t.children.length,
    files = t.files.length;
  return `<article class="task" data-task="${t.id}">
    <div class="task-top">${pill(t)}<span class="ago" title="${full(t.activity)}">${fresh(t) ? '<i class="new-dot"></i>' : ''}${ago(t.activity)}</span>${star(t)}</div>
    <button type="button" class="body" data-do="detail" data-id="${t.id}">
      <span class="task-title">${esc(title(t))}</span>
      <span class="excerpt">${show(textOf(t))}</span>
      ${t.pref.note && !hidden ? `<span class="next-preview"><span class="label-note">${tr('下一步', 'Next')}</span>${esc(t.pref.note)}</span>` : ''}
    </button>
    <div class="task-foot">${state(t)}
      <span class="source-name">${t.source === 'feed' && hidden ? 'Custom' : esc(harness(t))}</span>
      ${n ? `<span class="hint">${I('people', 14)}${t.children.filter((c) => c.status === 'done').length}/${n}</span>` : files ? `<span class="hint">${I('file', 14)}${files}</span>` : ''}
      ${openLink(t)}
    </div></article>`;
}
function empty(icon, name, desc = '', action = '', button = '') {
  return `<div class="empty"><div class="empty-icon">${I(icon, 26)}</div><h3>${esc(name)}</h3><p>${esc(desc)}</p>${action ? `<button class="small-btn" data-do="${action}">${button}</button>` : ''}</div>`;
}
function priority(t) {
  return waiting(t) ? 0 : starred(t) ? 1 : ['running', 'queued'].includes(t.status) ? 2 : needs(t) ? 3 : 4;
}
function order(a, b) {
  const result =
    sort === 'smart'
      ? priority(a) - priority(b)
      : sort === 'project'
        ? groups.get(a.project).name.localeCompare(groups.get(b.project).name)
        : 0;
  return result || b.activity - a.activity;
}
function mainList(scope) {
  const test = filters()[filter]?.[2] || { fresh, attention }[filter] || (() => true);
  const list = scope.filter(test).sort(order);
  controls(scope, list);
  if (!list.length) {
    const none = !db.tasks.length;
    const hint = none
      ? tr(
          '启动一个支持的助手，或用 --demo 预览示例任务。',
          'Start a supported agent or try the --demo flag.'
        )
      : tr('试试切换筛选或查看全部会话。', 'Clear the filters or open all sessions.');
    setHTML(
      $('content'),
      empty(
        none ? 'layers' : 'search',
        none
          ? tr('等待第一条会话', 'Waiting for your first session')
          : tr('这里没有匹配项', 'No matching sessions'),
        hint,
        none ? 'help' : 'reset',
        none ? tr('检查数据源', 'Check sources') : tr('查看全部', 'View all')
      )
    );
    return;
  }
  let html;
  if (mode === 'columns') {
    const lanes = [
      [tr('进行中', 'In progress'), 'green', 0],
      [tr('待处理', 'Needs attention'), 'gold', 1],
      [tr('已有结果', 'Results'), 'blue', 2],
    ];
    const lane = (t) => (attention(t) ? 1 : closed(t) || t.status === 'waiting' ? 2 : 0);
    html = `<div class="lanes">${lanes
      .map(([name, color, n]) => {
        const items = list.filter((t) => lane(t) === n);
        return `<section class="lane ${color}"><h3>${name}<span>${items.length}</span></h3>${items.slice(0, pageSize).map(card).join('') || '<div class="empty-lane">—</div>'}</section>`;
      })
      .join('')}</div>`;
    if (lanes.every(([, , n]) => list.filter((t) => lane(t) === n).length <= pageSize))
      return setHTML($('content'), html);
  } else
    html = `<div class="cards ${mode === 'list' ? 'rows' : ''}">${list.slice(0, pageSize).map(card).join('')}</div>`;
  setHTML(
    $('content'),
    html +
      (list.length > pageSize
        ? `<div class="more"><button class="small-btn" data-do="more">${tr('加载更多', 'Load more')}</button></div>`
        : '')
  );
}
function reason(t) {
  if (waiting(t)) return waiting(t).questions[0];
  return (
    {
      quiet: tr(
        '超过 15 分钟没有更新，建议确认是否仍在运行。',
        'No activity for 15 minutes. Check whether the agent is still running.'
      ),
      interrupted: tr(
        '上轮中断，请检查最后的进度。',
        'The last turn stopped early. Check the last update.'
      ),
      failed: tr(
        '发现失败标记，请到原会话检查原因。',
        'The last turn failed. Check the session for details.'
      ),
      unknown: tr('没有足够的记录判断状态。', 'There is too little information to infer the state.'),
    }[t.status] || textOf(t)
  );
}
function drawRail(scope) {
  const items = scope
    .filter((t) => attention(t) && !saved(t))
    .sort((a, b) => Number(!waiting(a)) - Number(!waiting(b)) || b.activity - a.activity);
  const files = hidden
    ? []
    : scope
        .flatMap((t) => t.files.map((f) => ({ ...f, t })))
        .sort((a, b) => b.at - a.at)
        .slice(0, 3);
  const alerts = items
    .slice(0, 3)
    .map(
      (t) => `<div class="action"><button class="action-main" data-do="detail" data-id="${t.id}">
    <span class="action-info">${state(t)}<span class="muted">${ago(t.activity)}</span>${I('right', 16)}</span>
    <strong>${esc(title(t))}</strong><span class="reason">${show(reason(t))}</span>
  </button></div>`
    )
    .join('');
  const events = scope
    .slice()
    .sort((a, b) => b.eventTime - a.eventTime)
    .slice(0, 5);
  setHTML(
    $('rail'),
    `<section class="rail-box attention">
    <div class="rail-head"><h2>${I('flag', 17)}${tr('待我处理', 'Needs attention')}<span class="quantity">${items.length}</span></h2>${items.length > 3 ? `<button class="plain" data-do="filter" data-value="attention">${tr('全部', 'All')}${I('right', 13)}</button>` : ''}</div>
    ${alerts || `<div class="all-clear">${I('checkAll', 25)}<strong>${tr('暂无待处理事项', 'All clear')}</strong><p>${tr('需要确认的问题会显示在这里。', 'Requests for input will appear here.')}</p></div>`}</section>
    ${files.length ? `<section class="rail-box recent-files"><div class="rail-head"><h2>${I('folder', 17)}${tr('最近交付', 'Recent files')}</h2></div><div class="quick-files">${files.map((f) => `<div class="quick-file"><button class="quick-info" data-do="detail" data-id="${f.t.id}"><span class="quick-type">${I('file', 16)}</span><span><strong>${esc(f.label || f.name)}</strong><small>${esc(f.t.projectName)} · ${ago(f.at)}</small></span></button><button class="bare locate" data-do="reveal" data-key="${f.key}" aria-label="${tr('定位文件', 'Reveal file')}">${I('folder', 16)}</button></div>`).join('')}</div></section>` : ''}
    ${
      events.length
        ? `<section class="rail-box activity"><div class="rail-head"><h2>${I('pulse', 18)}${tr('最近动态', 'Latest activity')}</h2><button data-do="nav" data-value="recap" class="plain">${tr('回顾', 'Recap')}${I('right', 13)}</button></div>
    <div class="timeline">${events.map((t) => `<button class="moment" data-do="detail" data-id="${t.id}"><i></i><span class="moment-line"><strong>${esc(title(t))}</strong><time>${hm(t.eventTime)}</time></span><span class="moment-snippet">${show(textOf(t))}</span></button>`).join('')}</div></section>`
        : ''
    }`
  );
}

function recap(scope) {
  const now = Date.now();
  const choices = {
    hour: [tr('近一小时', '1 hour'), now - 3600000],
    today: [tr('今天', 'Today'), new Date().setHours(0, 0, 0, 0)],
    week: [tr('近七天', '7 days'), now - 7 * DAY],
  };
  if (db.reviewedAt) choices.since = [tr('上次回顾后', 'Since review'), db.reviewedAt];
  const since = (choices[range] || choices.hour)[1];
  const rows = scope
    .filter((t) => Math.max(t.eventTime, t.activity) >= since)
    .sort((a, b) => b.eventTime - a.eventTime);
  setHTML(
    $('controls'),
    `<div class="row-head"><h2>${tr('更新', 'Updates')}<span class="quantity">${rows.length}</span></h2></div>
    <div class="segment">${Object.entries(choices)
      .map(
        ([key, [name]]) =>
          `<button class="${range === key ? 'on' : ''}" data-do="range" data-value="${key}">${name}</button>`
      )
      .join('')}</div>`
  );
  const intro = `<div class="recap-intro">${I('recall', 16)} ${tr('起于 ', 'From ')}${full(since)}<span class="spacer"></span>${!source ? `<button class="small-btn" data-do="markAll">${I('checkAll', 15)}${tr('全部标为已读', 'Mark all read')}</button>` : ''}</div>`;
  const details = rows
    .slice(0, pageSize)
    .map((t) => {
      const updates = [
        ...t.pending.filter((q) => !handled(t, q)).map((q) => ({ time: q.at, text: q.title })),
        ...t.log,
        ...t.older.map((e) => ({ time: e.at, text: e.text })),
      ]
        .filter((e) => e.time >= since && e.text)
        .sort((a, b) => b.time - a.time)
        .slice(0, 4);
      if (!updates.length)
        updates.push({
          time: t.activity,
          text: tr(
            '状态或工具活动有变化，没有新的文字消息。',
            'Activity recorded without a new visible message.'
          ),
        });
      return `<article class="digest"><div class="digest-head">${pill(t)}<button class="digest-title" data-do="detail" data-id="${t.id}">${esc(title(t))}</button>${fresh(t) ? `<span class="new-tag">${tr('新动态', 'New')}</span>` : ''}${star(t)}</div>
      <div class="digest-lines">${updates.map((e) => `<div><time title="${full(e.time)}">${hm(e.time)}</time><p>${show(e.text)}</p></div>`).join('')}</div>
      <div class="digest-foot">${state(t)}<button class="text-btn" data-do="detail" data-id="${t.id}">${tr('查看详情', 'Details')}${I('right', 14)}</button></div></article>`;
    })
    .join('');
  setHTML(
    $('content'),
    intro +
      (details || empty('checkAll', tr('这段时间没有更新', 'No updates during this period'))) +
      (rows.length > pageSize
        ? `<button class="small-btn" data-do="more">${tr('加载更多', 'Load more')}</button>`
        : '')
  );
}
function draw() {
  groups = projects();
  localize();
  if (!db.at) return;
  drawNav();
  const scope = matching();
  const isRecap = view === 'recap' && !query;
  $('heading').textContent = query
    ? tr('搜索', 'Search')
    : view === 'project'
      ? groups.get(projectId)?.name || tr('项目', 'Project')
      : panels()[view][0];
  const rail =
    !query && !isRecap && ['home', 'project'].includes(view) && mode !== 'columns' && scope.length > 0;
  $('work').className = rail ? 'has-rail' : 'full';
  $('rail').hidden = !rail;
  drawHero(scope);
  if (isRecap) recap(scope);
  else mainList(scope);
  if (rail) drawRail(scope);
  else setHTML($('rail'), '');
  const n = db.reports.filter((r) => r.count).length;
  const limited = db.reports.some((r) => r.limited);
  setHTML(
    $('foot'),
    `<button class="plain" data-do="help">${I('shield', 14)}${db.demo ? tr('演示数据 · 关闭服务后重置', 'Demo · resets on restart') : tr(n + ' 个来源 · 每 10 秒刷新', n + ' sources · refreshes every 10s')}${limited ? tr(' · 已限制读取范围', ' · limited history') : ''}</button>`
  );
  if (opened && $('drawer').open) updatePanel();
}
function explain(t) {
  if (waiting(t))
    return waiting(t).soft
      ? tr(
          '根据文字推测可能需要你操作，请回到原会话确认。',
          'The wording suggests you might need to act. Confirm in the original session.'
        )
      : tr(
          '在原工具中回复。这里的处理标记只保存在本机看板。',
          'Reply in the original tool. Reviewing a question here only updates your board.'
        );
  if (t.sleepUntil > Date.now()) return tr('计划唤醒时间 ', 'Scheduled wake-up ') + full(t.sleepUntil);
  if (needs(t)) return reason(t);
  if (t.status === 'reply')
    return tr(
      '发现了文字回复，尚未读到明确的结束标记。',
      'A text reply was recorded. Completion has not been confirmed.'
    );
  if (t.status === 'done')
    return tr(
      '当前轮次已结束，项目验收仍由你决定。',
      'The latest turn ended. Review its output before closing the project.'
    );
  if (t.status === 'history')
    return tr('这是一条迁入的历史会话。', 'This session was imported from history.');
  if (t.status === 'waiting')
    return tr('已标记处理，等待数据源更新。', 'Reviewed locally. Waiting for the source to update.');
  return tr(
    '状态来自本地记录。长时间没有更新时，请检查原会话。',
    'Status comes from local records. Check the original session if progress stalls.'
  );
}
function info(t) {
  const section = (name, icon, body) =>
    body ? `<section class="section"><h3>${I(icon, 17)}${name}</h3>${body}</section>` : '';
  const log = (time, text) => `<div class="log-line"><time>${full(time)}</time><p>${esc(text)}</p></div>`;
  return (
    t.pending
      .map(
        (
          q
        ) => `<section class="question ${handled(t, q) ? 'resolved' : ''}"><h3>${I('reply', 17)}${q.soft ? tr('可能需要确认', 'Possible request') : tr('需要确认', 'Question')}</h3>
      ${q.questions.map((text) => `<p>${esc(text)}</p>`).join('')}<div class="q-actions">
      <button class="small-btn" data-do="handled" data-id="${t.id}" data-key="${q.key}">${handled(t, q) ? tr('撤销处理标记', 'Undo review') : tr('标记已处理', 'Mark reviewed')}</button></div></section>`
      )
      .join('') +
    section(
      tr('最新进展', 'Latest update'),
      'pulse',
      `<p>${esc(t.awaitingUpdate ? textOf(t) : t.text || tr('尚无消息', 'No messages yet.'))}</p><p class="explain">${esc(explain(t))}</p>`
    ) +
    section(
      tr('本轮目标', 'Current request'),
      'flag',
      t.goal && t.goal !== t.text ? `<p>${esc(t.goal)}</p>` : ''
    ) +
    section(
      tr('交付文件', 'Files'),
      'folder',
      t.files
        .map(
          (f) =>
            `<div class="file-row"><div><strong>${esc(f.label || f.name)}</strong><small>${esc(f.name)}</small></div><button class="small-btn" data-do="reveal" data-key="${f.key}">${tr('定位', 'Reveal')}</button></div>`
        )
        .join('')
    ) +
    section(
      tr('子任务', 'Subtasks'),
      'people',
      t.children
        .map(
          (c) =>
            `<div class="child"><div><strong>${esc(c.name)}</strong>${state({ ...c, pending: [] })}</div><p>${esc(c.text)}</p></div>`
        )
        .join('')
    ) +
    section(
      tr('更早的进展', 'Earlier updates'),
      'time',
      t.log
        .slice(1)
        .map((e) => log(e.time, e.text))
        .join('')
    ) +
    section(
      tr('往期回顾', 'Previous turns'),
      'recall',
      t.older.map((e) => log(e.at, e.text || statuses()[e.status]?.[0])).join('')
    )
  );
}
const closeBtn = () =>
  `<button class="bare" data-do="close" aria-label="${tr('关闭', 'Close')}">${I('x')}</button>`;
let draftId = '',
  draftTimer,
  writeChain = Promise.resolve();
function updatePanel(init = false) {
  const t = byId(opened);
  if (!t) {
    if ($('next') && draftId) {
      $('note-status').textContent = tr(
        '暂时无法保存，请保留草稿。',
        'Session unavailable. Keep a copy of your draft.'
      );
      return;
    }
    $('drawer').close();
    return;
  }
  if (init) {
    $('panel').innerHTML = `<div id="detail-top"></div><div class="detail-scroll">${
      hidden
        ? ''
        : `
      <form id="rename-form" hidden><label for="alias">${tr('看板标题', 'Local title')}</label><div><input id="alias" maxlength="60" value="${esc(t.pref.alias)}" placeholder="${tr('留空恢复默认标题', 'Clear to restore original')}"><button class="small-btn">${tr('保存', 'Save')}</button></div></form>
      <form id="note-form"><div class="note-label"><label for="next">${tr('我的下一步', 'My next step')}</label><span id="note-status" class="muted">${tr('仅保存在本机', 'Local only')}</span></div>
      <textarea id="next" maxlength="600" rows="2" placeholder="${tr('记下要验收的内容，下次直接继续…', 'Leave a note for your next visit…')}">${esc(t.pref.note)}</textarea><button id="save-note" class="small-btn" hidden>${tr('保存', 'Save')}</button></form>`
    }<div id="detail-info"></div></div>
      <div class="drawer-actions" id="detail-actions"></div>`;
    $('next')?.addEventListener('input', () => {
      draftId = opened;
      $('save-note').hidden = false;
      $('note-status').textContent = tr('尚未保存', 'Unsaved');
      clearTimeout(draftTimer);
      draftTimer = setTimeout(saveNote, 750);
    });
    $('note-form')?.addEventListener('submit', (e) => {
      e.preventDefault();
      saveNote();
    });
    $('rename-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      if ((await change(byId(opened), 'alias', $('alias').value)) && $('rename-form'))
        $('rename-form').hidden = true;
    });
  }
  setHTML(
    $('detail-top'),
    `<div class="panel-top">${pill(t)}${state(t)}<span class="spacer"></span>${star(t)}${closeBtn()}</div>
    <div class="detail-leading"><div class="detail-title"><h2 id="panel-title">${esc(title(t))}</h2>${hidden ? '' : `<button class="bare" data-do="rename" aria-label="${tr('编辑标题', 'Rename')}">${I('pencil', 16)}</button>`}</div>
    <div class="subtle">${hidden && t.source === 'feed' ? 'Custom' : esc(harness(t))} · ${full(t.activity)}${t.queued ? tr(' · 排队 ', ' · Queued ') + t.queued : ''}</div></div>`
  );
  setHTML(
    $('detail-info'),
    hidden ? empty('eyeOff', masked(), '', 'privacy', tr('显示内容', 'Show content')) : info(t)
  );
  const actions =
    (closed(t) && !waiting(t)
      ? `<button class="small-btn" data-id="${t.id}" data-do="collect">${I('archive', 16)}${saved(t) ? tr('移回总览', 'Restore') : tr('收好本轮', 'File away')}</button>`
      : '') + openLink(t, true);
  $('detail-actions').hidden = !actions;
  setHTML($('detail-actions'), actions);
}
function saveNote() {
  clearTimeout(draftTimer);
  if (!draftId || !$('next')) return writeChain;
  const id = draftId,
    value = $('next').value;
  writeChain = writeChain.then(async () => {
    if (!draftId) return true;
    const ok = await change(byId(id), 'note', value);
    if (draftId === id && $('next')?.value === value) {
      $('save-note').hidden = !!ok;
      $('note-status').textContent = ok
        ? tr('已保存', 'Saved')
        : tr('保存失败，请重试', 'Save failed. Retry.');
      if (ok) draftId = '';
    }
    return ok;
  });
  return writeChain;
}
async function closePanel() {
  await saveNote();
  if (draftId && !window.confirm(tr('备注尚未保存，仍要关闭吗？', 'Note not saved. Close anyway?'))) return;
  draftId = '';
  opened = '';
  $('drawer').close();
  $('panel').innerHTML = '';
}

function help() {
  opened = '';
  $('panel').innerHTML =
    `<div class="panel-top help-top"><h2 id="panel-title">${tr('数据源与使用说明', 'Sources & guide')}</h2>${closeBtn()}</div>
    <div class="detail-scroll help-copy">
    <h3>${db.demo ? tr('演示模式', 'Demo workspace') : tr('本机数据源', 'Local sources')}</h3>
    <p>${
      db.demo
        ? tr(
            '以下项目和任务全部虚构，不读取本机的会话。停止服务会清空演示备注。',
            'All projects and sessions are fictional. The demo reads no local sessions. Notes reset when the server stops.'
          )
        : tr(
            '每个来源最多读取 ' + db.limit + ' 个近期文件或会话。详细接入方式见 ADAPTERS.md。',
            'Up to ' + db.limit + ' recent files or sessions per source. See ADAPTERS.md for setup.'
          )
    }</p>
    ${db.reports.map((r) => `<div class="source-row"><div><strong>${esc(r.name)}</strong><small>${esc(r.format)} ${r.errors ? r.errors + tr(' 个读取错误', ' read errors') : ''} ${r.limited ? tr('读取受限', 'Limited history') : ''}</small></div><span>${r.available ? r.count + tr(' 条', ' sessions') : tr('未检测到', 'Not found')}</span></div>`).join('')}
    <h3>${tr('离开一会儿之后', 'Catching up')}</h3><p>${tr('总览显示近七天和持续关注的会话。点数字筛选任务，或在回顾页按时间看进展。标记全部已读会设置下次回顾的起点。', 'Overview includes recent sessions from the past week and ongoing work. Select a number to filter. Catch up shows changes over time. Mark all read sets your next review point.')}</p>
    <h3>${tr('如何判断状态', 'Reading the signals')}</h3><p>${tr('进行中表示记录仍未结束。15 分钟没有新活动显示为较久无更新。已回复只代表看见文字，明确结束后才算本轮完成。请回到原工具处理问题，收好本轮后有新进展会自动恢复。', 'Running is inferred from the log. After 15 minutes of inactivity it changes to Quiet. Replied means text appeared without a clear end signal. Answer questions in the original tool. Filed sessions reappear when their revision changes.')}</p>
    <h3>${tr('隐私', 'Privacy')}</h3><p>${tr('默认仅监听本机。备注、星标和别名只写入看板数据目录。眼睛按钮可在屏幕上隐藏内容，不能保证导出的内容安全。公开演示请使用 --demo。', 'The server listens on loopback. Notes, stars and titles stay in the board data directory. The eye button masks the screen only. Use --demo for public screenshots.')}</p>
  </div>`;
  $('drawer').showModal();
}
async function request(route, data) {
  const headers = { 'X-Board-Client': 'threadkite' };
  const options = { headers, cache: 'no-store', signal: AbortSignal.timeout(18000) };
  if (data) {
    options.method = 'POST';
    headers['Content-Type'] = 'application/json';
    headers['X-Board-Key'] = db.sessionKey;
    options.body = JSON.stringify(data);
  }
  const response = await fetch('/api/' + route, options);
  if (!response.ok) throw new Error(String(response.status));
  return response.json();
}
async function change(t, action, value) {
  if (!t) return false;
  try {
    const result = await request('action', { id: t.id, turn: t.turn, revision: t.revision, action, value });
    generation++;
    const current = byId(t.id);
    if (current) current.pref = result.pref;
    draw();
    return true;
  } catch (e) {
    message(
      e.message === '409'
        ? tr('会话刚有变化。已刷新，请重试。', 'The session changed. Refreshing. Try again.')
        : tr('操作失败，请刷新后重试。', 'Action failed. Refresh and try again.')
    );
    sync();
    return false;
  }
}
async function sync(manual = false) {
  if (loading) return;
  const before = generation;
  loading = true;
  $('refresh').classList.add('spin');
  try {
    const result = await request('board');
    if (generation !== before) return;
    db = result;
    isOffline = false;
    if (manual) message(tr('看板已刷新', 'Dashboard refreshed'));
  } catch {
    isOffline = true;
  } finally {
    loading = false;
    $('refresh').classList.remove('spin');
  }
  draw();
}
function navigate(key, id = '') {
  view = key;
  projectId = id;
  filter = '';
  query = '';
  $('search').value = '';
  pageSize = 48;
  $('sidebar').classList.remove('open');
  $('shield').hidden = true;
  window.scrollTo(0, 0);
  draw();
}
document.addEventListener('click', async (e) => {
  const btn = e.target.closest('[data-do]');
  if (!btn) return;
  const { do: action, value, id, key } = btn.dataset;
  const t = byId(id);
  switch (action) {
    case 'open-nav':
      $('sidebar').classList.add('open');
      $('shield').hidden = false;
      return;
    case 'close-nav':
      $('sidebar').classList.remove('open');
      $('shield').hidden = true;
      return;
    case 'nav':
      navigate(value);
      return;
    case 'project':
      navigate('project', id);
      return;
    case 'reset':
      source = '';
      navigate('all');
      return;
    case 'help':
      help();
      return;
    case 'lang':
      lang = lang === 'zh' ? 'en' : 'zh';
      storage.set('lang', lang);
      break;
    case 'privacy':
      hidden = !hidden;
      storage.set('hide', hidden ? '1' : '0');
      query = '';
      $('search').value = '';
      if (opened) updatePanel(true);
      break;
    case 'filter':
      filter = filter === value ? '' : value;
      pageSize = 48;
      break;
    case 'mode':
      mode = value;
      storage.set('mode', mode);
      break;
    case 'range':
      range = value;
      pageSize = 48;
      break;
    case 'refresh':
      await sync(true);
      return;
    case 'more':
      pageSize += 48;
      break;
    case 'detail':
      if (!t) return;
      opened = id;
      updatePanel(true);
      $('drawer').showModal();
      if (t.pref.seen !== t.revision) await change(t, 'seen');
      return;
    case 'star':
      if (t) await change(t, 'star', !starred(t));
      return;
    case 'rename':
      $('rename-form').hidden = !$('rename-form').hidden;
      $('alias').focus();
      return;
    case 'close':
      await closePanel();
      return;
    case 'collect':
      await saveNote();
      if (!draftId && t && (await change(t, 'collect', !saved(t)))) await closePanel();
      return;
    case 'handled': {
      const q = t?.pending.find((q) => q.key === key);
      if (q) await change(t, 'handled', { key, on: !handled(t, q) });
      return;
    }
    case 'copy':
      if (!hidden && t?.nativeId) {
        try {
          await navigator.clipboard.writeText(t.nativeId);
          message(tr('已复制会话 ID', 'Session ID copied'));
        } catch {
          message(tr('无法写入剪贴板', 'Clipboard unavailable'));
        }
      }
      return;
    case 'reveal':
      try {
        await request('reveal', { key });
      } catch {
        message(tr('无法定位文件', 'File unavailable'));
      }
      return;
    case 'markAll':
      try {
        await request('action', {
          action: 'markAll',
          items: db.tasks.map((t) => [t.id, t.revision]),
          at: db.at,
        });
        await sync();
        message(tr('已记录回顾时间', 'Review point saved'));
      } catch {
        message(tr('未能保存，请重试', 'Could not save. Try again.'));
      }
      return;
  }
  draw();
});
document.addEventListener('change', (e) => {
  if (e.target.id === 'source') {
    source = e.target.value;
    navigate(view === 'project' ? 'home' : view);
  }
  if (e.target.id === 'sort') {
    sort = e.target.value;
    storage.set('sort', sort);
    draw();
  }
});
$('search').addEventListener('input', (e) => {
  query = e.target.value.trim().toLowerCase();
  filter = '';
  pageSize = 48;
  draw();
});
$('drawer').addEventListener('cancel', (e) => {
  e.preventDefault();
  closePanel();
});
$('drawer').addEventListener('click', (e) => {
  if (e.target === $('drawer')) closePanel();
});
document.addEventListener('keydown', (e) => {
  if ($('drawer').open) return;
  if (e.key === 'Escape') {
    $('sidebar').classList.remove('open');
    $('shield').hidden = true;
    if (query) {
      query = '';
      $('search').value = '';
      draw();
    } else if (filter) {
      filter = '';
      draw();
    }
  }
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k' && !hidden) {
    e.preventDefault();
    $('search').focus();
    $('search').select();
  }
});
window.addEventListener('beforeunload', (e) => {
  if (draftId) {
    e.preventDefault();
    e.returnValue = '';
  }
});
document.addEventListener('visibilitychange', () => {
  if (!document.hidden) sync();
});
localize();
sync();
setInterval(() => {
  if (!document.hidden) sync();
}, 10000);
