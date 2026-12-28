// Drives the local ComfyUI and keeps every picture next to the workflow and seed that made it.
//
//   npm run comfy -- status
//   npm run comfy -- start
//   npm run comfy -- stop                               refuses a ComfyUI that this session did not start
//   npm run comfy -- stop --force                       stops it anyway (never during someone's run)
//   npm run comfy -- run enemy-zimage --seeds 1-8       a name in prompts/comfyui/, or a path to a .json
//   npm run comfy -- run restyle-zimage --seeds 1-3,9 --image a.png --denoise 0.6
//   npm run comfy -- run restyle-zimage --seeds 1 --use-input --queue
//   npm run comfy -- sheet <run folder>                 rebuild the contact sheet
//
// COMFY_WORKSPACE, COMFY_OUTPUT_DIR and COMFY_RUNS_DIR move the folders. Nothing moves the address or the
// notes about who is using it: several sessions share this one ComfyUI, and a session that kept its notes
// elsewhere would be invisible to the stop of all the others.
// Exit codes: 0 done, 1 refused or failed, 2 wrong usage.
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import {
  appendFileSync,
  closeSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  openSync,
  readdirSync,
  readFileSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { homedir, tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { parseArgs, stripVTControlCharacters } from 'node:util';

const PORT = 8188;
const BASE_URL = `http://127.0.0.1:${PORT}`;
const SCRIPTS_DIR = path.dirname(fileURLToPath(import.meta.url));
const WORKFLOW_DIR = path.join(SCRIPTS_DIR, '../.claude/docs/art_document/prompts/comfyui');
// A mistyped range would hold the shared ComfyUI for hours, or fill the memory before anything is sent.
const MAX_PICTURES = 100;
// comfy starts itself again through cmd.exe, which reads these as its own syntax.
const CMD_SYNTAX = /[&|<>^%"]/;
const SEED_FIELDS = ['seed', 'noise_seed'];
const PNG_SIGNATURE = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
const PROBE_TIMEOUT_MS = 10_000;
const REQUEST_TIMEOUT_MS = 30_000;
const START_LIMIT_MS = 180_000;
const COMFY_LIMIT_MS = 60_000;

const USAGE = `使い方:
  npm run comfy -- status
  npm run comfy -- start
  npm run comfy -- stop [--force]
  npm run comfy -- run <ワークフロー> --seeds 1-8 [--image <png> | --use-input] [--denoise <0〜1>] [--queue]
  npm run comfy -- sheet <結果のフォルダ>`;

/** An expected stop whose message is the whole report; anything else is a bug and keeps its stack. */
export class ComfyError extends Error {
  constructor(message, exitCode = 1) {
    super(message);
    this.exitCode = exitCode;
  }
}

class WaitLimitError extends ComfyError {}

const usageError = (message) => new ComfyError(message, 2);

// ---- workflow edits ----

export function parseSeeds(text) {
  const seeds = new Set();
  for (const part of text.split(',')) {
    const match = /^([1-9]\d*)(?:-([1-9]\d*))?$/.exec(part);
    const first = Number(match?.[1]);
    const last = Number(match?.[2] ?? match?.[1]);
    // Past the safe range a seed is silently rounded, and the record would name a seed that was never used.
    if (!match || last < first || !Number.isSafeInteger(last)) {
      throw usageError(`種の書き方が違います: ${text}（例: 3、1,4,7、1-8、1-3,9）`);
    }
    for (let seed = first; seed <= last; seed += 1) {
      seeds.add(seed);
      if (seeds.size > MAX_PICTURES) throw usageError(`種は合わせて ${MAX_PICTURES} 枚までです: ${text}`);
    }
  }
  return [...seeds];
}

export function parseDenoise(text) {
  const value = Number(text);
  if (text.trim() === '' || !(value >= 0 && value <= 1)) {
    throw usageError(`--denoise は 0 から 1 までの数で書いてください: ${text}`);
  }
  return value;
}

const nodesOf = (workflow, classType) => Object.values(workflow).filter((node) => node.class_type === classType);

export function withSeed(workflow, seed) {
  const copy = structuredClone(workflow);
  const places = Object.values(copy).flatMap(({ inputs }) =>
    SEED_FIELDS.filter((field) => field in inputs).map((field) => ({ inputs, field })),
  );
  if (places.length !== 1) {
    throw new ComfyError(`種の欄が ${places.length} か所あります。ちょうど 1 か所のワークフローだけを使えます。`);
  }
  places[0].inputs[places[0].field] = seed;
  return copy;
}

export function withDenoise(workflow, denoise) {
  const copy = structuredClone(workflow);
  const samplers = nodesOf(copy, 'KSampler');
  if (samplers.length !== 1) {
    throw new ComfyError(`--denoise は KSampler が 1 つのワークフローで使えます（いまは ${samplers.length} つ）。`);
  }
  samplers[0].inputs.denoise = denoise;
  return copy;
}

export function withImage(workflow, imageName) {
  const copy = structuredClone(workflow);
  const loaders = nodesOf(copy, 'LoadImage');
  if (loaders.length !== 1) {
    throw new ComfyError(`--image は LoadImage が 1 つのワークフローで使えます（いまは ${loaders.length} つ）。`);
  }
  loaders[0].inputs.image = imageName;
  return copy;
}

function isApiWorkflow(value) {
  if (value === null || typeof value !== 'object' || Array.isArray(value)) return false;
  const nodes = Object.values(value);
  return nodes.length > 0 && nodes.every((n) => typeof n?.class_type === 'string' && n.inputs instanceof Object);
}

function workflowNames(dir) {
  return readdirSync(dir)
    .filter((f) => f.endsWith('.api.json'))
    .map((f) => f.slice(0, -'.api.json'.length));
}

export function loadWorkflow(arg, workflowDir) {
  const file = arg.endsWith('.json') ? path.resolve(arg) : path.join(workflowDir, `${arg}.api.json`);
  if (!existsSync(file)) {
    throw usageError(`ワークフローがありません: ${file}\n使える名前: ${workflowNames(workflowDir).join('、')}`);
  }
  let workflow;
  try {
    workflow = JSON.parse(readFileSync(file, 'utf8'));
  } catch (error) {
    throw usageError(`ワークフローを JSON として読めません: ${file}（${error.message}）`);
  }
  if (!isApiWorkflow(workflow)) {
    throw usageError(`API 形式のワークフローではありません: ${file}\nComfyUI の API 形式の書き出しで作り直してください。`);
  }
  return { name: path.basename(file).replace(/(\.api)?\.json$/, ''), workflow };
}

function readPng(file) {
  if (!existsSync(file)) throw usageError(`絵がありません: ${file}`);
  const bytes = readFileSync(file);
  if (!bytes.subarray(0, PNG_SIGNATURE.length).equals(PNG_SIGNATURE)) throw usageError(`PNG ではありません: ${file}`);
  return bytes;
}

// ---- ComfyUI over HTTP ----

async function request(deps, route, init = {}, timeoutMs = REQUEST_TIMEOUT_MS) {
  let response;
  let body;
  try {
    response = await fetch(deps.baseUrl + route, { ...init, signal: AbortSignal.timeout(timeoutMs) });
    body = Buffer.from(await response.arrayBuffer());
  } catch (cause) {
    const error = new ComfyError(`ComfyUI に接続できませんでした（${cause.cause?.code ?? cause.message}）。`);
    error.refused = cause.cause?.code === 'ECONNREFUSED';
    error.unanswered = true;
    throw error;
  }
  if (!response.ok) throw new ComfyError(describeHttpError(route, response.status, body.toString('utf8')));
  return body;
}

async function requestJson(deps, route, init, timeoutMs) {
  const text = (await request(deps, route, init, timeoutMs)).toString('utf8');
  try {
    return JSON.parse(text);
  } catch {
    throw new ComfyError(`ComfyUI の返事を JSON として読めません（${route}）。`);
  }
}

function describeNodeErrors(nodeErrors) {
  return Object.entries(nodeErrors ?? {}).flatMap(([id, node]) =>
    (node.errors ?? []).map((e) => `${node.class_type ?? ''}（${id}）: ${[e.message, e.details].filter(Boolean).join(' ')}`),
  );
}

function describeHttpError(route, status, text) {
  let body;
  try {
    body = JSON.parse(text);
  } catch {
    body = null;
  }
  const reasons = [body?.error?.message, ...describeNodeErrors(body?.node_errors)].filter(Boolean);
  return `ComfyUI が断りました（${route.split('?')[0]}、${status}）: ${reasons.join(' / ') || text.slice(0, 300)}`;
}

/** "silent" is a held port without a usable answer. Calling it "down" would let start launch a second ComfyUI. */
async function probe(deps) {
  try {
    const stats = await requestJson(deps, '/system_stats', {}, PROBE_TIMEOUT_MS);
    return stats?.system ? { state: 'up', stats } : { state: 'silent' };
  } catch (error) {
    if (!(error instanceof ComfyError)) throw error;
    return { state: error.refused ? 'down' : 'silent' };
  }
}

async function readQueue(deps) {
  const queue = await requestJson(deps, '/queue');
  // An unreadable queue must not pass for an empty one: stop and run both rest on this number.
  if (!Array.isArray(queue?.queue_running) || !Array.isArray(queue?.queue_pending)) {
    throw new ComfyError('ComfyUI の待ち行列を読めませんでした。');
  }
  return { running: queue.queue_running, pending: queue.queue_pending };
}

const describeQueue = ({ running, pending }) => `実行中 ${running.length} 件、待ち ${pending.length} 件`;

async function uploadImage(deps, bytes) {
  // A name taken from the content never collides with reference.png or with another session's picture.
  const name = `ocb-${createHash('sha256').update(bytes).digest('hex').slice(0, 12)}.png`;
  const form = new FormData();
  form.append('image', new Blob([bytes], { type: 'image/png' }), name);
  const saved = await requestJson(deps, '/upload/image', { method: 'POST', body: form });
  if (typeof saved?.name !== 'string') throw new ComfyError('絵を送りましたが、保存された名前が返りませんでした。');
  return saved.name;
}

async function submit(deps, workflow) {
  const reply = await requestJson(deps, '/prompt', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ prompt: workflow }),
  });
  if (typeof reply?.prompt_id !== 'string') throw new ComfyError('生成を頼みましたが、受付の番号が返りませんでした。');
  // ComfyUI accepts a workflow when only some of its outputs are valid, and silently skips the others.
  return { promptId: reply.prompt_id, skipped: describeNodeErrors(reply.node_errors) };
}

/**
 * Waits for one picture. Time spent in the queue behind someone else's work does not count towards
 * the limit; without that, --queue would give up on pictures that are still going to be made.
 */
async function waitForHistory(deps, promptId, { countQueueTime }) {
  let counting = countQueueTime;
  let since = Date.now();
  for (;;) {
    try {
      const history = await requestJson(deps, `/history/${promptId}`);
      if (history?.[promptId]) return history[promptId];
      if (!counting) {
        if ((await readQueue(deps)).pending.some((item) => item[1] === promptId)) since = Date.now();
        else counting = true;
      }
    } catch (error) {
      // Loading a model can keep ComfyUI from answering for a while; only a closed port is final.
      if (!error.unanswered || error.refused) throw error;
    }
    if (Date.now() - since > deps.pictureLimitMs) {
      throw new WaitLimitError(
        `${deps.pictureLimitMs / 1000} 秒待っても終わりませんでした。生成は ComfyUI に残っていることがあります。`,
      );
    }
    await sleep(deps.pollMs);
  }
}

export function readHistory(entry) {
  const events = Object.fromEntries(entry.status?.messages ?? []);
  const images = Object.values(entry.outputs ?? {}).flatMap((output) => output.images ?? []);
  if (entry.status?.status_str !== 'success') {
    const failure = events.execution_error;
    const reason = failure ? `${failure.node_type}: ${failure.exception_message}`.trim() : null;
    const error = reason ?? (events.execution_interrupted ? '途中で止められました。' : '理由の分からない失敗です。');
    return { ok: false, seconds: null, error, images };
  }
  if (images.length === 0) return { ok: false, seconds: null, error: '絵が 1 枚も返りませんでした。', images };
  const elapsed = events.execution_success?.timestamp - events.execution_start?.timestamp;
  return { ok: true, seconds: Number.isFinite(elapsed) ? elapsed / 1000 : null, error: null, images };
}

/** The bare file name, so that no reply from the server can write outside the run folder. */
export function safeFileName(filename) {
  const base = path.win32.basename(String(filename));
  if (base === '' || base === '.' || base === '..' || base.includes(':')) {
    throw new ComfyError(`絵の名前を使えません: ${filename}`);
  }
  return base;
}

async function saveImage(deps, { filename, subfolder = '', type = 'output' }, dir) {
  const { name, ext } = path.parse(safeFileName(filename));
  const bytes = await request(deps, `/view?${new URLSearchParams({ filename, subfolder, type })}`);
  // Two save nodes can use the same name in different subfolders, which are flattened here.
  let target = name + ext;
  for (let n = 2; existsSync(path.join(dir, target)); n += 1) target = `${name}-${n}${ext}`;
  writeFileSync(path.join(dir, target), bytes);
  return target;
}

// ---- child processes ----

/**
 * Runs a program without a shell. Its output goes through a file, not a pipe: `comfy launch` leaves
 * ComfyUI behind, and a pipe that ComfyUI inherited would keep us waiting until ComfyUI ends.
 */
export async function runProcess(file, args, { timeoutMs = COMFY_LIMIT_MS } = {}) {
  const dir = mkdtempSync(path.join(tmpdir(), 'ocb-comfy-'));
  const files = ['stdout', 'stderr'].map((name) => path.join(dir, name));
  const handles = files.map((f) => openSync(f, 'w'));
  try {
    const failure = await new Promise((resolve) => {
      const child = spawn(file, args, {
        stdio: ['ignore', ...handles],
        // comfy prints characters that the Japanese console code page cannot encode, and dies on them.
        env: { ...process.env, PYTHONUTF8: '1' },
        // Gives the child a console of its own, so closing our terminal does not take ComfyUI with it.
        windowsHide: true,
      });
      const timer = setTimeout(() => {
        child.kill();
        resolve({ code: -1, reason: `${timeoutMs / 1000} 秒待っても終わりませんでした。` });
      }, timeoutMs);
      child.on('error', (error) => {
        clearTimeout(timer);
        resolve({ code: -1, reason: error.message });
      });
      child.on('exit', (code) => {
        clearTimeout(timer);
        resolve({ code: code ?? -1, reason: '' });
      });
    });
    const [stdout, stderr] = files.map((f) => readFileSync(f, 'utf8'));
    return { code: failure.code, stdout, stderr: [stderr, failure.reason].filter(Boolean).join('\n') };
  } finally {
    handles.forEach(closeSync);
    rmSync(dir, { recursive: true, force: true, maxRetries: 2 });
  }
}

/** The JSON reply of `comfy --json`, which may follow lines meant for people. */
export function parseComfyReply(stdout) {
  for (const line of stdout.trim().split('\n').reverse()) {
    try {
      const value = JSON.parse(line);
      if (value !== null && typeof value === 'object') return value;
    } catch {
      continue;
    }
  }
  return null;
}

function describeProcessFailure({ stdout, stderr }) {
  const message = parseComfyReply(stdout)?.error?.message;
  if (message) return message;
  const lines = stripVTControlCharacters(`${stdout}\n${stderr}`).split('\n');
  return lines.map((l) => l.trim()).filter(Boolean).slice(-5).join('\n') || '理由は出ていません。';
}

/** Who holds the port. pid is null whenever comfy could not name a ComfyUI, whatever the reason. */
async function findListener(deps) {
  const result = await deps.runComfy(['--json', 'stop', '--port', String(PORT), '--dry-run']);
  const pid = parseComfyReply(result.stdout)?.data?.pid;
  if (result.code === 0 && Number.isInteger(pid)) return { pid };
  return { pid: null, reason: describeProcessFailure(result) };
}

// ---- the note that says which ComfyUI is ours ----

const serverNote = (deps) => path.join(deps.stateDir, '.server.json');

function readNote(file) {
  try {
    return JSON.parse(readFileSync(file, 'utf8'));
  } catch {
    return null;
  }
}

function writeServerNote(deps, pid) {
  mkdirSync(deps.stateDir, { recursive: true });
  const note = { pid, owner: deps.owner, startedAt: new Date().toISOString(), outputDir: deps.outputDir };
  writeFileSync(serverNote(deps), `${JSON.stringify(note, null, 2)}\n`);
}

const STARTED_BY = {
  us: '自分が起動したものです',
  otherSession: '別のセッションが起動したものです',
  unknown: 'このコマンドが起動したものではありません',
};

/** The PID alone is not enough: every session reads the same note, so each would take the ComfyUI for its own. */
function whoStarted(deps, pid) {
  const note = readNote(serverNote(deps));
  if (note?.pid !== pid) return 'unknown';
  return note.owner === deps.owner ? 'us' : 'otherSession';
}

// ---- the notes that say which starts and runs are in progress ----

const PROGRESS_NOTE = /^\.(starting|running)-([1-9]\d*)\.json$/;

export function isAlive(pid) {
  try {
    process.kill(pid, 0);
    return true;
  } catch (error) {
    // A process we may not signal is still a process.
    return error.code === 'EPERM';
  }
}

function deleteProgressNote(file) {
  try {
    rmSync(file, { force: true });
  } catch {
    // Another session can be reading or deleting it. A note whose process has ended is ignored anyway.
  }
}

/** The 'starting' or 'running' work of other processes. Notes that a killed process left behind are deleted on the way. */
function othersIn(deps, kind) {
  if (!existsSync(deps.stateDir)) return [];
  const others = [];
  for (const name of readdirSync(deps.stateDir)) {
    // The PID comes from the file name, because the content may still be half written.
    const [, noteKind, digits] = PROGRESS_NOTE.exec(name) ?? [];
    const pid = Number(digits);
    if (noteKind !== kind || pid === process.pid) continue;
    const file = path.join(deps.stateDir, name);
    if (isAlive(pid)) others.push({ pid, file, workflow: readNote(file)?.workflow });
    else deleteProgressNote(file);
  }
  return others;
}

function writeProgressNote(deps, kind, details = {}) {
  mkdirSync(deps.stateDir, { recursive: true });
  const file = path.join(deps.stateDir, `.${kind}-${process.pid}.json`);
  const note = { pid: process.pid, startedAt: new Date().toISOString(), ...details };
  writeFileSync(file, `${JSON.stringify(note, null, 2)}\n`);
  return () => deleteProgressNote(file);
}

const describeRuns = (runs) => runs.map((r) => `${r.workflow ?? '名前の読めない run'}（PID ${r.pid}）`).join('、');

/** The way out when Windows has given the PID of a killed command to an unrelated program. */
const describeNotes = (operation, others) =>
  [`その PID が ${operation} でないと分かっているときは、次のファイルを消してください。`, ...others.map((o) => o.file)].join('\n');

// ---- operations ----

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const gigabytes = (bytes) => (bytes / 1024 ** 3).toFixed(1);

export function outputDirectoryOf(argv = []) {
  const flag = '--output-directory';
  const index = argv.indexOf(flag);
  if (index >= 0) return argv[index + 1] ?? null;
  return argv.find((a) => a.startsWith(`${flag}=`))?.slice(flag.length + 1) ?? null;
}

async function status(_values, _positionals, deps) {
  const { state, stats } = await probe(deps);
  if (state === 'down') deps.log('ComfyUI は止まっています。npm run comfy -- start で起動できます。');
  else if (state === 'silent') deps.log(`${PORT} 番は使われていますが、ComfyUI としての返事がありません。`);
  else await reportServer(stats, deps);
  const runs = othersIn(deps, 'running');
  if (runs.length > 0) deps.log(`実行中の run: ${describeRuns(runs)}`);
  return 0;
}

async function reportServer(stats, deps) {
  deps.log(`ComfyUI は動いています（${deps.baseUrl}）。`);
  const queue = await readQueue(deps).then(describeQueue, (error) => error.message);
  deps.log(`待ち行列: ${queue}`);
  const gpu = stats.devices?.[0];
  if (gpu) deps.log(`空き VRAM: ${gigabytes(gpu.vram_free)} GB / ${gigabytes(gpu.vram_total)} GB`);
  deps.log(`保存先: ${outputDirectoryOf(stats.system.argv) ?? 'ComfyUI の既定の場所'}`);
  const { pid, reason } = await findListener(deps);
  if (pid === null) deps.log(`起動: だれが起動したか、確かめられませんでした（${reason}）。`);
  else deps.log(`起動: ${STARTED_BY[whoStarted(deps, pid)]}（PID ${pid}）。`);
}

async function start(_values, _positionals, deps) {
  for (const folder of [deps.workspace, deps.outputDir]) {
    if (CMD_SYNTAX.test(folder)) {
      throw usageError(
        `起動に使えない記号（& | < > ^ % "）が入っています: ${folder}\n` +
          'COMFY_WORKSPACE か COMFY_OUTPUT_DIR で別の場所にしてください。',
      );
    }
  }
  // Two starts at once would both succeed, and the later one would take over the ComfyUI of the other. The
  // note goes down before the look around, so at least one of the two sees the other.
  const removeNote = writeProgressNote(deps, 'starting');
  try {
    const others = othersIn(deps, 'starting');
    if (others.length > 0) {
      const pids = others.map((o) => `PID ${o.pid}`).join('、');
      throw new ComfyError(
        `ほかの start の途中なので、起動しませんでした（${pids}）。少し待ってから status で確かめてください。\n` +
          describeNotes('start', others),
      );
    }
    return await launchServer(deps);
  } finally {
    removeNote();
  }
}

async function launchServer(deps) {
  const { state } = await probe(deps);
  if (state === 'up') {
    deps.log('ComfyUI はもう動いています。何もしていません。');
    if (whoStarted(deps, (await findListener(deps)).pid) !== 'us') {
      deps.log('自分が起動したものではないので、stop は打たないでください。');
    }
    return 0;
  }
  if (state === 'silent') {
    throw new ComfyError(`${PORT} 番は使われていますが、ComfyUI としての返事がありません。起動しませんでした。`);
  }
  deps.log('ComfyUI を起動しています。返事が来るまで待ちます。');
  const launch = await deps.runComfy(
    [
      '--skip-prompt',
      `--workspace=${deps.workspace}`,
      'launch',
      '--background',
      '--',
      '--listen',
      '127.0.0.1',
      '--port',
      String(PORT),
      '--disable-api-nodes',
      '--output-directory',
      deps.outputDir,
    ],
    { timeoutMs: START_LIMIT_MS },
  );
  // A zero is no proof that this launch won: comfy reads a log that every launch on this port shares, so
  // it also takes the success of another one for its own. The note in start() is what keeps others out.
  if (launch.code !== 0) throw new ComfyError(`ComfyUI を起動できませんでした。\n${describeProcessFailure(launch)}`);

  const since = Date.now();
  while ((await probe(deps)).state !== 'up') {
    if (Date.now() - since > deps.answerLimitMs) {
      throw new ComfyError('起動のコマンドは終わりましたが、ComfyUI の返事がありません。');
    }
    await sleep(deps.pollMs);
  }
  const { pid, reason } = await findListener(deps);
  if (pid === null) {
    throw new ComfyError(
      '起動しましたが、PID を確かめられず、自分が起動した記録を残せませんでした。\n' +
        `PID を確かめられない間は、--force を付けても stop は止めません。status で確かめてください。\n${reason}`,
    );
  }
  writeServerNote(deps, pid);
  deps.log(`ComfyUI を起動しました（${deps.baseUrl}、PID ${pid}）。`);
  return 0;
}

async function stop({ force = false }, _positionals, deps) {
  const { state } = await probe(deps);
  if (state === 'down') {
    rmSync(serverNote(deps), { force: true });
    deps.log('ComfyUI は動いていません。何もしていません。');
    return 0;
  }
  const { pid, reason } = await findListener(deps);
  if (pid === null) throw new ComfyError(`止める相手を確かめられなかったので、止めませんでした。\n${reason}`);
  const startedBy = whoStarted(deps, pid);
  if (!force && startedBy !== 'us') {
    throw new ComfyError(
      `この ComfyUI（PID ${pid}）は、${STARTED_BY[startedBy]}。止めませんでした。\n` +
        'ほかの人が使っていないと分かっているときだけ、--force を付けてください。',
    );
  }
  // Read last, because finding the listener takes seconds and someone may queue work meanwhile.
  const queue = await readQueue(deps);
  if (queue.running.length + queue.pending.length > 0) {
    throw new ComfyError(`生成が残っているので、止めませんでした（${describeQueue(queue)}）。`);
  }
  // The queue is empty between two seeds of a run, so an empty queue alone does not mean nobody is working.
  const runs = othersIn(deps, 'running');
  if (runs.length > 0) {
    throw new ComfyError(`run の途中なので、止めませんでした: ${describeRuns(runs)}\n${describeNotes('run', runs)}`);
  }
  const result = await deps.runComfy(['--json', 'stop', '--port', String(PORT)]);
  if (result.code !== 0) throw new ComfyError(`ComfyUI を止められませんでした。\n${describeProcessFailure(result)}`);
  rmSync(serverNote(deps), { force: true });
  deps.log(`ComfyUI を止めました（PID ${pid}）。`);
  return 0;
}

function makeRunDir(runsDir, name, now = new Date()) {
  const two = (n) => String(n).padStart(2, '0');
  const day = `${now.getFullYear()}${two(now.getMonth() + 1)}${two(now.getDate())}`;
  const base = path.join(runsDir, `${day}-${two(now.getHours())}${two(now.getMinutes())}${two(now.getSeconds())}-${name}`);
  mkdirSync(runsDir, { recursive: true });
  for (let n = 1; ; n += 1) {
    const dir = n === 1 ? base : `${base}-${n}`;
    try {
      mkdirSync(dir);
      mkdirSync(path.join(dir, 'images'));
      return dir;
    } catch (error) {
      // Another session can start the same workflow within the same second.
      if (error.code !== 'EEXIST') throw error;
    }
  }
}

async function makeSheet(dir, deps) {
  const result = await deps.runPython([path.join(SCRIPTS_DIR, 'comfy-sheet.py'), dir]);
  if (result.code !== 0) throw new ComfyError(`一覧を作れませんでした。\n${describeProcessFailure(result)}`);
  deps.log(`一覧: ${path.join(dir, 'sheet.png')}`);
}

/** Checks everything that can be checked without ComfyUI, so a wrong request never reaches it. */
function readRunRequest(values, workflowArg, deps) {
  if (values.seeds === undefined) throw usageError('--seeds が要ります。');
  if (values.image !== undefined && values['use-input']) throw usageError('--image と --use-input は、どちらか片方だけ付けます。');
  const seeds = parseSeeds(values.seeds);
  const denoise = values.denoise === undefined ? null : parseDenoise(values.denoise);
  const loaded = loadWorkflow(workflowArg, deps.workflowDir);
  const imageFile = values.image === undefined ? null : path.resolve(values.image);
  const imageBytes = imageFile && readPng(imageFile);

  let { workflow } = loaded;
  if (denoise !== null) workflow = withDenoise(workflow, denoise);
  withSeed(workflow, seeds[0]);
  if (imageFile) withImage(workflow, '');
  else if (!values['use-input'] && nodesOf(workflow, 'LoadImage').length > 0) {
    throw new ComfyError(
      'このワークフローは絵を読みます。--image <png> で絵を渡すか、--use-input でいまの入力をそのまま使ってください。',
    );
  }
  return { name: loaded.name, workflow, seeds, imageFile, imageBytes };
}

async function run(values, [workflowArg], deps) {
  const job = readRunRequest(values, workflowArg, deps);
  const { state } = await probe(deps);
  if (state === 'down') throw new ComfyError('ComfyUI が動いていません。npm run comfy -- start で起動してください。');
  if (state === 'silent') throw new ComfyError(`${PORT} 番は使われていますが、ComfyUI としての返事がありません。`);
  // Our note goes down before we look at anyone else's: two runs that looked first would both see nobody.
  const removeNote = writeProgressNote(deps, 'running', { workflow: job.name });
  try {
    await waitInLineOrRefuse(values.queue, deps);
    return await makePictures(job, deps);
  } finally {
    removeNote();
  }
}

async function waitInLineOrRefuse(mayQueue, deps) {
  const runs = othersIn(deps, 'running');
  const queue = await readQueue(deps);
  if (runs.length === 0 && queue.running.length + queue.pending.length === 0) return;
  const work = describeQueue(queue) + (runs.length > 0 ? `、実行中の run: ${describeRuns(runs)}` : '');
  if (mayQueue) {
    deps.log(`ほかの生成の後ろに並びます（${work}）。`);
    return;
  }
  const refusal = `ほかの生成が残っています（${work}）。終わるのを待つか、--queue を付けて後ろに並んでください。`;
  throw new ComfyError(runs.length > 0 ? `${refusal}\n${describeNotes('run', runs)}` : refusal);
}

async function makePictures({ name, workflow: checked, seeds, imageFile, imageBytes }, deps) {
  const workflow = imageBytes ? withImage(checked, await uploadImage(deps, imageBytes)) : checked;
  const dir = makeRunDir(deps.runsDir, name);
  writeFileSync(path.join(dir, 'workflow.api.json'), `${JSON.stringify(withSeed(workflow, seeds[0]), null, 2)}\n`);

  let failures = 0;
  let abandoned = false;
  for (const seed of seeds) {
    const row = { seed, status: 'error', seconds: null, images: [], error: null, workflow: name, sourceImage: imageFile };
    try {
      const { promptId, skipped } = await submit(deps, withSeed(workflow, seed));
      row.promptId = promptId;
      if (skipped.length > 0) {
        row.skippedOutputs = skipped;
        deps.error(`種 ${seed}: 作れない出力を飛ばしています。${skipped.join(' / ')}`);
      }
      // Behind a picture of ours that never ended, waiting in the queue has no end either.
      const result = readHistory(await waitForHistory(deps, promptId, { countQueueTime: abandoned }));
      if (!result.ok) throw new ComfyError(result.error);
      for (const image of result.images) row.images.push(await saveImage(deps, image, path.join(dir, 'images')));
      row.seconds = result.seconds;
      row.status = 'success';
      deps.log(`種 ${seed}: ${result.seconds === null ? '' : `${result.seconds.toFixed(1)} 秒 `}${row.images.join('、')}`);
    } catch (error) {
      if (!(error instanceof ComfyError)) throw error;
      if (error instanceof WaitLimitError) abandoned = true;
      row.error = error.message;
      failures += 1;
      deps.error(`種 ${seed}: 失敗しました。${error.message}`);
    }
    appendFileSync(path.join(dir, 'results.jsonl'), `${JSON.stringify(row)}\n`);
  }

  deps.log(`結果: ${dir}`);
  if (failures < seeds.length) await makeSheet(dir, deps);
  if (failures > 0) deps.error(`${seeds.length} 枚のうち ${failures} 枚が失敗しました。`);
  return failures > 0 ? 1 : 0;
}

async function sheet(_values, [folder], deps) {
  const dir = path.resolve(folder);
  if (!existsSync(path.join(dir, 'results.jsonl'))) throw new ComfyError(`記録（results.jsonl）がありません: ${dir}`);
  await makeSheet(dir, deps);
  return 0;
}

const OPERATIONS = new Map([
  ['status', { run: status, options: {}, positionals: 0 }],
  ['start', { run: start, options: {}, positionals: 0 }],
  ['stop', { run: stop, options: { force: { type: 'boolean' } }, positionals: 0 }],
  [
    'run',
    {
      run,
      options: {
        seeds: { type: 'string' },
        image: { type: 'string' },
        'use-input': { type: 'boolean' },
        denoise: { type: 'string' },
        queue: { type: 'boolean' },
      },
      positionals: 1,
    },
  ],
  ['sheet', { run: sheet, options: {}, positionals: 1 }],
]);

function readArguments([name, ...args]) {
  const operation = OPERATIONS.get(name);
  if (!operation) throw usageError(name ? `知らない操作です: ${name}` : '操作を書いてください。');
  let parsed;
  try {
    parsed = parseArgs({ args, options: operation.options, allowPositionals: true });
  } catch (error) {
    throw usageError(`引数を読めません: ${error.message}`);
  }
  if (parsed.positionals.length !== operation.positionals) {
    throw usageError(`${name} に渡す名前は ${operation.positionals} 個です（いまは ${parsed.positionals.length} 個）。`);
  }
  return { operation, ...parsed };
}

/** Everything the operations touch outside this process. Only tests replace these; the command line cannot. */
export function defaultDeps(env = process.env) {
  const home = homedir();
  const compareDir = path.join(home, 'comfyui-compare');
  return {
    baseUrl: BASE_URL,
    workflowDir: WORKFLOW_DIR,
    workspace: env.COMFY_WORKSPACE || 'C:\\ai\\ComfyUI',
    outputDir: env.COMFY_OUTPUT_DIR || path.join(compareDir, 'output'),
    runsDir: env.COMFY_RUNS_DIR || path.join(compareDir, 'runs'),
    stateDir: path.join(compareDir, 'state'),
    owner: env.CLAUDE_CODE_SESSION_ID || null,
    runComfy: (args, options) => runProcess(path.join(home, '.local', 'bin', 'comfy.exe'), args, options),
    runPython: (args) => runProcess('python', args),
    log: (line) => console.log(line),
    error: (line) => console.error(line),
    pollMs: 500,
    pictureLimitMs: 300_000,
    answerLimitMs: 60_000,
  };
}

export async function main(argv, deps = defaultDeps()) {
  try {
    const { operation, values, positionals } = readArguments(argv);
    return await operation.run(values, positionals, deps);
  } catch (error) {
    if (!(error instanceof ComfyError)) throw error;
    deps.error(error.message);
    if (error.exitCode === 2) deps.error(USAGE);
    return error.exitCode;
  }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  process.exitCode = await main(process.argv.slice(2));
}
