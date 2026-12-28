import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  CHECKS,
  formatTable,
  installReason,
  judge,
  listChangedFiles,
  parseOptions,
  planSteps,
  summarize,
} from '../local-ci.mjs';

// merge-round takes the first line that ends like the summary line, so no test name here may spell it out.

const STALE = 'node_modules が無い';
const ran = (steps) => steps.filter((s) => !s.skip).map((s) => s.name);
const plan = (changedFiles, rest = {}) => ran(planSteps({ changedFiles, install: null, ...rest }));

const WITHOUT_UNITY = ['build', 'lint', 'test:run', 'dotnet test', 'sources', 'md:tables', 'issues:test'];
const EVERYTHING = [...WITHOUT_UNITY, 'unity:check'];
const RECORDS_ONLY = ['sources', 'md:tables', 'issues:test'];

test('the eight checks keep the order of the full check and their fixed flags', () => {
  assert.deepEqual(CHECKS.map((c) => c.command), [
    'npm run build',
    'npm run lint',
    'npm run test:run -- --maxWorkers=4',
    'dotnet test unity-port/UnityCorePort.slnx -p:UseSharedCompilation=false --disable-build-servers',
    'npm run sources -- --check',
    'npm run md:tables -- --check',
    'npm run issues:test',
    'npm run unity:check -- --allow-leftovers --allow-unbuilt',
  ]);
});

test('no check name holds a comma, which would split it in two for merge-round', () => {
  for (const { name } of CHECKS) assert.ok(!name.includes(','), name);
});

test('a source change runs everything but unity:check', () => {
  assert.deepEqual(plan(['src/App.tsx']), WITHOUT_UNITY);
});

test('unity:check runs only for .cs and .asmdef files under unity-port/ and for its own code', () => {
  assert.deepEqual(plan(['unity-port/BattleCore/Mastery.cs']), EVERYTHING);
  assert.deepEqual(plan(['unity-port/unity-project-kit/Assets/Core/BattleCore.asmdef']), EVERYTHING);
  assert.deepEqual(plan(['unity-port/tools/check-unity-compile.mjs']), EVERYTHING);
  assert.deepEqual(plan(['unity-port/README.md', 'unity-port/tools/parity-check.mjs']), WITHOUT_UNITY);
  assert.deepEqual(plan(['docs/briefs/Sample.cs']), WITHOUT_UNITY);
});

test('a change that only touches records skips the build, the lint and the tests', () => {
  const records = [
    '.claude/history/chat-main.md',
    '.claude/memory/chat-main.md',
    '.claude/decisions/2026-12-28-x.md',
    'docs/reports/a.html',
  ];
  assert.deepEqual(plan(records), RECORDS_ONLY);
  for (const file of records) assert.deepEqual(plan([file]), RECORDS_ONLY, file);
});

test('a change that only touches records skips npm ci even when node_modules is missing', () => {
  assert.deepEqual(plan(['docs/reports/a.html'], { install: STALE }), RECORDS_ONLY);
});

test('one file outside the record folders brings every check back', () => {
  assert.deepEqual(plan(['docs/reports/a.html', 'src/App.tsx']), WITHOUT_UNITY);
  assert.deepEqual(plan(['.claude/docs/enemy_document/enemy_roster_v4.md']), WITHOUT_UNITY);
  assert.deepEqual(plan(['docs/reports-old/a.html']), WITHOUT_UNITY);
  assert.deepEqual(plan(['src/docs/reports/a.ts']), WITHOUT_UNITY);
});

test('an empty diff and an unreadable diff run everything', () => {
  assert.deepEqual(plan([]), EVERYTHING);
  assert.deepEqual(plan(null), EVERYTHING);
});

test('--all ignores the diff but does not reinstall a current node_modules', () => {
  assert.deepEqual(plan(['docs/reports/a.html'], { all: true }), EVERYTHING);
  assert.deepEqual(plan(['docs/reports/a.html'], { all: true, install: STALE }), ['npm ci', ...EVERYTHING]);
});

test('npm ci comes first when it is needed', () => {
  assert.deepEqual(plan(['src/App.tsx'], { install: STALE }), ['npm ci', ...WITHOUT_UNITY]);
});

test('installReason asks for npm ci unless the hashes are both known and equal', () => {
  assert.equal(installReason({ hasModules: true, lockHash: 'a', stampedHash: 'a' }), null);
  assert.ok(installReason({ hasModules: false, lockHash: 'a', stampedHash: null }));
  assert.ok(installReason({ hasModules: true, lockHash: 'b', stampedHash: 'a' }));
  assert.ok(installReason({ hasModules: true, lockHash: 'a', stampedHash: null }));
  assert.ok(installReason({ hasModules: true, lockHash: null, stampedHash: null }));
});

test('judge passes 0 only, except for unity:check without a Unity build', () => {
  assert.equal(judge('build', 0).ok, true);
  assert.equal(judge('unity:check', 2).ok, true);
  assert.match(judge('unity:check', 2).note, /確かめられない/);
  for (const code of [1, 3, 4, null]) assert.equal(judge('unity:check', code).ok, false, String(code));
  for (const code of [1, 2, 9009, null]) assert.equal(judge('build', code).ok, false, String(code));
});

test('summarize names every failed check on a line merge-round can split', () => {
  const results = [
    { name: 'npm ci', skip: 'x' },
    { name: 'build', code: 0, seconds: 1 },
    { name: 'lint', code: 1, seconds: 1 },
    { name: 'dotnet test', code: null, seconds: 1 },
    { name: 'unity:check', code: 2, seconds: 1 },
  ];
  const { exitCode, lastLine } = summarize(results);
  assert.equal(exitCode, 1);
  // The same pattern and split as runLocalCi in merge-round.mjs.
  const names = `${formatTable(results)}\n\n${lastLine}\n`.match(/FAILED: (.+)$/m)[1].split(', ');
  assert.deepEqual(names, ['lint', 'dotnet test']);
});

test('summarize exits 0 when nothing failed', () => {
  const { exitCode, lastLine } = summarize([
    { name: 'build', skip: 'x' },
    { name: 'sources', code: 0, seconds: 1 },
    { name: 'unity:check', code: 2, seconds: 1 },
  ]);
  assert.equal(exitCode, 0);
  assert.doesNotMatch(lastLine, /FAILED/);
});

test('formatTable shows the exit code and seconds of what ran and the reason of what did not', () => {
  const lines = formatTable([
    { name: 'build', skip: '理由' },
    { name: 'lint', code: 1, seconds: 12.34 },
  ]).split('\n');
  assert.equal(lines.length, 3);
  assert.match(lines[1], /^build +- +- +省いた（理由）$/);
  assert.match(lines[2], /^lint +1 +12\.3 +失敗$/);
});

test('listChangedFiles joins committed, uncommitted and untracked paths without duplicates', () => {
  const calls = [];
  const git = (args) => {
    calls.push(args.join(' '));
    if (args.includes('origin/main...HEAD')) return 'src/old.ts\0docs/reports/new.ts\0';
    if (args[0] === 'diff') return 'src/old.ts\0docs/reports/報告.html\0';
    return 'scripts/new.mjs\0';
  };
  assert.deepEqual(listChangedFiles(git), [
    'src/old.ts',
    'docs/reports/new.ts',
    'docs/reports/報告.html',
    'scripts/new.mjs',
  ]);
  for (const call of calls.filter((c) => c.startsWith('diff'))) assert.match(call, /--no-renames/);
});

test('listChangedFiles returns nothing for a clean main and lets a git failure through', () => {
  assert.deepEqual(listChangedFiles(() => ''), []);
  assert.throws(() =>
    listChangedFiles(() => {
      throw new Error('no origin/main');
    }),
  );
});

test('parseOptions reports what it does not know', () => {
  assert.deepEqual(parseOptions(['--list', '--all']), { list: true, all: true, unknown: [] });
  assert.deepEqual(parseOptions(['--lst', 'build']).unknown, ['--lst', 'build']);
});
