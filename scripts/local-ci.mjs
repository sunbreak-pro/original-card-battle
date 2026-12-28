// The whole pre-merge check as one command. This repo has no CI on its PRs, so merge-round runs this
// through `ciCommand` and trusts the exit code.
//
//   node scripts/local-ci.mjs          run what the diff against origin/main needs
//   node scripts/local-ci.mjs --list   print what would run and what would be skipped, run nothing
//   node scripts/local-ci.mjs --all    never skip a check because of the diff
//
// Exit code: 0 every check passed, 1 at least one failed, 2 unknown option.
// On 1 the last line is `FAILED: <name>, <name>`: merge-round reads the names from it, splitting on ", ".
import { execFileSync, spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const ROOT = dirname(dirname(fileURLToPath(import.meta.url)));
const NODE_MODULES = join(ROOT, 'node_modules');
// Inside node_modules on purpose: merge-round keeps that folder while it swaps the tree under it, and
// deleting the folder has to forget the hash with it.
const LOCK_STAMP = join(NODE_MODULES, '.local-ci-lock-hash');

// No build, lint or test reads these. .claude/docs/ is absent because EnemyPagesTests and the canon
// tests parse the design documents there.
const RECORD_FOLDERS = ['.claude/history/', '.claude/memory/', '.claude/decisions/', 'docs/reports/'];

const INSTALL = { name: 'npm ci', command: 'npm ci' };

export const CHECKS = [
  { name: 'build', command: 'npm run build', skipForRecords: true },
  { name: 'lint', command: 'npm run lint', skipForRecords: true },
  // Capped because the default of one worker per core exhausts the memory of this PC.
  { name: 'test:run', command: 'npm run test:run -- --maxWorkers=4', skipForRecords: true },
  {
    name: 'dotnet test',
    // Compiler servers outlive the run and are shared between worktrees; shutting them down afterwards
    // instead would kill the build of another session.
    command: 'dotnet test unity-port/UnityCorePort.slnx -p:UseSharedCompilation=false --disable-build-servers',
    skipForRecords: true,
  },
  { name: 'sources', command: 'npm run sources -- --check' },
  { name: 'md:tables', command: 'npm run md:tables -- --check' },
  { name: 'issues:test', command: 'npm run issues:test' },
  { name: 'unity:check', command: 'npm run unity:check -- --allow-leftovers --allow-unbuilt', unityOnly: true },
];

const isRecord = (file) => RECORD_FOLDERS.some((folder) => file.startsWith(folder));
// What unity:check itself is made of: a change there is only proven by running it.
const UNITY_CHECK_FILES = ['unity-port/tools/check-unity-compile.mjs', 'unity-port/tools/unity-sync-plan.mjs'];
const isUnityCode = (file) =>
  UNITY_CHECK_FILES.includes(file) || (file.startsWith('unity-port/') && /\.(cs|asmdef)$/.test(file));

export function parseOptions(argv) {
  const known = ['--list', '--all'];
  return {
    list: argv.includes('--list'),
    all: argv.includes('--all'),
    unknown: argv.filter((a) => !known.includes(a)),
  };
}

/**
 * Why `npm ci` has to run, or null when node_modules matches the lock file. A hash that cannot be read
 * counts as changed.
 */
export function installReason({ hasModules, lockHash, stampedHash }) {
  if (!hasModules) return 'node_modules が無い';
  if (lockHash === null || stampedHash === null) return '前回の npm ci の記録が無い';
  return lockHash === stampedHash ? null : 'package-lock.json が前回の npm ci から変わった';
}

/**
 * Every step in order; `skip` holds the reason a step is left out, or null when it runs.
 *
 * `changedFiles` is null when git could not tell. That case and an empty list (main itself) run
 * everything: neither says that a check is safe to leave out.
 */
export function planSteps({ changedFiles, install, all = false }) {
  const canSkip = !all && changedFiles !== null && changedFiles.length > 0;
  const recordsOnly = canSkip && changedFiles.every(isRecord);
  const noUnityCode = canSkip && !changedFiles.some(isUnityCode);
  const recordsReason = '変更が履歴・進捗・決定の記録・報告書だけ';

  const skipFor = (check) => {
    if (check.skipForRecords && recordsOnly) return recordsReason;
    if (check.unityOnly && noUnityCode) return 'Unity の .cs・.asmdef と、確認の道具に変更が無い';
    return null;
  };
  const installSkip = recordsOnly ? recordsReason : install === null ? 'node_modules が package-lock.json と合っている' : null;
  return [
    { ...INSTALL, skip: installSkip },
    ...CHECKS.map((check) => ({ name: check.name, command: check.command, skip: skipFor(check) })),
  ];
}

/** `code` is null when the process never started or was killed by a signal. */
export function judge(name, code) {
  if (code === 0) return { ok: true, note: '合格' };
  if (name === 'unity:check' && code === 2) {
    return { ok: true, note: '合格に数える（Unity のビルドの記録が無く確かめられない）' };
  }
  return { ok: false, note: code === null ? '失敗（起動できないか、途中で止められた）' : '失敗' };
}

/** `results` holds one entry per step: `{ name, skip }` when left out, `{ name, code, seconds }` when run. */
export function formatTable(results) {
  const row = (name, code, seconds, note) => `${name.padEnd(12)} ${code.padStart(5)} ${seconds.padStart(8)}  ${note}`;
  return [
    row('name', 'exit', 'seconds', 'result'),
    ...results.map((r) =>
      r.skip
        ? row(r.name, '-', '-', `省いた（${r.skip}）`)
        : row(r.name, String(r.code ?? '-'), r.seconds.toFixed(1), judge(r.name, r.code).note),
    ),
  ].join('\n');
}

export function summarize(results) {
  const failed = results.filter((r) => !r.skip && !judge(r.name, r.code).ok).map((r) => r.name);
  return failed.length
    ? { exitCode: 1, lastLine: `FAILED: ${failed.join(', ')}` }
    : { exitCode: 0, lastLine: '打った確認はすべて合格' };
}

/**
 * Committed, uncommitted and untracked paths that differ from origin/main. `git` takes the arguments and
 * returns stdout, and throws when git fails.
 */
export function listChangedFiles(git) {
  // --no-renames reports a move as both paths, so moving a source file into docs/reports/ still counts as
  // a source change. -z keeps Japanese file names from coming back quoted and escaped.
  const diff = ['diff', '--name-only', '--no-renames', '-z'];
  const outputs = [
    git([...diff, 'origin/main...HEAD']),
    git([...diff, 'HEAD']),
    git(['ls-files', '--others', '--exclude-standard', '-z']),
  ];
  return [...new Set(outputs.flatMap((out) => out.split('\0')).filter(Boolean))];
}

const runGit = (args) =>
  execFileSync('git', args, { cwd: ROOT, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'pipe'] });

function readChangedFiles() {
  try {
    return { files: listChangedFiles(runGit), error: null };
  } catch (error) {
    return { files: null, error: error.message };
  }
}

function lockHash() {
  try {
    return createHash('sha256').update(readFileSync(join(ROOT, 'package-lock.json'))).digest('hex');
  } catch {
    return null;
  }
}

function stampedHash() {
  try {
    return readFileSync(LOCK_STAMP, 'utf8').trim();
  } catch {
    return null;
  }
}

// Waits for the write: stdout is a pipe under merge-round, and a buffered line would land after the output
// of the child that starts next.
const say = (text) => new Promise((resolve) => process.stdout.write(`${text}\n`, resolve));

function runStep(step) {
  const started = Date.now();
  return new Promise((resolve) => {
    const done = (code) => resolve({ name: step.name, code, seconds: (Date.now() - started) / 1000 });
    // npm is npm.cmd on Windows, which only starts through a shell.
    const child = spawn(step.command, { cwd: ROOT, shell: true, stdio: ['ignore', 'inherit', 'inherit'] });
    child.on('error', () => done(null));
    child.on('close', done);
  });
}

async function runInstall(step) {
  // Dropped first so that an install that dies halfway is not taken for a finished one next time.
  rmSync(LOCK_STAMP, { force: true });
  const hash = lockHash();
  const result = await runStep(step);
  if (result.code === 0 && hash !== null) writeFileSync(LOCK_STAMP, `${hash}\n`);
  return result;
}

async function main(argv) {
  const options = parseOptions(argv);
  if (options.unknown.length) {
    console.error(`知らないオプション: ${options.unknown.join(' ')}（使えるのは --list と --all）`);
    process.exitCode = 2;
    return;
  }

  const { files, error } = readChangedFiles();
  const install = installReason({ hasModules: existsSync(NODE_MODULES), lockHash: lockHash(), stampedHash: stampedHash() });
  const steps = planSteps({ changedFiles: files, install, all: options.all });
  await say(files === null ? `origin/main との差分が取れないので、全部打つ: ${error}` : `origin/main との差分: ${files.length} 件`);

  if (options.list) {
    for (const step of steps) {
      const why = step.name === INSTALL.name && install ? `（${install}）` : '';
      await say(step.skip ? `省く  ${step.name}（${step.skip}）` : `打つ  ${step.name}: ${step.command}${why}`);
    }
    return;
  }

  const results = [];
  for (const step of steps) {
    if (step.skip) {
      results.push(step);
      continue;
    }
    await say(`\n=== ${step.name}: ${step.command}`);
    results.push(await (step.name === INSTALL.name ? runInstall(step) : runStep(step)));
  }

  const { exitCode, lastLine } = summarize(results);
  await say(`\n${formatTable(results)}\n\n${lastLine}`);
  process.exitCode = exitCode;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await main(process.argv.slice(2));
