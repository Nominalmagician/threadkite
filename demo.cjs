'use strict';
const { Session, MINUTE } = require('./model.cjs');

// All names, messages and projects in this module are fictional. The demo does
// not import any reader, create a data directory or accept file references.
const rows = [
  [
    'codex',
    'Lumen UI',
    'Polish the command palette',
    'running',
    1,
    'Make the palette usable with a keyboard and a screen reader.',
    'Keyboard navigation works. Checking focus order and contrast in dark mode.',
  ],
  [
    'claude',
    'Birch API',
    'Set a request limit for guests',
    'waiting',
    3,
    'Add a rate limit for signed-out visitors.',
    'The limiter is ready. One product decision is still open.',
    'Should guest requests be limited to 30 or 60 per minute?',
  ],
  [
    'gemini',
    'Atlas Docs',
    'Rewrite the quickstart',
    'reply',
    5,
    'Get a new developer from clone to first query in five minutes.',
    'The guide now has three steps and a copyable example for each platform.',
  ],
  [
    'feed',
    'Pico SDK',
    'Run the compatibility suite',
    'running',
    7,
    'Check the SDK against the supported runtimes.',
    '18 of 24 checks passed. The remaining six are running on Linux.',
  ],
  [
    'copilot',
    'Copper CLI',
    'Make interrupted uploads resumable',
    'interrupted',
    9,
    'Persist the upload cursor between retries.',
    'Stopped during the retry test. The last successful checkpoint was chunk 12.',
  ],
  [
    'opencode',
    'Lumen UI',
    'Group alerts by day',
    'done',
    12,
    'Group notifications by local calendar date.',
    'Added Today and Yesterday sections. All 14 timezone tests passed.',
  ],
  [
    'claude',
    'Atlas Docs',
    'Check internal links',
    'running',
    13,
    'Audit the handbook before publication.',
    'Checked 42 pages and fixed three outdated anchors. Scanning the API reference.',
  ],
  [
    'codex',
    'Birch API',
    'Add a cache to the search endpoint',
    'running',
    32,
    'Keep the response time under 200 ms.',
    'The baseline is recorded. Waiting for a second benchmark sample.',
  ],
  [
    'copilot',
    'Pico SDK',
    'Test offline startup',
    'done',
    48,
    'Show cached items when a device is offline.',
    'The offline fixture now opens in 140 ms. All regression tests passed.',
  ],
  [
    'codex',
    'Copper CLI',
    'Explain missing flags',
    'done',
    87,
    'Give useful examples when a required flag is missing.',
    'Included usage hints and examples for the four most common errors.',
  ],
];
function demo(at) {
  return rows.map(([source, project, title, status, minutes, goal, update, question], i) => {
    const time = at - minutes * MINUTE;
    const s = new Session(source, 'sample-' + i, {
      title,
      project,
      projectKey: 'sample/' + project,
      label: source === 'feed' ? 'BuildKit' : '',
    });
    s.start('first', time - 24 * MINUTE, goal);
    if (i === 0) {
      s.say('The palette now supports arrow keys and Escape.', time - 16 * MINUTE);
      s.say('Added visible focus rings to the search results.', time - 8 * MINUTE);
      s.children.push({
        name: 'Accessibility review',
        status: 'running',
        time,
        text: 'Checking high contrast mode.',
      });
    }
    s.say(update, time, status === 'done' ? 'result' : 'update');
    if (question) s.ask('choice', time, [question]);
    if (['done', 'interrupted'].includes(status)) s.end(status, time);
    else s.tick(time, status);
    return s;
  });
}
module.exports = { demo };
