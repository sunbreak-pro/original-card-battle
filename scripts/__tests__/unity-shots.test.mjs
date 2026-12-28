import { after, describe, test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { SCREENS, parseArgs, realIo, run, snapshot } from '../../unity-port/tools/unity-shots.mjs';

// git runs for real on a throwaway repository, since getting back to the right branch is what is under test. Only the
// Editor (uloop) and unity:sync are faked.

const roots = [];
after(() => roots.forEach((root) => rmSync(root, { recursive: true, force: true, maxRetries: 5 })));

const png = (width, height) => {
  const head = Buffer.alloc(33);
  head.write('\x89PNG\r\n\x1a\n', 0, 'latin1');
  head.write('IHDR', 12, 'latin1');
  head.writeUInt32BE(width, 16);
  head.writeUInt32BE(height, 20);
  return head;
};

function setUp({ editor = {}, io: overrides = {}, onSync, detached = false } = {}) {
  const root = mkdtempSync(join(tmpdir(), 'unity-shots-test-'));
  roots.push(root);
  const project = join(root, 'unity');
  const saveDir = join(root, 'saves', 'trial');
  const out = join(root, 'out');
  mkdirSync(join(project, 'Assets/Scenes'), { recursive: true });
  mkdirSync(join(saveDir, 'old'), { recursive: true });
  writeFileSync(join(project, 'Assets/Scenes/Trial.unity'), 'scene');
  writeFileSync(join(project, 'Assets/Core.cs'), 'old code');
  writeFileSync(join(saveDir, 'save.v1.json'), '{"lives":3}');
  writeFileSync(join(saveDir, 'old/save.json'), '{}');
  const git = (...args) => execFileSync('git', args, { cwd: project, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
  git('init', '--quiet', '--initial-branch', 'feat/pictures');
  for (const [key, value] of [['user.name', 'Test'], ['user.email', 'test@example.invalid'], ['commit.gpgsign', 'false'], ['core.autocrlf', 'false']]) git('config', key, value);
  git('add', '--all');
  git('commit', '--quiet', '--message', 'start');
  if (detached) git('switch', '--quiet', '--detach');

  const unity = { running: true, playing: false, dirty: '', screen: 'title', size: [1920, 1080], width: 1920, height: 1080, fail: () => false, ...editor };
  const calls = [];
  const lines = [];
  const ok = (json) => ({ code: 0, stdout: JSON.stringify(json), stderr: '' });
  const uloop = (args) => {
    const [command] = args;
    const value = (name) => args[args.indexOf(name) + 1];
    if (!unity.running) return { code: 1, stdout: '{"State":"NotRunning","Ready":false}', stderr: '' };
    const code = command === 'execute-dynamic-code' ? value('--code') : '';
    if (unity.fail(command, args)) return { code: 1, stdout: '{"Success":false,"Message":"broken on purpose"}', stderr: '' };
    if (command === 'status') return ok({ State: 'Ready', Ready: true, IsPlaying: unity.playing });
    if (command === 'compile') return ok({ Success: true, ErrorCount: 0 });
    if (command === 'set-game-view-size') {
      if (args.includes('--width')) [unity.width, unity.height] = [Number(value('--width')), Number(value('--height'))];
      return ok({ Success: true, CurrentWidth: unity.width, CurrentHeight: unity.height });
    }
    if (command === 'control-play-mode') {
      unity.playing = value('--action') === 'Play';
      unity.screen = 'title';
      return ok({ IsPlaying: unity.playing });
    }
    if (command === 'simulate-mouse-ui') {
      const y = Number(value('--y'));
      unity.screen = y === 592 ? 'hall' : y === 1026 ? 'departure' : unity.autobattle ? 'explore' : 'battle';
      return ok({ Success: true, HitGameObjectName: 'button' });
    }
    if (command === 'screenshot') {
      const image = join(value('--output-directory'), 'game.png');
      mkdirSync(value('--output-directory'), { recursive: true });
      writeFileSync(image, png(...unity.size));
      return ok({ Screenshots: [{ ImagePath: image }] });
    }
    if (code.includes('GetSceneManagerSetup')) return ok({ Success: true, Result: `${unity.playing ? 'True' : 'False'}\n${unity.dirty}\nAssets/Scenes/Battle.unity|True|True` });
    if (code.includes('boot.autobattle')) {
      unity.autobattle = code.includes('autobattle = true');
      unity.saveFolder = JSON.parse(/saveFolder = (".*?");/.exec(code)[1]);
    }
    if (code.includes('GetField("Plate"')) return ok({ Success: true, Result: 'map' });
    if (code.includes('BattleSceneHandle')) return ok({ Success: true, Result: 'Idle' });
    if (code.includes('ScreenName')) return ok({ Success: true, Result: unity.screen });
    return ok({ Success: true, Result: 'ready' });
  };
  const real = realIo();
  const io = {
    ...real,
    exec: async (command, args, opts) => {
      if (command === 'git') {
        calls.push(`git ${args[0]}`);
        return real.exec(command, args, opts);
      }
      if (command === 'uloop') {
        const play = args[0] === 'control-play-mode' ? ` ${args[2]}` : '';
        calls.push(`uloop ${args[0]}${play}`);
        return uloop(args);
      }
      calls.push('sync');
      writeFileSync(join(project, 'Assets/Core.cs'), 'new code');
      writeFileSync(join(project, 'Assets/New.cs'), 'new file');
      return (onSync ?? (() => ({ code: 0, stdout: '', stderr: '' })))({ project, saveDir });
    },
    sleep: async () => {},
    log: (line) => lines.push(line),
    error: (line) => lines.push(line),
    ...overrides,
  };
  const saveBefore = snapshot(saveDir);
  const where = { branch: git('branch', '--show-current'), commit: git('rev-parse', 'HEAD') };
  return {
    root, project, saveDir, out, unity, calls, lines, git,
    text: () => lines.join('\n'),
    shots: () => (existsSync(out) ? readdirSync(out).sort() : []),
    start: (screens, { flags = [], signal } = {}) => run([...screens, '--out', out, ...flags], { io, signal, project, saveDir, repoRoot: root }),
    assertBack() {
      assert.equal(git('branch', '--show-current'), where.branch);
      assert.equal(git('rev-parse', 'HEAD'), where.commit);
      assert.equal(git('status', '--porcelain'), '');
      assert.deepEqual(snapshot(saveDir), saveBefore);
      assert.deepEqual(readdirSync(join(root, 'saves')), ['trial'], 'no backup is left');
      assert.equal(existsSync(join(project, '.git/unity-shots.lock')), false);
      assert.equal(unity.playing, false);
    },
    assertUntouched() {
      this.assertBack();
      assert.equal(git('branch', '--list', 'preview/*'), '');
      const changing = calls.filter((c) => /^sync|switch|commit|git add|compile|Play|Stop|set-game|screenshot|simulate/.test(c));
      assert.deepEqual(changing, []);
      assert.deepEqual(this.shots(), []);
    },
  };
}

// Each test waits mostly on git processes, so a few run side by side.
describe('unity:shots', { concurrency: 4 }, () => {
  test('the arguments are read in any order and repeats are dropped', () => {
    assert.deepEqual(parseArgs(['--no-sync', 'battle', '--out', 'a b', 'map', 'battle']), {
      screens: ['battle', 'map'], out: 'a b', sync: false, list: false, problems: [],
    });
    assert.equal(parseArgs(['battle', '--out=c']).out, 'c');
    assert.equal(parseArgs(['battle', '--out', '--no-sync']).out, undefined);
    assert.equal(parseArgs(['--fast']).problems.length, 1);
  });

  test('every screen is captured, in the order branch, sync, compile, play, stop, commit, branch', async () => {
    const s = setUp();
    assert.equal(await s.start(Object.keys(SCREENS)), 0, s.text());
    assert.deepEqual(s.shots(), Object.keys(SCREENS).map((n) => `${n}.png`).sort());
    s.assertBack();
    const order = s.calls.filter((c) => /switch|sync|compile|commit|Play|Stop/.test(c));
    assert.deepEqual(order.slice(0, 5), ['git switch', 'sync', 'uloop compile', 'uloop control-play-mode Play', 'uloop control-play-mode Stop']);
    assert.deepEqual(order.slice(-4), ['uloop control-play-mode Stop', 'git commit', 'git switch', 'uloop compile']);
    const preview = s.git('branch', '--list', 'preview/*', '--format=%(refname:short)');
    assert.match(preview, /^preview\/\d{8}-\d{6}$/);
    assert.ok(s.text().includes(preview), 'the preview branch is named in the output');
    assert.equal(s.git('show', `${preview}:Assets/New.cs`), 'new file');
  });

  test('the game writes to a temp folder, not to the save folder', async () => {
    const s = setUp();
    await s.start(['title']);
    assert.ok(s.unity.saveFolder.length > 0);
    assert.ok(!s.unity.saveFolder.startsWith(s.saveDir.replaceAll('\\', '/')));
  });

  test('nothing changes when Unity is closed', async () => {
    const s = setUp({ editor: { running: false } });
    assert.equal(await s.start(['battle']), 2);
    assert.match(s.text(), /NotRunning.*直し方/);
    s.assertUntouched();
  });

  test('nothing changes while Unity is playing, and its Play is not stopped', async () => {
    const s = setUp({ editor: { playing: true } });
    assert.equal(await s.start(['battle']), 2);
    assert.match(s.text(), /Play 中です.*直し方/);
    assert.equal(s.unity.playing, true);
    s.unity.playing = false;
    s.assertUntouched();
  });

  test('nothing changes when the Unity repository has uncommitted changes', async () => {
    const s = setUp();
    writeFileSync(join(s.project, 'Assets/Mine.cs'), 'work in progress');
    assert.equal(await s.start(['battle']), 2);
    assert.match(s.text(), /未コミットの変更.*直し方/);
    assert.equal(readFileSync(join(s.project, 'Assets/Mine.cs'), 'utf8'), 'work in progress');
    rmSync(join(s.project, 'Assets/Mine.cs'));
    s.assertUntouched();
  });

  test('nothing changes when a scene has unsaved edits', async () => {
    const s = setUp({ editor: { dirty: 'Assets/Scenes/Battle.unity' } });
    assert.equal(await s.start(['battle']), 2);
    assert.match(s.text(), /保存していないシーン.*Battle\.unity/);
    s.assertUntouched();
  });

  test('nothing changes for an unknown screen or an --out inside the Unity repository or the save folder', async () => {
    const s = setUp();
    assert.equal(await s.start(['batle']), 2);
    assert.match(s.text(), /batle.*battle/);
    s.out = join(s.project, 'Shots');
    assert.equal(await run(['battle', '--out', s.out], { io: { ...realIo(), exec: async () => ({ code: 1, stdout: '', stderr: '' }), error: (l) => s.lines.push(l) }, project: s.project, saveDir: s.saveDir }), 2);
    assert.match(s.text(), /Unity のリポジトリの中/);
    assert.equal(await run(['battle', '--out', join(s.saveDir, 'x')], { io: { ...realIo(), exec: async () => ({ code: 1, stdout: '', stderr: '' }), error: (l) => s.lines.push(l) }, project: s.project, saveDir: s.saveDir }), 2);
    assert.match(s.text(), /保存フォルダの中/);
    s.assertUntouched();
  });

  test('a second run does not start while one is under way, nor over one that died', async () => {
    const s = setUp({ io: { isAlive: (pid) => pid === 111 } });
    const lock = join(s.project, '.git/unity-shots.lock');
    for (const [pid, expected] of [[111, /ほかの撮影が動いています/], [222, /途中で止まり.*feat\/pictures/]]) {
      writeFileSync(lock, JSON.stringify({ pid, started: '20261228-120000', from: 'feat/pictures', backup: 'x' }));
      assert.equal(await s.start(['battle']), 2);
      assert.match(s.text(), expected);
      assert.ok(existsSync(lock), 'the lock of the other run stays');
    }
    rmSync(lock);
    s.assertUntouched();
  });

  test('one screen that fails does not stop the next one', async () => {
    const s = setUp({ editor: { fail: (command, args) => command === 'simulate-mouse-ui' && args.includes('1026') } });
    assert.equal(await s.start(['depart', 'battle']), 1);
    assert.deepEqual(s.shots(), ['battle.png']);
    assert.match(s.text(), /✗ 撮れませんでした\s+depart.*broken on purpose/);
    assert.match(s.text(), /✓ 撮れました\s+battle/);
    s.assertBack();
  });

  test('a capture of another size counts as missing', async () => {
    const s = setUp({ editor: { size: [1280, 720] } });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /1280×720/);
    assert.deepEqual(s.shots(), []);
    s.assertBack();
  });

  for (const [name, options] of [
    ['the sync fails halfway', { onSync: () => ({ code: 1, stdout: '', stderr: 'no kit' }) }],
    ['the compile fails', { editor: { fail: (command) => command === 'compile' } }],
    ['the sync throws', { onSync: () => { throw new Error('lost'); } }],
  ]) {
    test(`the restore runs when ${name}`, async () => {
      const s = setUp(options);
      assert.equal(await s.start(['title']), 1);
      assert.match(s.text(), /途中で止まりました/);
      assert.ok(!s.calls.includes('uloop control-play-mode Play'));
      s.assertBack();
    });
  }

  test('Ctrl+C in Play stops, restores, and exits with 1', async () => {
    const stop = new AbortController();
    const s = setUp({ editor: { fail: (command) => { if (command === 'simulate-mouse-ui') stop.abort(); return false; } } });
    assert.equal(await s.start(['battle', 'title'], { signal: stop.signal }), 1);
    assert.deepEqual(s.shots(), []);
    assert.match(s.text(), /途中で止められました/);
    s.assertBack();
  });

  test('Unity closing halfway still puts the branch and the save folder back', async () => {
    const s = setUp({ editor: { fail(command) { if (command === 'screenshot') this.running = false; return !this.running; } } });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /Play を止められません/);
    s.unity.playing = false;
    s.assertBack();
  });

  test('a save folder that changed during the run is put back from the copy', async () => {
    const s = setUp({
      onSync: ({ saveDir }) => {
        writeFileSync(join(saveDir, 'save.v1.json'), 'overwritten');
        writeFileSync(join(saveDir, 'departure-draft.v1.json'), 'new');
        rmSync(join(saveDir, 'old'), { recursive: true });
        return { code: 0, stdout: '', stderr: '' };
      },
    });
    assert.equal(await s.start(['title']), 0, s.text());
    s.assertBack();
  });

  test('a save folder that does not match exits with 1, keeps the copy, and says how to put it back', async () => {
    const s = setUp({
      io: { restoreFolder: () => {} },
      onSync: ({ saveDir }) => {
        writeFileSync(join(saveDir, 'save.v1.json'), 'overwritten');
        return { code: 0, stdout: '', stderr: '' };
      },
    });
    assert.equal(await s.start(['title']), 1);
    const copy = readdirSync(join(s.root, 'saves')).find((n) => n !== 'trial');
    assert.equal(readFileSync(join(s.root, 'saves', copy, 'save.v1.json'), 'utf8'), '{"lives":3}');
    assert.match(s.text(), /保存フォルダを戻せません/);
    assert.ok(s.text().includes(copy));
  });

  test('a branch that cannot be left exits with 1 and prints the commands', async () => {
    const s = setUp();
    const hooks = join(s.project, '.git/hooks');
    mkdirSync(hooks, { recursive: true });
    writeFileSync(join(hooks, 'pre-commit'), '#!/bin/sh\nexit 1\n', { mode: 0o755 });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /手で戻すには: git -C ".*" switch feat\/pictures/);
    assert.equal(readFileSync(join(s.project, 'Assets/New.cs'), 'utf8'), 'new file', 'the synced files are not thrown away');
  });

  test('a detached HEAD is put back on its commit', async () => {
    const s = setUp({ detached: true });
    assert.equal(await s.start(['title']), 0, s.text());
    s.assertBack();
  });

  test('--no-sync touches neither the branch nor the sync', async () => {
    const s = setUp({ editor: { width: 1280, height: 720 } });
    assert.equal(await s.start(['title'], { flags: ['--no-sync'] }), 0, s.text());
    assert.ok(!s.calls.some((c) => /switch|commit|sync/.test(c)));
    assert.equal(s.git('branch', '--list', 'preview/*'), '');
    assert.deepEqual([s.unity.width, s.unity.height], [1280, 720], 'the Game view gets its size back');
    s.assertBack();
  });
});
