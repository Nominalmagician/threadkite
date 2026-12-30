#!/usr/bin/env node
'use strict';
const { parseArgs } = require('node:util');

const help = `ThreadKite • local dashboard for coding agents

  node threadkite.cjs                    Open the local dashboard
  node threadkite.cjs --demo             Use isolated sample data
  node threadkite.cjs --check            Print counts and formats only
  node threadkite.cjs emit               Append one JSON event from stdin

  --sources codex,claude,gemini,copilot,opencode,feed
  --limit 120       Recent files or sessions per source (1–500)
  --port 42317      Loopback port (demo uses 42318)
  --no-open         Do not open a browser
  -h, --help        Show help

Requires Node.js 24+. See README.md and ADAPTERS.md.`;

async function main() {
  let options, positionals;
  try {
    const result = parseArgs({
      allowPositionals: true,
      options: {
        help: { type: 'boolean', short: 'h' },
        demo: { type: 'boolean' },
        check: { type: 'boolean' },
        'no-open': { type: 'boolean' },
        sources: { type: 'string' },
        limit: { type: 'string' },
        port: { type: 'string' },
      },
    });
    options = result.values;
    positionals = result.positionals;
  } catch {
    console.error('Invalid option. Run node threadkite.cjs --help.');
    process.exitCode = 1;
    return;
  }
  if (options.help) {
    console.log(help);
    return;
  }
  if (Number(process.versions.node.split('.')[0]) < 24) {
    console.error('ThreadKite requires Node.js 24 or newer.');
    process.exitCode = 1;
    return;
  }
  if (
    positionals.length &&
    (positionals.length !== 1 || positionals[0] !== 'emit' || Object.keys(options).length)
  ) {
    console.error('Expected emit without options. See --help.');
    process.exitCode = 1;
    return;
  }
  const { settings, snapshot } = require('./sources.cjs');
  let cfg;
  try {
    cfg = settings(options);
  } catch (e) {
    console.error(e.message);
    process.exitCode = 1;
    return;
  }
  if (positionals[0] === 'emit') {
    const { appendEvent } = require('./feed.cjs');
    process.stdin.setEncoding('utf8');
    let input = '';
    for await (const part of process.stdin) {
      input += part;
      if (input.length > 20000) {
        console.error('Input too long.');
        process.exitCode = 1;
        return;
      }
    }
    try {
      appendEvent(cfg.locations.feed, JSON.parse(input.replace(/^\uFEFF/, '')));
    } catch {
      console.error('Could not append event. Check the JSON format and feed location in ADAPTERS.md.');
      process.exitCode = 1;
      return;
    }
    console.log('Event saved locally.');
    return;
  }
  if (options.check) {
    const { payload } = snapshot(cfg);
    for (const r of payload.reports)
      console.log(
        [
          r.name,
          r.available ? r.count + ' sessions' : 'not found',
          r.format,
          r.errors ? r.errors + ' read errors' : '',
          r.limited ? 'limited' : '',
        ]
          .filter(Boolean)
          .join('  ')
      );
    if (payload.reports.some((r) => r.errors)) process.exitCode = 1;
    return;
  }
  const { createServer, openBrowser } = require('./server.cjs');
  let server;
  try {
    server = createServer(cfg);
  } catch {
    console.error(
      'Cannot open preferences. Set THREADKITE_HOME to a writable folder outside this checkout.'
    );
    process.exitCode = 1;
    return;
  }
  server.once('error', (err) => {
    console.error(
      err.code === 'EADDRINUSE'
        ? 'Port already in use. Choose another with --port.'
        : 'Could not open the local server.'
    );
    process.exitCode = 1;
  });
  server.listen(cfg.port, cfg.host, async () => {
    console.log(
      'ThreadKite' + (cfg.demo ? ' • demo' : '') + '  http://127.0.0.1:' + cfg.port + '/  (Ctrl+C to stop)'
    );
    if (!options['no-open']) await openBrowser(cfg.port);
  });
  const stop = () => {
    server.close();
    server.closeAllConnections();
  };
  process.once('SIGINT', stop);
  process.once('SIGTERM', stop);
}
main().catch(() => {
  console.error('Unable to start. See README.md for troubleshooting.');
  process.exitCode = 1;
});
