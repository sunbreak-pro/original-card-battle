import assert from 'node:assert/strict';
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import http from 'node:http';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { after, afterEach, beforeEach, describe, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import {
  defaultDeps,
  isAlive,
  loadWorkflow,
  main,
  outputDirectoryOf,
  parseComfyReply,
  parseDenoise,
  parseSeeds,
  readHistory,
  runProcess,
  safeFileName,
  withDenoise,
  withImage,
  withSeed,
} from '../comfy.mjs';

const REAL_WORKFLOWS = defaultDeps({}).workflowDir;
const PNG = Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), Buffer.from('picture')]);
const PNG_NAME = /^ocb-[0-9a-f]{12}\.png$/;
const temp = mkdtempSync(path.join(tmpdir(), 'comfy-test-'));
after(() => rmSync(temp, { recursive: true, force: true }));

const sampler = (inputs = {}) => ({ class_type: 'KSampler', inputs: { seed: 5, denoise: 1, ...inputs } });
const loader = () => ({ class_type: 'LoadImage', inputs: { image: 'reference.png' } });
const deadPid = () => spawnSync(process.execPath, ['-e', '0']).pid;
const exitCode = (code) => (error) => error.exitCode === code;

// ---- pure functions ----

test('parseSeeds reads the four forms and merges repeats', () => {
  assert.deepEqual(parseSeeds('3'), [3]);
  assert.deepEqual(parseSeeds('1,4,7'), [1, 4, 7]);
  assert.deepEqual(parseSeeds('1-8'), [1, 2, 3, 4, 5, 6, 7, 8]);
  assert.deepEqual(parseSeeds('1-3,9'), [1, 2, 3, 9]);
  assert.deepEqual(parseSeeds('1-3,2-4,3'), [1, 2, 3, 4]);
});

test('parseSeeds refuses zero, negatives, reversed ranges, text and seeds that lose precision', () => {
  for (const text of ['0', '0-3', '-1', '3-1', 'a', '1-b', '', '1,,2', '1.5', '1-2-3', '99999999999999999999']) {
    assert.throws(() => parseSeeds(text), exitCode(2), text);
  }
});

test('parseSeeds stops at 100 pictures, however the range is written and however large it is', () => {
  assert.equal(parseSeeds('1-100').length, 100);
  assert.equal(parseSeeds('1-100,50-100').length, 100);
  for (const text of ['1-101', '1-60,101-141', '1-1000000000', `1-${Number.MAX_SAFE_INTEGER}`]) {
    assert.throws(() => parseSeeds(text), (error) => error.exitCode === 2 && /100 枚まで/.test(error.message), text);
  }
});

test('parseDenoise accepts 0 to 1 only', () => {
  assert.equal(parseDenoise('0'), 0);
  assert.equal(parseDenoise('0.75'), 0.75);
  assert.equal(parseDenoise('1'), 1);
  for (const text of ['-0.1', '1.01', 'abc', '', ' ', 'NaN']) assert.throws(() => parseDenoise(text), exitCode(2), text);
});

test('withSeed writes either seed field and leaves the original alone', () => {
  const original = { 1: sampler(), 2: loader() };
  assert.equal(withSeed(original, 42)[1].inputs.seed, 42);
  assert.equal(original[1].inputs.seed, 5);
  const noise = { 9: { class_type: 'RandomNoise', inputs: { noise_seed: 1 } } };
  assert.equal(withSeed(noise, 42)[9].inputs.noise_seed, 42);
});

test('withSeed refuses workflows with no seed field or two of them', () => {
  assert.throws(() => withSeed({ 1: loader() }, 1), exitCode(1));
  assert.throws(() => withSeed({ 1: sampler(), 2: sampler() }, 1), exitCode(1));
  assert.throws(() => withSeed({ 1: sampler({ noise_seed: 2 }) }, 1), exitCode(1));
});

test('withDenoise changes the one KSampler and refuses none or two', () => {
  const original = { 1: sampler() };
  assert.equal(withDenoise(original, 0.4)[1].inputs.denoise, 0.4);
  assert.equal(original[1].inputs.denoise, 1);
  assert.throws(() => withDenoise({ 1: loader() }, 0.4), exitCode(1));
  assert.throws(() => withDenoise({ 1: sampler(), 2: sampler() }, 0.4), exitCode(1));
});

test('withImage changes the one LoadImage and refuses none or two', () => {
  const original = { 1: loader() };
  assert.equal(withImage(original, 'a.png')[1].inputs.image, 'a.png');
  assert.equal(original[1].inputs.image, 'reference.png');
  assert.throws(() => withImage({ 1: sampler() }, 'a.png'), exitCode(1));
  assert.throws(() => withImage({ 1: loader(), 2: loader() }, 'a.png'), exitCode(1));
});

test('every workflow in the repository loads by name and has exactly one seed field', () => {
  const names = readdirSync(REAL_WORKFLOWS).filter((f) => f.endsWith('.api.json'));
  assert.ok(names.length >= 5);
  for (const file of names) {
    const { name, workflow } = loadWorkflow(file.replace('.api.json', ''), REAL_WORKFLOWS);
    assert.equal(`${name}.api.json`, file);
    assert.notDeepEqual(withSeed(workflow, 987654), workflow);
  }
});

test('loadWorkflow takes a path, and refuses missing, broken and editor-format files', () => {
  const file = path.join(temp, 'mine.json');
  writeFileSync(file, JSON.stringify({ 1: sampler() }));
  assert.equal(loadWorkflow(file, REAL_WORKFLOWS).name, 'mine');
  assert.throws(() => loadWorkflow('no-such', REAL_WORKFLOWS), /restyle-zimage/);
  writeFileSync(file, '{');
  assert.throws(() => loadWorkflow(file, REAL_WORKFLOWS), exitCode(2));
  writeFileSync(file, JSON.stringify({ nodes: [{ id: 1 }], links: [] }));
  assert.throws(() => loadWorkflow(file, REAL_WORKFLOWS), exitCode(2));
});

test('safeFileName keeps the bare name and refuses names that point elsewhere', () => {
  assert.equal(safeFileName('a_cut_00001_.png'), 'a_cut_00001_.png');
  assert.equal(safeFileName('../../evil.png'), 'evil.png');
  assert.equal(safeFileName('..\\..\\evil.png'), 'evil.png');
  assert.equal(safeFileName('C:\\Windows\\evil.png'), 'evil.png');
  for (const name of ['..', '.', '', 'a/..', 'note.png:hidden']) assert.throws(() => safeFileName(name), exitCode(1), name);
});

test('readHistory measures the run time and names the reason of a failure', () => {
  const status = (status_str, ...messages) => ({ status: { status_str, messages }, outputs: { 1: { images: [{}] } } });
  const start = ['execution_start', { timestamp: 1000 }];
  assert.equal(readHistory(status('success', start, ['execution_success', { timestamp: 8500 }])).seconds, 7.5);
  assert.equal(readHistory(status('success')).seconds, null);
  const broken = ['execution_error', { node_type: 'KSampler', exception_message: 'out of memory' }];
  assert.equal(readHistory(status('error', start, broken)).error, 'KSampler: out of memory');
  assert.match(readHistory(status('error', start, ['execution_interrupted', {}])).error, /止められました/);
  assert.equal(readHistory({ status: { status_str: 'success', messages: [] }, outputs: {} }).ok, false);
});

test('parseComfyReply finds the JSON line after lines meant for people', () => {
  assert.deepEqual(parseComfyReply('Would stop ComfyUI\r\n  python main.py\r\n{"data":{"pid":7}}\r\n'), { data: { pid: 7 } });
  assert.equal(parseComfyReply('nothing here\n42\n'), null);
  assert.equal(parseComfyReply(''), null);
});

test('outputDirectoryOf reads both spellings of the flag', () => {
  assert.equal(outputDirectoryOf(['main.py', '--output-directory', 'D:\\out']), 'D:\\out');
  assert.equal(outputDirectoryOf(['main.py', '--output-directory=D:\\out']), 'D:\\out');
  assert.equal(outputDirectoryOf(['main.py']), null);
});

test('the environment moves the folders but never the address or the notes', () => {
  const { stateDir } = defaultDeps({});
  assert.equal(path.basename(stateDir), 'state');
  assert.equal(defaultDeps({ COMFY_RUNS_DIR: 'R', COMFY_OUTPUT_DIR: 'O', COMFY_STATE_DIR: 'S' }).stateDir, stateDir);
  assert.equal(defaultDeps({ CLAUDE_CODE_SESSION_ID: 'session' }).owner, 'session');
  assert.equal(defaultDeps({}).owner, null);
  const env = { COMFY_WORKSPACE: 'W', COMFY_OUTPUT_DIR: 'O', COMFY_RUNS_DIR: 'R', COMFY_URL: 'http://x', COMFY_HOST: 'x', COMFY_PORT: '1' };
  const { baseUrl, workspace, outputDir, runsDir } = defaultDeps(env);
  assert.deepEqual({ baseUrl, workspace, outputDir, runsDir }, { baseUrl: 'http://127.0.0.1:8188', workspace: 'W', outputDir: 'O', runsDir: 'R' });
});

test('isAlive knows the living from the dead, and counts a process it may not signal as living', (t) => {
  assert.equal(isAlive(process.pid), true);
  assert.equal(isAlive(deadPid()), false);
  t.mock.method(process, 'kill', () => {
    throw Object.assign(new Error('not permitted'), { code: 'EPERM' });
  });
  assert.equal(isAlive(1), true);
});

// ---- child processes ----

describe('runProcess', () => {
  test('returns the exit code and both outputs, and passes PYTHONUTF8', async () => {
    const script = 'console.log(process.env.PYTHONUTF8, process.argv[1]); console.error("種"); process.exit(3)';
    const result = await runProcess(process.execPath, ['-e', script, 'a b "c" & d']);
    assert.deepEqual(result, { code: 3, stdout: '1 a b "c" & d\n', stderr: '種\n' });
  });

  test('reports a missing program and a program that never ends as failures', async () => {
    assert.equal((await runProcess(path.join(temp, 'no-such.exe'), [])).code, -1);
    const endless = await runProcess(process.execPath, ['-e', 'setInterval(() => {}, 1000)'], { timeoutMs: 300 });
    assert.equal(endless.code, -1);
    assert.match(endless.stderr, /終わりませんでした/);
  });

  test('does not wait for a process that the program left running with its output', async () => {
    const child = 'setTimeout(() => {}, 6000)';
    const parent = `require("child_process").spawn(process.execPath, ["-e", ${JSON.stringify(child)}], { stdio: "inherit", detached: true }).unref()`;
    const began = Date.now();
    assert.equal((await runProcess(process.execPath, ['-e', parent])).code, 0);
    assert.ok(Date.now() - began < 5000);
  });
});

// ---- operations against a fake ComfyUI ----

const OUR_PID = 24068;

/** A ComfyUI that finishes every prompt at once unless `answer(seed)` says otherwise. */
async function startFakeComfy() {
  const fake = {
    queue: { queue_running: [], queue_pending: [] },
    posts: [],
    prompts: [],
    uploads: [],
    uploadedAs: null,
    /** @returns {{http?: number, body?: object, history?: object|null}} */
    answer: () => ({}),
    history: {},
    images: (seed) => [
      { filename: `t_raw_${seed}.png`, subfolder: 'ocb', type: 'output' },
      { filename: `t_cut_${seed}.png`, subfolder: 'ocb', type: 'output' },
    ],
  };
  const server = http.createServer(async (req, res) => {
    const chunks = [];
    for await (const chunk of req) chunks.push(chunk);
    const body = Buffer.concat(chunks);
    const url = new URL(req.url, 'http://fake');
    const reply = (value, code = 200) => {
      res.writeHead(code, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify(value));
    };
    if (req.method === 'POST') fake.posts.push(url.pathname);
    if (url.pathname === '/queue' && req.method === 'GET') {
      fake.onQueue?.();
      return reply(fake.queue);
    }
    if (url.pathname === '/system_stats') {
      const argv = ['main.py', '--output-directory', 'D:\\pictures'];
      return reply({ system: { argv }, devices: [{ vram_free: 3 * 1024 ** 3, vram_total: 8 * 1024 ** 3 }] });
    }
    if (url.pathname === '/upload/image') {
      const text = body.toString('latin1');
      const name = /name="image"; filename="([^"]+)"/.exec(text)[1];
      fake.onUpload?.();
      fake.uploads.push({ name, overwrite: text.includes('name="overwrite"'), whole: body.includes(PNG) });
      return reply({ name: fake.uploadedAs ?? name, subfolder: '', type: 'input' });
    }
    if (url.pathname === '/prompt') {
      const { prompt } = JSON.parse(body);
      fake.prompts.push(prompt);
      fake.onPrompt?.();
      const { inputs } = Object.values(prompt).find((n) => 'seed' in n.inputs || 'noise_seed' in n.inputs);
      const seed = inputs.seed ?? inputs.noise_seed;
      const answer = fake.answer(seed);
      if (answer.http) return reply(answer.body, answer.http);
      const id = `id-${seed}`;
      const messages = [
        ['execution_start', { timestamp: 1000 }],
        ['execution_success', { timestamp: 13400 }],
      ];
      const done = { status: { status_str: 'success', completed: true, messages }, outputs: { 25: { images: fake.images(seed) } } };
      if (answer.history !== null) fake.history[id] = answer.history ?? done;
      return reply({ prompt_id: id, number: 1, node_errors: answer.nodeErrors ?? {} });
    }
    if (url.pathname.startsWith('/history/')) {
      const id = url.pathname.slice('/history/'.length);
      fake.onHistory?.(id);
      return reply(id in fake.history ? { [id]: fake.history[id] } : {});
    }
    if (url.pathname === '/view') {
      await fake.onView?.();
      res.writeHead(200, { 'Content-Type': 'image/png' });
      return res.end(['filename', 'subfolder', 'type'].map((k) => url.searchParams.get(k)).join('|'));
    }
    return reply({}, 404);
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  fake.url = `http://127.0.0.1:${server.address().port}`;
  fake.close = async () => {
    const closed = new Promise((resolve) => server.close(resolve));
    server.closeAllConnections();
    await closed;
  };
  return fake;
}

describe('operations', () => {
  let fake;
  let deps;
  let output;
  let comfyCalls;
  let sheets;
  let listener;
  let count = 0;

  beforeEach(async () => {
    fake = await startFakeComfy();
    output = [];
    comfyCalls = [];
    sheets = [];
    listener = { code: 0, stdout: `Would stop ComfyUI\n{"data":{"pid":${OUR_PID},"port":8188}}\n`, stderr: '' };
    const root = path.join(temp, `case-${(count += 1)}`);
    const workflowDir = path.join(root, 'workflows');
    mkdirSync(workflowDir, { recursive: true });
    writeFileSync(path.join(workflowDir, 'plain.api.json'), JSON.stringify({ 1: sampler() }));
    writeFileSync(path.join(workflowDir, 'restyle.api.json'), JSON.stringify({ 1: sampler(), 2: loader() }));
    writeFileSync(path.join(workflowDir, 'noise.api.json'), JSON.stringify({ 1: { class_type: 'RandomNoise', inputs: { noise_seed: 1 } } }));
    writeFileSync(path.join(root, 'source.png'), PNG);
    deps = {
      ...defaultDeps({ COMFY_WORKSPACE: 'W:\\comfy', COMFY_OUTPUT_DIR: 'O:\\my out', COMFY_RUNS_DIR: path.join(root, 'runs') }),
      baseUrl: fake.url,
      workflowDir,
      // Without this the tests would write into the notes that real sessions are using.
      stateDir: path.join(root, 'state'),
      owner: 'session-a',
      source: path.join(root, 'source.png'),
      runComfy: async (args) => {
        comfyCalls.push(args);
        return args.includes('--dry-run') ? listener : { code: 0, stdout: '', stderr: '' };
      },
      runPython: async (args) => {
        sheets.push(args.at(-1));
        return { code: 0, stdout: '', stderr: '' };
      },
      log: (line) => output.push(line),
      error: (line) => output.push(line),
      pollMs: 5,
      pictureLimitMs: 150,
      answerLimitMs: 150,
    };
  });
  afterEach(() => fake.close());

  const note = () => path.join(deps.stateDir, '.server.json');
  const claimServer = (pid, owner = deps.owner) => {
    mkdirSync(deps.stateDir, { recursive: true });
    writeFileSync(note(), JSON.stringify({ pid, owner }));
  };
  const runDirs = () => (existsSync(deps.runsDir) ? readdirSync(deps.runsDir) : []);
  const rows = (dir) => readFileSync(path.join(dir, 'results.jsonl'), 'utf8').trim().split('\n').map((l) => JSON.parse(l));
  const onlyRun = () => {
    assert.equal(runDirs().length, 1);
    return path.join(deps.runsDir, runDirs()[0]);
  };
  const said = () => output.join('\n');
  const stopCalls = () => comfyCalls.filter((args) => args.includes('stop') && !args.includes('--dry-run'));

  test('run leaves the pictures, the workflow, the record and the sheet in one folder', async () => {
    assert.equal(await main(['run', 'plain', '--seeds', '3,8', '--denoise', '0.5'], deps), 0);
    const dir = onlyRun();
    assert.match(path.basename(dir), /^\d{8}-\d{6}-plain$/);
    assert.deepEqual(readdirSync(dir).sort(), ['images', 'results.jsonl', 'workflow.api.json']);
    assert.deepEqual(readdirSync(path.join(dir, 'images')).sort(), ['t_cut_3.png', 't_cut_8.png', 't_raw_3.png', 't_raw_8.png']);
    assert.equal(readFileSync(path.join(dir, 'images/t_cut_3.png'), 'utf8'), 't_cut_3.png|ocb|output');
    assert.deepEqual(JSON.parse(readFileSync(path.join(dir, 'workflow.api.json'), 'utf8')), { 1: sampler({ seed: 3, denoise: 0.5 }) });
    assert.deepEqual(fake.prompts.map((p) => p[1].inputs), [{ seed: 3, denoise: 0.5 }, { seed: 8, denoise: 0.5 }]);
    assert.deepEqual(rows(dir).map((r) => [r.seed, r.status, r.seconds, r.images, r.promptId]), [
      [3, 'success', 12.4, ['t_raw_3.png', 't_cut_3.png'], 'id-3'],
      [8, 'success', 12.4, ['t_raw_8.png', 't_cut_8.png'], 'id-8'],
    ]);
    assert.deepEqual(sheets, [dir]);
  });

  test('two runs in the same second get their own folders', async () => {
    const codes = await Promise.all([1, 2, 3].map((seed) => main(['run', 'plain', '--seeds', String(seed)], deps)));
    assert.deepEqual(codes, [0, 0, 0]);
    assert.equal(runDirs().length, 3);
  });

  test('run writes noise_seed when the workflow uses that field', async () => {
    assert.equal(await main(['run', 'noise', '--seeds', '6'], deps), 0);
    assert.equal(fake.prompts[0][1].inputs.noise_seed, 6);
  });

  test('run sends --image under a name made from its content and uses the name that came back', async () => {
    fake.uploadedAs = 'renamed (1).png';
    assert.equal(await main(['run', 'restyle', '--seeds', '1', '--image', deps.source], deps), 0);
    assert.equal(fake.uploads.length, 1);
    assert.match(fake.uploads[0].name, PNG_NAME);
    assert.deepEqual({ overwrite: fake.uploads[0].overwrite, whole: fake.uploads[0].whole }, { overwrite: false, whole: true });
    assert.equal(fake.prompts[0][2].inputs.image, 'renamed (1).png');
    assert.equal(rows(onlyRun())[0].sourceImage, deps.source);
  });

  test('run --use-input keeps the input that the workflow names and uploads nothing', async () => {
    assert.equal(await main(['run', 'restyle', '--seeds', '1', '--use-input'], deps), 0);
    assert.deepEqual(fake.uploads, []);
    assert.equal(fake.prompts[0][2].inputs.image, 'reference.png');
  });

  test('run refuses a workflow that reads a picture when neither --image nor --use-input is given', async () => {
    assert.equal(await main(['run', 'restyle', '--seeds', '1'], deps), 1);
    assert.match(said(), /--use-input/);
    assert.deepEqual(fake.posts, []);
    assert.deepEqual(runDirs(), []);
  });

  test('run refuses --denoise without a KSampler, and --image without a LoadImage', async () => {
    assert.equal(await main(['run', 'noise', '--seeds', '1', '--denoise', '0.5'], deps), 1);
    assert.equal(await main(['run', 'plain', '--seeds', '1', '--image', deps.source], deps), 1);
    assert.deepEqual(fake.posts, []);
  });

  for (const [title, queue] of [
    ['running', { queue_running: [[1, 'other', {}]], queue_pending: [] }],
    ['pending', { queue_running: [], queue_pending: [[2, 'other', {}]] }],
  ]) {
    test(`run and stop refuse while someone else's work is ${title}, and post nothing`, async () => {
      fake.queue = queue;
      claimServer(OUR_PID);
      assert.equal(await main(['run', 'restyle', '--seeds', '1', '--image', deps.source], deps), 1);
      assert.equal(await main(['stop'], deps), 1);
      assert.equal(await main(['stop', '--force'], deps), 1);
      assert.deepEqual(fake.posts, []);
      assert.deepEqual(stopCalls(), []);
      assert.deepEqual(runDirs(), []);
      assert.ok(existsSync(note()));
    });
  }

  test('an unreadable queue counts as busy for run and stop', async () => {
    fake.queue = {};
    claimServer(OUR_PID);
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.equal(await main(['stop'], deps), 1);
    assert.deepEqual(fake.posts, []);
    assert.deepEqual(stopCalls(), []);
  });

  test('run --queue lines up behind the other work, and waiting there does not use up the limit', async () => {
    fake.queue = { queue_running: [[1, 'other', {}]], queue_pending: [[2, 'id-1', {}]] };
    fake.answer = () => ({ history: null });
    const freeAt = Date.now() + deps.pictureLimitMs * 3;
    fake.onHistory = (id) => {
      if (Date.now() < freeAt || id in fake.history) return;
      fake.queue = { queue_running: [], queue_pending: [] };
      fake.history[id] = { status: { status_str: 'success', messages: [] }, outputs: { 1: { images: fake.images(1) } } };
    };
    assert.equal(await main(['run', 'plain', '--seeds', '1', '--queue'], deps), 0);
    assert.deepEqual(fake.posts, ['/prompt']);
  });

  test('run goes on to the next seed after a failure, records the reason and ends with 1', async () => {
    const messages = [['execution_error', { node_type: 'KSampler', exception_message: 'out of memory' }]];
    fake.answer = (seed) => {
      if (seed === 1) return { http: 400, body: { error: { message: 'Prompt outputs failed validation' }, node_errors: { 4: { class_type: 'LoadImage', errors: [{ message: 'Invalid image file', details: 'x.png' }] } } } };
      if (seed === 2) return { history: { status: { status_str: 'error', messages }, outputs: {} } };
      if (seed === 3) return { history: null };
      return {};
    };
    assert.equal(await main(['run', 'plain', '--seeds', '1-4'], deps), 1);
    const dir = onlyRun();
    assert.deepEqual(rows(dir).map((r) => r.status), ['error', 'error', 'error', 'success']);
    assert.match(rows(dir)[0].error, /Prompt outputs failed validation.*LoadImage.*Invalid image file x\.png/);
    assert.match(rows(dir)[1].error, /out of memory/);
    assert.match(rows(dir)[2].error, /終わりませんでした/);
    assert.equal(fake.prompts.length, 4);
    assert.deepEqual(sheets, [dir]);
    assert.match(said(), /4 枚のうち 3 枚が失敗しました/);
  });

  test('a picture queued behind one of ours that never ended still gives up at the limit', async () => {
    fake.answer = (seed) => {
      if (seed === 2) fake.queue = { queue_running: [[1, 'id-1', {}]], queue_pending: [[2, 'id-2', {}]] };
      return { history: null };
    };
    assert.equal(await main(['run', 'plain', '--seeds', '1,2'], deps), 1);
    assert.equal(rows(onlyRun()).length, 2);
    assert.deepEqual(sheets, []);
  });

  test('run records outputs that ComfyUI skipped', async () => {
    fake.answer = () => ({ nodeErrors: { 21: { class_type: 'RemoveBackground', errors: [{ message: 'Value not in list' }] } } });
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 0);
    assert.match(rows(onlyRun())[0].skippedOutputs[0], /RemoveBackground.*Value not in list/);
    assert.match(said(), /飛ばしています/);
  });

  test('pictures stay inside the run folder and never overwrite each other', async () => {
    fake.images = () => [
      { filename: '..\\..\\..\\evil.png', subfolder: '', type: 'output' },
      { filename: '../evil.png', subfolder: 'b', type: 'output' },
    ];
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 0);
    const dir = onlyRun();
    assert.deepEqual(readdirSync(path.join(dir, 'images')).sort(), ['evil-2.png', 'evil.png']);
    assert.deepEqual(rows(dir)[0].images, ['evil.png', 'evil-2.png']);
    assert.deepEqual(readdirSync(deps.runsDir), [path.basename(dir)]);
  });

  test('run ends with 1 when only the sheet fails', async () => {
    deps.runPython = async () => ({ code: 1, stdout: '', stderr: 'no Pillow' });
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.match(said(), /no Pillow/);
    assert.equal(rows(onlyRun())[0].status, 'success');
  });

  test('without ComfyUI, status ends with 0 and run with 1', async () => {
    await fake.close();
    assert.equal(await main(['status'], deps), 0);
    assert.match(said(), /止まっています/);
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.deepEqual(comfyCalls, []);
    assert.deepEqual(runDirs(), []);
  });

  test('status shows the queue, the memory, the folder and whether we started it', async () => {
    fake.queue = { queue_running: [[1, 'a', {}]], queue_pending: [[2, 'b', {}], [3, 'c', {}]] };
    claimServer(OUR_PID);
    assert.equal(await main(['status'], deps), 0);
    for (const part of ['実行中 1 件、待ち 2 件', '3.0 GB / 8.0 GB', 'D:\\pictures', '起動: 自分が起動したものです']) {
      assert.ok(said().includes(part), part);
    }
    assert.equal(await main(['status'], { ...deps, owner: 'session-b' }), 0);
    assert.match(said(), /起動: 別のセッションが起動したものです/);
    claimServer(1);
    await main(['status'], deps);
    assert.match(said(), /起動: このコマンドが起動したものではありません/);
    listener = { code: 1, stdout: '{"error":{"message":"Nothing is listening"}}', stderr: '' };
    assert.equal(await main(['status'], deps), 0);
    assert.match(said(), /確かめられませんでした（Nothing is listening）/);
    assert.deepEqual(stopCalls(), []);
  });

  test('start launches comfy with the fixed arguments, waits for an answer and notes the PID', async () => {
    const { url } = fake;
    await fake.close();
    const port = Number(new URL(url).port);
    const late = http.createServer((_req, res) => res.end('{"system":{"argv":[]}}'));
    deps.answerLimitMs = 10_000;
    deps.runComfy = async (args) => {
      comfyCalls.push(args);
      if (args.includes('--dry-run')) return { code: 1, stdout: '', stderr: 'cannot tell' };
      if (!late.listening) setTimeout(() => late.listen(port, '127.0.0.1'), 100);
      return { code: 0, stdout: '', stderr: '' };
    };
    try {
      assert.equal(await main(['start'], deps), 1);
      assert.match(said(), /PID を確かめられず/);
      assert.match(said(), /--force を付けても stop は止めません/);
      assert.equal(existsSync(note()), false);

      await new Promise((resolve) => late.close(resolve).closeAllConnections());
      const launch = deps.runComfy;
      deps.runComfy = async (args) => (args.includes('--dry-run') ? listener : launch(args));
      assert.equal(await main(['start'], deps), 0);
    } finally {
      late.close();
      late.closeAllConnections();
    }
    assert.deepEqual(comfyCalls.at(-1), [
      '--skip-prompt',
      '--workspace=W:\\comfy',
      'launch',
      '--background',
      '--',
      '--listen',
      '127.0.0.1',
      '--port',
      '8188',
      '--disable-api-nodes',
      '--output-directory',
      'O:\\my out',
    ]);
    const { pid, owner } = JSON.parse(readFileSync(note(), 'utf8'));
    assert.deepEqual({ pid, owner }, { pid: OUR_PID, owner: 'session-a' });
  });

  test('start does nothing when ComfyUI already answers, and does not claim it', async () => {
    assert.equal(await main(['start'], deps), 0);
    assert.ok(comfyCalls.every((args) => args.includes('--dry-run')));
    assert.match(said(), /stop は打たないでください/);
    assert.equal(existsSync(note()), false);

    output.length = 0;
    claimServer(OUR_PID);
    assert.equal(await main(['start'], deps), 0);
    assert.match(said(), /もう動いています/);
    assert.doesNotMatch(said(), /stop は打たないでください/);
  });

  test('start refuses folders with characters that cmd.exe would act on, before comfy is called', async () => {
    await fake.close();
    for (const character of '&|<>^%"') {
      for (const folder of ['workspace', 'outputDir']) {
        assert.equal(await main(['start'], { ...deps, [folder]: `C:\\a${character}b` }), 2, `${folder} ${character}`);
      }
    }
    assert.deepEqual(comfyCalls, []);
  });

  test('start ends with 1 and claims nothing when comfy fails, even if someone answers by then', async () => {
    const port = Number(new URL(fake.url).port);
    await fake.close();
    const other = http.createServer((_req, res) => res.end('{"system":{"argv":[]}}'));
    deps.runComfy = async () => {
      await new Promise((resolve) => other.listen(port, '127.0.0.1', resolve));
      return { code: 1, stdout: 'The 8188 port is already in use.', stderr: '' };
    };
    try {
      assert.equal(await main(['start'], deps), 1);
    } finally {
      other.close();
      other.closeAllConnections();
    }
    assert.match(said(), /already in use/);
    assert.equal(existsSync(note()), false);
  });

  test('start ends with 1 and claims nothing when ComfyUI never answers', async () => {
    await fake.close();
    assert.equal(await main(['start'], deps), 1);
    assert.match(said(), /返事がありません/);
    assert.equal(existsSync(note()), false);
  });

  const startNotes = () => (existsSync(deps.stateDir) ? readdirSync(deps.stateDir).filter((f) => f.startsWith('.starting-')) : []);

  test('a second start during the first one launches nothing and does not take over the ComfyUI', async () => {
    const port = Number(new URL(fake.url).port);
    await fake.close();
    const late = http.createServer((_req, res) => res.end('{"system":{"argv":[]}}'));
    // comfy itself would report success to both, so the second launch succeeds here too.
    const script = `
      import { defaultDeps, main } from ${JSON.stringify(new URL('../comfy.mjs', import.meta.url).href)};
      const { baseUrl, stateDir } = JSON.parse(process.argv[1]);
      const runComfy = async (args) => {
        if (!args.includes('--dry-run')) console.log('LAUNCHED');
        return { code: 0, stdout: '', stderr: '' };
      };
      const deps = { ...defaultDeps({}), baseUrl, stateDir, owner: 'session-b', runComfy, answerLimitMs: 50, pollMs: 5 };
      process.exitCode = await main(['start'], { ...deps, log: console.log, error: console.log });`;
    let second;
    deps.runComfy = async (args) => {
      if (args.includes('--dry-run')) return listener;
      const settings = JSON.stringify({ baseUrl: deps.baseUrl, stateDir: deps.stateDir });
      second = await runProcess(process.execPath, ['--input-type=module', '-e', script, settings]);
      await new Promise((resolve) => late.listen(port, '127.0.0.1', resolve));
      return { code: 0, stdout: '', stderr: '' };
    };
    try {
      assert.equal(await main(['start'], deps), 0, said());
    } finally {
      late.close();
      late.closeAllConnections();
    }
    assert.equal(second.code, 1);
    assert.doesNotMatch(second.stdout, /LAUNCHED/);
    assert.match(second.stdout, new RegExp(`ほかの start の途中なので、起動しませんでした（PID ${process.pid}）`));
    assert.ok(second.stdout.includes(path.join(deps.stateDir, `.starting-${process.pid}.json`)));
    assert.equal(JSON.parse(readFileSync(note(), 'utf8')).owner, 'session-a');
    assert.deepEqual(startNotes(), []);
  });

  test('start ignores the note of a start that was killed, and leaves none after a failure or a crash', async () => {
    await fake.close();
    mkdirSync(deps.stateDir, { recursive: true });
    writeFileSync(path.join(deps.stateDir, `.starting-${deadPid()}.json`), '{"pid":');
    deps.runComfy = async () => ({ code: 1, stdout: 'no', stderr: '' });
    assert.equal(await main(['start'], deps), 1);
    assert.match(said(), /起動できませんでした/);
    assert.deepEqual(startNotes(), []);

    deps.runComfy = async () => {
      assert.deepEqual(startNotes(), [`.starting-${process.pid}.json`]);
      throw new TypeError('a bug');
    };
    await assert.rejects(main(['start'], deps), TypeError);
    assert.deepEqual(startNotes(), []);
  });

  test('stop stops the ComfyUI we started and forgets it', async () => {
    claimServer(OUR_PID);
    assert.equal(await main(['stop'], deps), 0);
    assert.deepEqual(stopCalls(), [['--json', 'stop', '--port', '8188']]);
    assert.equal(existsSync(note()), false);
  });

  test('stop refuses a ComfyUI with another PID or no note, unless --force is given', async () => {
    assert.equal(await main(['stop'], deps), 1);
    claimServer(OUR_PID + 1);
    assert.equal(await main(['stop'], deps), 1);
    assert.match(said(), /このコマンドが起動したものではありません/);
    assert.deepEqual(stopCalls(), []);
    assert.equal(await main(['stop', '--force'], deps), 0);
    assert.equal(stopCalls().length, 1);
  });

  test('a second session that was told "already running" cannot stop the first one\'s ComfyUI', async () => {
    const port = Number(new URL(fake.url).port);
    await fake.close();
    const idle = '{"system":{"argv":[]},"queue_running":[],"queue_pending":[]}';
    const server = http.createServer((_req, res) => res.end(idle));
    const runComfy = async (args) => {
      if (args.includes('launch')) await new Promise((resolve) => server.listen(port, '127.0.0.1', resolve));
      return deps.runComfy(args);
    };
    const a = { ...deps, runComfy };
    const b = { ...deps, runComfy, owner: 'session-b' };
    try {
      assert.equal(await main(['start'], a), 0);
      output.length = 0;
      assert.equal(await main(['start'], b), 0);
      assert.match(said(), /もう動いています[^]*stop は打たないでください/);
      assert.equal(await main(['stop'], b), 1);
      assert.match(said(), /別のセッションが起動したものです。止めませんでした/);
      assert.deepEqual(stopCalls(), []);
      assert.equal(await main(['stop'], a), 0);
      assert.equal(stopCalls().length, 1);
    } finally {
      server.close();
      server.closeAllConnections();
    }
  });

  test('stop compares owners: none and none match, a session and none do not, --force passes', async () => {
    const stopAs = (owner, ...flags) => main(['stop', ...flags], { ...deps, owner });
    claimServer(OUR_PID, null);
    assert.equal(await stopAs('session-a'), 1);
    assert.equal(await stopAs(null), 0);
    claimServer(OUR_PID, 'session-a');
    assert.equal(await stopAs(null), 1);
    assert.equal(await stopAs('session-b'), 1);
    assert.equal(stopCalls().length, 1);
    assert.equal(await stopAs('session-b', '--force'), 0);
    assert.equal(stopCalls().length, 2);
  });

  test('stop refuses, even with --force, when comfy cannot name the process', async () => {
    claimServer(OUR_PID);
    for (const reply of [
      { code: 1, stdout: '{"ok":false,"data":null,"error":{"message":"Refusing to stop pid 9"}}', stderr: '' },
      { code: 1, stdout: `{"data":{"pid":${OUR_PID}}}`, stderr: '' },
      { code: 0, stdout: 'no json at all', stderr: '' },
      { code: -1, stdout: '', stderr: 'spawn ENOENT' },
    ]) {
      listener = reply;
      assert.equal(await main(['stop'], deps), 1);
      assert.equal(await main(['stop', '--force'], deps), 1);
    }
    assert.deepEqual(stopCalls(), []);
    assert.ok(existsSync(note()));
  });

  test('stop keeps the note when comfy fails to stop the process', async () => {
    claimServer(OUR_PID);
    deps.runComfy = async (args) => (args.includes('--dry-run') ? listener : { code: 1, stdout: '', stderr: 'denied' });
    assert.equal(await main(['stop'], deps), 1);
    assert.ok(existsSync(note()));
  });

  test('stop has nothing to do when ComfyUI is not running', async () => {
    await fake.close();
    claimServer(OUR_PID);
    assert.equal(await main(['stop'], deps), 0);
    assert.deepEqual(comfyCalls, []);
    assert.equal(existsSync(note()), false);
  });

  // The parent process stands in for another session: it is alive, and it is not us.
  const runNote = (pid) => path.join(deps.stateDir, `.running-${pid}.json`);
  const leaveRunNote = (pid, text = JSON.stringify({ pid, workflow: 'other-work' })) => {
    mkdirSync(deps.stateDir, { recursive: true });
    writeFileSync(runNote(pid), text);
  };
  const runNotes = () => (existsSync(deps.stateDir) ? readdirSync(deps.stateDir).filter((f) => f.startsWith('.running-')) : []);

  const elsewhereRuns = () => `${deps.runsDir}-elsewhere`;

  /** `run` in a real second process, which keeps its results in a folder of its own. */
  const runElsewhere = (...args) => {
    const script = `
      import { defaultDeps, main } from ${JSON.stringify(new URL('../comfy.mjs', import.meta.url).href)};
      const { argv, ...shared } = JSON.parse(process.argv[1]);
      const runPython = async () => ({ code: 0, stdout: '', stderr: '' });
      process.exitCode = await main(argv, { ...defaultDeps(), ...shared, runPython, pollMs: 5 });`;
    const { baseUrl, workflowDir, stateDir } = deps;
    const settings = JSON.stringify({ baseUrl, workflowDir, stateDir, argv: ['run', ...args] });
    const child = spawn(process.execPath, ['--input-type=module', '-e', script, settings], {
      env: { ...process.env, COMFY_RUNS_DIR: elsewhereRuns() },
      stdio: 'ignore',
    });
    return { child, ended: new Promise((resolve) => child.on('exit', resolve)) };
  };

  test('stop refuses between two seeds of a run in another process and runs folder, even with --force', async () => {
    claimServer(OUR_PID);
    const codes = [];
    fake.onView = async () => {
      if (codes.length > 0) return;
      assert.deepEqual(fake.queue, { queue_running: [], queue_pending: [] });
      assert.equal(fake.prompts.length, 1);
      codes.push(await main(['stop'], deps), await main(['stop', '--force'], deps));
      await main(['status'], deps);
    };
    const elsewhere = runElsewhere('plain', '--seeds', '1,2');
    assert.equal(await elsewhere.ended, 0);
    assert.deepEqual(codes, [1, 1]);
    assert.deepEqual(stopCalls(), []);
    assert.match(said(), new RegExp(`run の途中なので、止めませんでした: plain（PID ${elsewhere.child.pid}）`));
    assert.match(said(), new RegExp(`^実行中の run: plain（PID ${elsewhere.child.pid}）$`, 'm'));
    assert.equal(fake.prompts.length, 2);
    assert.equal(readdirSync(elsewhereRuns()).length, 1);
    assert.deepEqual(runDirs(), []);
    assert.deepEqual(runNotes(), []);
    assert.equal(await main(['stop'], deps), 0);
  });

  test('the note of a run that was killed is ignored and deleted', async () => {
    claimServer(OUR_PID);
    fake.onView = () => elsewhere.child.kill('SIGKILL');
    const elsewhere = runElsewhere('plain', '--seeds', '1');
    await elsewhere.ended;
    fake.onView = undefined;
    assert.deepEqual(runNotes(), [`.running-${elsewhere.child.pid}.json`]);
    assert.equal(await main(['run', 'plain', '--seeds', '2'], deps), 0);
    assert.deepEqual(runNotes(), []);

    leaveRunNote(deadPid());
    assert.equal(await main(['status'], deps), 0);
    assert.doesNotMatch(said(), /実行中の run/);
    assert.deepEqual(runNotes(), []);

    leaveRunNote(deadPid());
    assert.equal(await main(['stop'], deps), 0);
    assert.deepEqual(runNotes(), []);
  });

  test('run refuses while another run is in progress and posts nothing; --queue lines up', async () => {
    leaveRunNote(process.ppid);
    assert.equal(await main(['run', 'restyle', '--seeds', '1', '--image', deps.source], deps), 1);
    assert.match(said(), /other-work（PID \d+）/);
    assert.ok(said().includes(runNote(process.ppid)));
    assert.deepEqual(fake.posts, []);
    assert.deepEqual(runDirs(), []);
    assert.deepEqual(runNotes(), [path.basename(runNote(process.ppid))]);

    assert.equal(await main(['run', 'plain', '--seeds', '1', '--queue'], deps), 0);
    assert.deepEqual(fake.posts, ['/prompt']);
    assert.deepEqual(runNotes(), [path.basename(runNote(process.ppid))]);
  });

  test('a half-written note still counts as a run in progress', async () => {
    claimServer(OUR_PID);
    leaveRunNote(process.ppid, '{"pid":');
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.equal(await main(['stop', '--force'], deps), 1);
    assert.deepEqual([fake.posts, stopCalls()], [[], []]);
  });

  test('run puts its note down before it looks at the queue and before the first post', async () => {
    const seen = [];
    const look = (step) => () => seen.push([step, JSON.parse(readFileSync(runNote(process.pid), 'utf8'))]);
    fake.onQueue = look('queue');
    fake.onUpload = look('upload');
    fake.onPrompt = look('prompt');
    assert.equal(await main(['run', 'restyle', '--seeds', '1', '--image', deps.source], deps), 0);
    assert.deepEqual(seen.slice(0, 3).map(([step]) => step), ['queue', 'upload', 'prompt']);
    for (const [, content] of seen) {
      assert.equal(content.pid, process.pid);
      assert.equal(content.workflow, 'restyle');
      assert.ok(!Number.isNaN(Date.parse(content.startedAt)));
    }
  });

  test('no note stays after a run that was refused, failed or crashed', async () => {
    fake.queue = { queue_running: [[1, 'other', {}]], queue_pending: [] };
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.deepEqual(runNotes(), []);

    fake.queue = { queue_running: [], queue_pending: [] };
    fake.answer = () => ({ http: 400, body: { error: { message: 'no' } } });
    assert.equal(await main(['run', 'plain', '--seeds', '1'], deps), 1);
    assert.deepEqual(runNotes(), []);

    fake.answer = () => ({});
    deps.runPython = async () => {
      throw new TypeError('a bug');
    };
    await assert.rejects(main(['run', 'plain', '--seeds', '1'], deps), TypeError);
    assert.deepEqual(runNotes(), []);
  });

  test('sheet needs a record', async () => {
    const dir = path.join(deps.runsDir, 'old');
    mkdirSync(dir, { recursive: true });
    assert.equal(await main(['sheet', dir], deps), 1);
    assert.deepEqual(sheets, []);
    writeFileSync(path.join(dir, 'results.jsonl'), '');
    assert.equal(await main(['sheet', dir], deps), 0);
    assert.deepEqual(sheets, [dir]);
  });

  test('wrong usage ends with 2, shows how to use it and sends nothing', async () => {
    for (const argv of [
      [],
      ['paint'],
      ['toString'],
      ['status', 'extra'],
      ['stop', '--seeds', '1'],
      ['run', 'plain'],
      ['run', '--seeds', '1'],
      ['run', 'plain', '--seeds', '3-1'],
      ['run', 'plain', '--seeds', '1', '--denoise', '2'],
      ['run', 'plain', '--seeds', '1', '--url', 'http://127.0.0.1:1'],
      ['run', 'no-such', '--seeds', '1'],
      ['run', 'restyle', '--seeds', '1', '--image', path.join(temp, 'no-such.png')],
      ['run', 'restyle', '--seeds', '1', '--image', path.join(deps.workflowDir, 'plain.api.json')],
      ['run', 'restyle', '--seeds', '1', '--image', deps.source, '--use-input'],
      ['sheet'],
    ]) {
      output.length = 0;
      assert.equal(await main(argv, deps), 2, argv.join(' '));
      assert.match(said(), /使い方:/);
    }
    assert.deepEqual(fake.posts, []);
    assert.deepEqual(comfyCalls, []);
  });
});

// ---- the contact sheet itself ----

const python = (args) => spawnSync('python', args, { encoding: 'utf8', env: { ...process.env, PYTHONUTF8: '1' } });
const canDraw = python(['-c', 'from PIL import ImageFont; ImageFont.truetype("C:/Windows/Fonts/meiryo.ttc", 14)']).status === 0;

test('comfy-sheet.py prefers the cut-out, flattens it on grey and skips failed seeds', { skip: !canDraw && 'needs Pillow and Meiryo' }, () => {
  const dir = path.join(temp, 'sheet');
  mkdirSync(path.join(dir, 'images'), { recursive: true });
  const row = (seed, status, seconds, ...images) => JSON.stringify({ seed, status, seconds, images });
  writeFileSync(
    path.join(dir, 'results.jsonl'),
    [
      row(1, 'success', 12.4, 'a_raw_1.png', 'a_cut_1.png'),
      row(2, 'success', null, 'plain_2.png'),
      row(3, 'error', null, 'a_raw_1.png'),
      row(4, 'success', 1, 'deleted.png'),
    ].join('\n'),
  );
  const draw = [
    'import sys; from PIL import Image',
    'd = sys.argv[1] + "/images/"',
    'Image.new("RGB", (320, 768), (255, 0, 0)).save(d + "a_raw_1.png")',
    'cut = Image.new("RGBA", (320, 768), (0, 0, 0, 0)); cut.paste((0, 0, 255, 255), (0, 0, 320, 384)); cut.save(d + "a_cut_1.png")',
    'Image.new("RGB", (320, 768), (0, 255, 0)).save(d + "plain_2.png")',
  ].join('\n');
  assert.equal(python(['-c', draw, dir]).status, 0);

  const script = fileURLToPath(new URL('../comfy-sheet.py', import.meta.url));
  const made = python([script, dir]);
  assert.equal(made.status, 0, made.stderr);

  const count = [
    'import sys, json; from PIL import Image',
    'im = Image.open(sys.argv[1] + "/sheet.png").convert("RGB")',
    'found = dict((c, n) for n, c in im.getcolors(1 << 24))',
    'print(json.dumps([im.width, im.height, im.getpixel((0, 0)), found.get((255, 0, 0), 0), found.get((0, 0, 255), 0), found.get((0, 255, 0), 0)]))',
  ].join('\n');
  const [width, height, corner, red, blue, green] = JSON.parse(python(['-c', count, dir]).stdout);
  assert.equal(width, 16 + 2 * (320 + 16));
  assert.ok(height > 768 + 226);
  assert.deepEqual(corner, [150, 150, 150]);
  assert.equal(red, 0);
  assert.ok(blue >= 320 * 384);
  assert.ok(green >= 320 * 768);

  writeFileSync(path.join(dir, 'results.jsonl'), row(3, 'error', null));
  assert.equal(python([script, dir]).status, 1);
});
