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

const TRIAL = 'Assets/Scenes/Trial.unity';
const DISK = { saveFolder: 'trial', autobattle: false }; // what Trial.unity holds on disk

/**
 * editor.at(event, unity) runs just before an Editor command: 'compile', 'prepare', 'Play', 'Stop', 'reopen',
 * 'screenshot' and so on. It is where a test lets somebody else use the Editor, the game or the repository.
 */
function setUp({ editor = {}, io: overrides = {}, onSync, detached = false, saved = true } = {}) {
  const root = mkdtempSync(join(tmpdir(), 'unity-shots-test-'));
  roots.push(root);
  const project = join(root, 'unity');
  const saveDir = join(root, 'saves', 'trial');
  const out = join(root, 'out');
  mkdirSync(join(project, 'Assets/Scenes'), { recursive: true });
  mkdirSync(join(root, 'saves'), { recursive: true });
  writeFileSync(join(project, 'Assets/Scenes/Trial.unity'), 'scene');
  writeFileSync(join(project, 'Assets/Core.cs'), 'old code');
  if (saved) {
    mkdirSync(join(saveDir, 'old'), { recursive: true });
    writeFileSync(join(saveDir, 'save.v1.json'), '{"lives":3}');
    writeFileSync(join(saveDir, 'old/save.json'), '{}');
  }
  const git = (...args) => execFileSync('git', args, { cwd: project, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
  git('init', '--quiet', '--initial-branch', 'feat/pictures');
  for (const [key, value] of [['user.name', 'Test'], ['user.email', 'test@example.invalid'], ['commit.gpgsign', 'false'], ['core.autocrlf', 'false']]) git('config', key, value);
  git('add', '--all');
  git('commit', '--quiet', '--message', 'start');
  if (detached) git('switch', '--quiet', '--detach');

  const unity = {
    running: true, playing: false, dirty: '', screen: 'title', size: [1920, 1080], width: 1920, height: 1080, fail: () => false, at: () => {},
    open: ['Assets/Scenes/Battle.unity'], boot: null, owner: null, marker: null, folders: [], harm: [],
    /** Somebody presses Play: the marker of this script's Play is gone with that Play. */
    playedByOthers() { Object.assign(this, { playing: true, owner: 'other', marker: null }); },
    ...editor,
  };
  const opened = [...unity.open];
  const calls = [];
  const lines = [];
  const ok = (json) => ({ code: 0, stdout: JSON.stringify(json), stderr: '' });
  // Goes through the snippet in its own order, so a check that comes after the opening, or not at all, loses the edits.
  const scenes = (code) => {
    const steps = code.matchAll(/isPlayingOrWillChangePlaymode\) (throw)|unsaved\.Count > 0\) (throw)|\.(OpenScene|NewScene|RestoreSceneManagerSetup)\(|boot\.(saveFolder|autobattle) = (.+?);/g);
    let before = '';
    for (const [, ifPlaying, ifUnsaved, open, field, literal] of steps) {
      if ((ifPlaying && unity.playing) || (ifUnsaved && unity.dirty)) return { code: 1, stdout: JSON.stringify({ Success: false, ErrorMessage: `refused: ${unity.dirty}` }), stderr: '' };
      if (open) {
        if (unity.dirty) unity.harm.push(`unsaved edits were dropped by ${open}`);
        if (unity.playing) unity.harm.push('a scene was opened in Play');
        const paths = open === 'OpenScene' ? [TRIAL] : open === 'NewScene' ? [] : [...code.matchAll(/path = "(.*?)"/g)].map(([, path]) => path);
        // Unity may keep a scene that is open already as it is, with the values nobody saved
        if (open === 'RestoreSceneManagerSetup' && unity.open.includes(TRIAL)) unity.harm.push('Trial.unity was not read from disk again');
        unity.open = paths;
        unity.boot = paths.includes(TRIAL) ? { ...DISK } : null;
        before = `${unity.boot?.saveFolder}\n${unity.boot?.autobattle ? 'True' : 'False'}`;
      }
      if (field && unity.boot) unity.boot[field] = JSON.parse(literal);
    }
    return ok({ Success: true, Result: before });
  };
  const uloop = (args) => {
    const [command] = args;
    const value = (name) => args[args.indexOf(name) + 1];
    if (!unity.running) return { code: 1, stdout: '{"State":"NotRunning","Ready":false}', stderr: '' };
    const code = command === 'execute-dynamic-code' ? value('--code') : '';
    const event = command === 'control-play-mode' ? value('--action')
      : code.includes('EditorSceneManager.OpenScene(') ? 'prepare' : code.includes('NewSceneSetup.EmptyScene') || code.includes('RestoreSceneManagerSetup') ? 'reopen' : command;
    unity.at(event, unity);
    if (unity.fail(command, args)) return { code: 1, stdout: '{"Success":false,"Message":"broken on purpose"}', stderr: '' };
    if (command === 'status') return ok({ State: 'Ready', Ready: true, IsPlaying: unity.playing });
    if (command === 'compile') {
      if (unity.playing && unity.owner === 'other') unity.harm.push('a compile ended a Play of somebody else');
      if (existsSync(join(project, 'Assets/New.cs'))) writeFileSync(join(project, 'Assets/New.cs.meta'), 'guid');
      else rmSync(join(project, 'Assets/New.cs.meta'), { force: true });
    }
    if (command === 'compile') return ok({ Success: true, ErrorCount: 0 });
    if (command === 'set-game-view-size') {
      if (args.includes('--width')) [unity.width, unity.height] = [Number(value('--width')), Number(value('--height'))];
      return ok({ Success: true, CurrentWidth: unity.width, CurrentHeight: unity.height });
    }
    if (command === 'control-play-mode') {
      const play = event === 'Play';
      const changed = play !== unity.playing;
      if (play && changed) {
        if (unity.reloadsOnPlay) unity.boot = { ...DISK };
        Object.assign(unity, { owner: 'tool', marker: null, screen: 'title' });
        unity.folders.push(unity.boot.saveFolder);
      }
      if (!play && unity.owner === 'other' && unity.playing) unity.harm.push('a Play of somebody else was stopped');
      if (!play) unity.owner = null;
      unity.playing = play;
      return ok({ IsPlaying: play, Changed: changed });
    }
    if (command === 'simulate-mouse-ui') {
      const y = Number(value('--y'));
      if (unity.owner === 'other') unity.harm.push('a click landed in a game of somebody else');
      unity.screen = y === 592 ? 'hall' : y === 1026 ? 'departure' : unity.boot.autobattle ? 'explore' : 'battle';
      return ok({ Success: true, HitGameObjectName: 'button' });
    }
    if (command === 'screenshot') {
      const image = join(value('--output-directory'), 'game.png');
      mkdirSync(value('--output-directory'), { recursive: true });
      writeFileSync(image, png(...unity.size));
      return ok({ Screenshots: [{ ImagePath: image }] });
    }
    if (code.includes('GetSceneManagerSetup()')) return ok({ Success: true, Result: `${unity.playing ? 'True' : 'False'}\n${unity.dirty}\n${unity.open.map((path) => `${path}|True|True`).join(';')}` });
    if (event === 'prepare' || event === 'reopen') return scenes(code);
    if (code.includes('new UnityEngine.GameObject(')) {
      unity.marker = /GameObject\.Find\((".*?")\)/.exec(code)[1];
      const { saveFolder } = unity.boot;
      return ok({ Success: true, Result: `${saveFolder}\n${saveFolder === 'trial' ? saveDir.replaceAll('\\', '/') : saveFolder}` });
    }
    if (code.includes('return "stopped"')) {
      const mine = unity.marker !== null && code.includes(unity.marker);
      return ok({ Success: true, Result: !unity.playing ? 'stopped' : mine ? 'ours' : 'other' });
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
      assert.equal(command, process.execPath);
      assert.deepEqual(args, ['unity-port/tools/sync-unity-project.mjs', project, '--prune']);
      assert.equal(opts.cwd, root);
      writeFileSync(join(project, 'Assets/Core.cs'), 'new code');
      writeFileSync(join(project, 'Assets/New.cs'), 'new file');
      const stdout = '  update  Assets/Core.cs\n  add     Assets/New.cs\n\n2 file(s) synced.\n';
      return { code: 0, stdout, stderr: '', ...onSync?.({ project, saveDir }) };
    },
    sleep: async () => {},
    makeTemp: () => mkdtempSync(join(root, 'unity-shots-')),
    log: (line) => lines.push(line),
    error: (line) => lines.push(line),
    ...overrides,
  };
  const saveBefore = snapshot(saveDir);
  const where = { branch: git('branch', '--show-current'), commit: git('rev-parse', 'HEAD') };
  return {
    root, project, saveDir, out, unity, calls, lines, git, lock: join(project, '.git/unity-shots.lock'),
    preview: () => git('branch', '--list', 'preview/*', '--format=%(refname:short)'),
    copy: () => readdirSync(join(root, 'saves')).find((name) => name !== 'trial'),
    /** Runs the git commands the output tells a person to run. */
    followAdvice: () => lines.flatMap((line) => /^ {2}直し方: git -C ".*?" ([^（]+)(?:（.*）)?$/.exec(line)?.[1] ?? []).map((list) => git(...list.split(' '))),
    assertNotBack() {
      assert.doesNotMatch(lines.join('\n'), /始める前と同じ/);
      assert.ok(existsSync(join(project, '.git/unity-shots.lock')), 'the lock stays until somebody has looked');
      assert.deepEqual(unity.harm, []);
    },
    text: () => lines.join('\n'),
    shots: () => (existsSync(out) ? readdirSync(out).sort() : []),
    start: (screens, { flags = [], signal } = {}) => run([...screens, '--out', out, ...flags], { io, signal, project, saveDir, repoRoot: root }),
    assertBack() {
      assert.equal(git('branch', '--show-current'), where.branch);
      assert.equal(git('rev-parse', 'HEAD'), where.commit);
      assert.equal(git('status', '--porcelain'), '');
      assert.deepEqual(snapshot(saveDir), saveBefore);
      assert.deepEqual(readdirSync(join(root, 'saves')), saved ? ['trial'] : [], 'no backup is left');
      assert.deepEqual(unity.open, opened, 'the scenes that were open are open again');
      if (unity.boot) assert.deepEqual(unity.boot, DISK, 'no temp folder stays in the open scene');
      assert.deepEqual(unity.harm, []);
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

  test('every screen is captured, in the order branch, sync, compile, commit, play, stop, branch', async () => {
    const s = setUp();
    assert.equal(await s.start(Object.keys(SCREENS)), 0, s.text());
    assert.deepEqual(s.shots(), Object.keys(SCREENS).map((n) => `${n}.png`).sort());
    s.assertBack();
    const order = s.calls.filter((c) => /switch|sync|compile|commit|Play|Stop/.test(c));
    assert.deepEqual(order.slice(0, 6), ['git switch', 'sync', 'uloop compile', 'git commit', 'uloop control-play-mode Play', 'uloop control-play-mode Stop']);
    assert.deepEqual(order.slice(-3), ['uloop control-play-mode Stop', 'git switch', 'uloop compile']);
    assert.match(s.text(), /始める前と同じ/);
    const preview = s.preview();
    assert.match(preview, /^preview\/\d{8}-\d{6}$/);
    assert.ok(s.text().includes(preview), 'the preview branch is named in the output');
    assert.equal(s.git('show', `${preview}:Assets/New.cs`), 'new file');
    assert.equal(s.git('show', `${preview}:Assets/New.cs.meta`), 'guid');
  });

  test('the game writes to a temp folder, not to the save folder', async () => {
    const s = setUp();
    await s.start(['title']);
    assert.equal(s.unity.folders.length, 1);
    assert.match(s.unity.folders[0], /unity-shots-.*\/save-title$/);
    assert.equal(existsSync(join(s.unity.folders[0], '..')), false, 'the temp folder is gone');
  });

  test('a Play that would write to the save folder is stopped at once and ends the run', async () => {
    const s = setUp({ editor: { reloadsOnPlay: true } });
    assert.equal(await s.start(['title', 'battle']), 1);
    assert.match(s.text(), /保存先が一時フォルダになっていない/);
    assert.equal(s.calls.filter((c) => c.endsWith(' Play')).length, 1, 'the next screen is not tried');
    assert.ok(!s.calls.some((c) => /simulate|screenshot/.test(c)));
    s.assertBack();
  });

  test('Trial.unity that was open does not keep the temp folder', async () => {
    const s = setUp({ editor: { open: [TRIAL] } });
    assert.equal(await s.start(['title', 'map']), 0, s.text());
    s.assertBack();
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
    for (const [pid, expected] of [[111, /ほかの撮影が動いています/], [222, /戻しきれていません.*feat\/pictures.*比べてから/]]) {
      writeFileSync(lock, JSON.stringify({ pid, started: '20261228-120000', from: 'feat/pictures', backup: 'x' }));
      assert.equal(await s.start(['battle']), 2);
      assert.match(s.text(), expected);
      assert.ok(existsSync(lock), 'the lock of the other run stays');
    }
    rmSync(lock);
    s.assertUntouched();
  });

  test('nothing changes when the Unity repository is still on a preview branch', async () => {
    const s = setUp();
    s.git('switch', '--quiet', '--create', 'preview/20261228-120000');
    assert.equal(await s.start(['battle']), 2);
    assert.match(s.text(), /確認用のブランチ preview\/20261228-120000 のまま.*直し方/);
    s.git('switch', '--quiet', 'feat/pictures');
    s.git('branch', '--delete', 'preview/20261228-120000');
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

  test('an older picture is told apart from one of this run', async () => {
    const s = setUp({ editor: { fail: (command, args) => command === 'simulate-mouse-ui' && args.includes('1026') } });
    mkdirSync(s.out);
    writeFileSync(join(s.out, 'depart.png'), 'older');
    writeFileSync(join(s.out, 'title.png'), 'older');
    assert.equal(await s.start(['depart', 'title', 'base']), 1);
    assert.match(s.text(), /✗ 撮れませんでした\s+depart.*depart\.png は前からある絵で、今回のものではありません/);
    assert.equal(readFileSync(join(s.out, 'depart.png'), 'utf8'), 'older', 'it is not deleted');
    assert.match(s.text(), /✓ 撮れました\s+title.*前からあった絵を置き換えました/);
    assert.doesNotMatch(s.lines.find((line) => /撮れました\s+base/.test(line)), /前から/);
  });

  test('a capture of another size counts as missing', async () => {
    const s = setUp({ editor: { size: [1280, 720] } });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /1280×720/);
    assert.deepEqual(s.shots(), []);
    s.assertBack();
  });

  for (const [name, options] of [
    ['the sync fails halfway', { onSync: () => ({ code: 1, stderr: 'no kit' }) }],
    ['the first compile fails', { editor: { compiles: 0, fail(command) { return command === 'compile' && (this.compiles += 1) === 1; } } }],
  ]) {
    test(`the restore runs when ${name}`, async () => {
      const s = setUp(options);
      assert.equal(await s.start(['title']), 1);
      assert.match(s.text(), /途中で止まりました/);
      assert.ok(!s.calls.includes('uloop control-play-mode Play'));
      s.assertBack();
    });
  }

  test('a compile that fails on the original branch is not a success', async () => {
    const s = setUp({ editor: { compiles: 0, fail(command) { return command === 'compile' && (this.compiles += 1) === 2; } } });
    assert.equal(await s.start(['title']), 1);
    assert.deepEqual(s.shots(), ['title.png']);
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.match(s.text(), /コンパイルできていません.*broken on purpose/);
    s.assertNotBack();
  });

  test('a Play somebody else started just before the last compile goes on, and is not a success', async () => {
    let reopened = false;
    const s = setUp({ editor: { at(event, unity) { if (event === 'reopen') reopened = true; else if (reopened && event === 'status') unity.playedByOthers(); } } });
    assert.equal(await s.start(['title']), 1);
    assert.equal(s.unity.playing, true);
    assert.match(s.text(), /コンパイルできていません.*始めていない Play/);
    s.assertNotBack();
  });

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
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.equal(s.git('status', '--porcelain'), '');
    assert.equal(readFileSync(join(s.saveDir, 'save.v1.json'), 'utf8'), '{"lives":3}');
    s.assertNotBack();
  });

  test('a save folder that changed during the run is left as it is, next to the copy of before', async () => {
    const s = setUp({
      editor: {
        at(event) {
          if (event !== 'screenshot') return;
          writeFileSync(join(s.saveDir, 'save.v1.json'), '{"lives":4}');
          writeFileSync(join(s.saveDir, 'departure-draft.v1.json'), 'new');
          rmSync(join(s.saveDir, 'old'), { recursive: true });
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.equal(readFileSync(join(s.saveDir, 'save.v1.json'), 'utf8'), '{"lives":4}');
    assert.deepEqual(readdirSync(s.saveDir).sort(), ['departure-draft.v1.json', 'save.v1.json']);
    assert.equal(readFileSync(join(s.root, 'saves', s.copy(), 'save.v1.json'), 'utf8'), '{"lives":3}');
    assert.match(s.text(), /撮影中に変わりました.*departure-draft\.v1\.json、old、old\/save\.json、save\.v1\.json/);
    assert.match(s.text(), /直し方: .*比べてから/);
    assert.ok(s.text().includes(s.copy()));
    s.assertNotBack();
    s.lines.length = 0;
    assert.equal(await s.start(['title']), 2, 'the next run waits for somebody to look');
    assert.match(s.text(), /戻しきれていません.*保存フォルダ.*比べてから/);
  });

  test('a save folder that was not there stays away', async () => {
    const s = setUp({ saved: false });
    assert.equal(await s.start(['title']), 0, s.text());
    assert.equal(existsSync(s.saveDir), false);
    s.assertBack();
  });

  test('a save folder that appeared during the run is not deleted', async () => {
    const s = setUp({
      saved: false,
      editor: {
        at(event) {
          if (event !== 'screenshot') return;
          mkdirSync(s.saveDir, { recursive: true });
          writeFileSync(join(s.saveDir, 'save.v1.json'), 'first game');
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.equal(readFileSync(join(s.saveDir, 'save.v1.json'), 'utf8'), 'first game');
    assert.match(s.text(), /フォルダがありませんでした/);
    s.assertNotBack();
  });

  test('edits made in the Editor before the next screen are kept, and end the run', async () => {
    const s = setUp({ editor: { at(event, unity) { if (event === 'Stop') unity.dirty = 'Assets/Scenes/Trial.unity'; } } });
    assert.equal(await s.start(['title', 'battle']), 1);
    assert.deepEqual(s.shots(), ['title.png']);
    assert.match(s.text(), /途中で止まりました.*Trial\.unity/);
    assert.match(s.text(), /開き直していません.*Trial\.unity/);
    assert.equal(s.unity.dirty, 'Assets/Scenes/Trial.unity');
    assert.deepEqual(s.unity.boot, DISK, 'saving the scene now would not write the temp folder into it');
    s.assertNotBack();
  });

  test('edits made in the Editor just before the restore are kept', async () => {
    const s = setUp({ editor: { at(event, unity) { if (event === 'reopen') unity.dirty = 'Assets/Prefabs/Card.prefab'; } } });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /開き直していません.*Card\.prefab/);
    s.assertNotBack();
  });

  for (const [name, when, played] of [
    ['just before this script presses Play', 'Play', []],
    ['in place of this script\'s Play', 'screenshot', ['title.png']],
  ]) {
    test(`a Play somebody else started ${name} goes on`, async () => {
      let done = false;
      const s = setUp({
        editor: {
          at(event, unity) {
            if (event !== when || done) return;
            done = true;
            unity.playedByOthers();
          },
        },
      });
      assert.equal(await s.start(['title', 'battle']), 1);
      assert.deepEqual(s.shots(), played);
      assert.equal(s.unity.playing, true);
      assert.match(s.text(), /始めていない Play が動いています。止めずに/);
      // that game was opened on this run's save folder
      const folder = /ここにあります: (.+)$/m.exec(s.text())?.[1];
      assert.ok(folder && existsSync(folder), 'what was played there is kept');
      s.assertNotBack();
    });
  }

  test('a Play somebody else started during the sync is not ended by a compile', async () => {
    const s = setUp({ onSync: () => { s.unity.playedByOthers(); } });
    assert.equal(await s.start(['title']), 1);
    assert.ok(!s.calls.includes('uloop compile'));
    assert.equal(s.unity.playing, true);
    assert.equal(s.git('branch', '--show-current'), s.preview(), 'the code under that game does not change');
    const advice = s.lines.findIndex((line) => /直し方: git -C ".*" switch/.test(line));
    assert.match(s.lines[advice - 1], /Play を止めてから、次のコマンド/);
    assert.equal(s.git('status', '--porcelain'), '');
    s.assertNotBack();
    s.followAdvice();
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
  });

  test('no click lands in a game somebody else started', async () => {
    const s = setUp({ editor: { at(event, unity) { if (event === 'focus-window' && unity.owner === 'tool') unity.playedByOthers(); } } });
    assert.equal(await s.start(['battle']), 1);
    assert.ok(!s.calls.includes('uloop simulate-mouse-ui'));
    assert.equal(s.unity.playing, true);
    s.assertNotBack();
  });

  test('files somebody saved during the run go back with the original branch, not onto the preview', async () => {
    const s = setUp({
      onSync: ({ project }) => writeFileSync(join(project, 'Assets/絵 1.asset'), 'saved early') ?? {},
      editor: { at(event) { if (event === 'screenshot') writeFileSync(join(s.project, TRIAL), 'saved late'); } },
    });
    assert.equal(await s.start(['title']), 1);
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.equal(readFileSync(join(s.project, 'Assets/絵 1.asset'), 'utf8'), 'saved early');
    assert.equal(readFileSync(join(s.project, TRIAL), 'utf8'), 'saved late');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
    assert.deepEqual(s.git('diff', '--name-only', 'feat/pictures', s.preview()).split('\n'), ['Assets/Core.cs', 'Assets/New.cs', 'Assets/New.cs.meta']);
    assert.match(s.text(), /作っていない変更.*2 件.*Trial\.unity、Assets\/絵 1\.asset/);
    assert.match(s.text(), /feat\/pictures の作業ツリーに残しています/);
    s.assertNotBack();
  });

  for (const [name, args] of [['another branch', ['--create', 'feat/other']], ['the original branch', ['feat/pictures']]]) {
    test(`the synced code does not reach the original branch when somebody switches to ${name} before it is committed`, async () => {
      const s = setUp({
        editor: {
          at(event) {
            if (event !== 'compile' || !s.git('branch', '--show-current').startsWith('preview/')) return;
            writeFileSync(join(s.project, 'Assets/Mine.cs'), 'mine');
            s.git('switch', '--quiet', ...args);
          },
        },
      });
      const start = s.git('rev-parse', 'HEAD');
      assert.equal(await s.start(['title']), 1);
      assert.match(s.text(), /途中で止まりました.*へ変わりました/);
      assert.equal(s.git('branch', '--show-current'), args.at(-1));
      assert.equal(s.git('rev-parse', 'HEAD'), start, 'nothing is committed there');
      assert.match(s.text(), /写したコードが、commit されないまま feat\/(other|pictures)/);
      assert.match(s.text(), /作っていない変更.*1 件.*: Assets\/Mine\.cs/);
      s.assertNotBack();
      s.followAdvice();
      assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
      assert.equal(s.git('status', '--porcelain'), '');
      assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
      assert.equal(existsSync(join(s.project, 'Assets/New.cs')), false);
      assert.equal(s.git('show', 'stash@{0}^3:Assets/Mine.cs'), 'mine', 'the work of somebody else is in the stash, as the output says');
      assert.match(s.text(), /人の変更も、この中にあります/);
    });
  }

  test('an edit to a synced file made before the first commit is not taken for the synced code', async () => {
    const s = setUp({
      editor: {
        at(event) {
          if (event !== 'compile' || s.done) return;
          s.done = true;
          writeFileSync(join(s.project, 'Assets/Core.cs'), 'edited by hand');
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.deepEqual(s.git('diff', '--name-only', 'feat/pictures', s.preview()).split('\n'), ['Assets/New.cs', 'Assets/New.cs.meta']);
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'edited by hand');
    assert.match(s.text(), /作っていない変更.*1 件.*Assets\/Core\.cs/);
    assert.match(s.text(), /Assets\/Core\.cs は写し先と同じファイル/);
    s.assertNotBack();
  });

  test('a .meta stays with the person who edited it or its file', async () => {
    const s = setUp({
      editor: {
        at(event) {
          if (event !== 'compile' || s.done) return;
          s.done = true;
          writeFileSync(join(s.project, 'Assets/New.cs'), 'edited by hand');
          writeFileSync(join(s.project, 'Assets/Core.cs.meta'), 'import settings');
        },
      },
    });
    writeFileSync(join(s.project, 'Assets/Core.cs.meta'), 'guid');
    s.git('add', '--all');
    s.git('commit', '--quiet', '--message', 'meta');
    assert.equal(await s.start(['title']), 1);
    assert.deepEqual(s.git('diff', '--name-only', 'feat/pictures', s.preview()).split('\n'), ['Assets/Core.cs']);
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs.meta'), 'utf8'), 'import settings');
    assert.equal(readFileSync(join(s.project, 'Assets/New.cs'), 'utf8'), 'edited by hand');
    s.assertNotBack();
  });

  test('an edit to a synced file is not lost when it keeps the branch from switching', async () => {
    const s = setUp({ editor: { at(event) { if (event === 'screenshot') writeFileSync(join(s.project, 'Assets/Core.cs'), 'edited by hand'); } } });
    assert.equal(await s.start(['title']), 1);
    assert.equal(s.git('branch', '--show-current'), s.preview());
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'edited by hand');
    assert.match(s.text(), /作っていない変更.*Assets\/Core\.cs/);
    assert.match(s.text(), /直し方: git -C ".*" switch feat\/pictures/);
    assert.match(s.text(), /stash pop（衝突したら、退避した中身は stash に残っています）/);
    s.assertNotBack();
    assert.throws(() => s.followAdvice(), 'the pop meets the older code');
    assert.equal(s.git('show', 'stash@{0}:Assets/Core.cs'), 'edited by hand', 'and the stash keeps the edit, as the output says');
  });

  test('a commit somebody made on the preview branch is named, and the printed command brings it back', async () => {
    const s = setUp({
      editor: {
        at(event) {
          if (event !== 'screenshot') return;
          writeFileSync(join(s.project, 'Assets/Mine.cs'), 'mine');
          s.git('add', 'Assets/Mine.cs');
          s.git('commit', '--quiet', '--message', 'mine');
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.match(s.text(), /作っていない commit/);
    s.assertNotBack();
    s.followAdvice();
    assert.equal(readFileSync(join(s.project, 'Assets/Mine.cs'), 'utf8'), 'mine');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
  });

  for (const [name, when] of [['before the first commit of this script', 'compile'], ['later', 'screenshot']]) {
    test(`a commit that holds synced files, made ${name}, is only shown`, async () => {
      const s = setUp({
        editor: {
          at(event) {
            if (event !== when || s.done) return;
            s.done = true;
            writeFileSync(join(s.project, 'Assets/Mine.cs'), 'mine');
            if (when === 'screenshot') writeFileSync(join(s.project, 'Assets/Core.cs'), 'edited by hand');
            s.git('add', '--all');
            s.git('commit', '--quiet', '--message', 'mine');
          },
        },
      });
      assert.equal(await s.start(['title']), 1);
      assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
      assert.match(s.text(), /作っていない commit.*写したコードと同じファイル/);
      assert.match(s.text(), /直し方: git -C ".*" log --stat /);
      assert.doesNotMatch(s.text(), /cherry-pick/);
      s.assertNotBack();
      s.followAdvice();
      assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
    });
  }

  test('a commit made on the preview branch before the first commit of this script is not missed', async () => {
    const s = setUp({
      editor: {
        at(event) {
          if (event !== 'compile' || s.done) return;
          s.done = true;
          writeFileSync(join(s.project, 'Assets/Mine.cs'), 'mine');
          s.git('add', 'Assets/Mine.cs');
          s.git('commit', '--quiet', '--message', 'mine');
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.match(s.text(), /作っていない commit/);
    s.assertNotBack();
    s.followAdvice();
    assert.equal(readFileSync(join(s.project, 'Assets/Mine.cs'), 'utf8'), 'mine');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
  });

  test('the printed commands work in their order when a commit waits on the preview branch', async () => {
    const s = setUp({
      editor: {
        at(event, unity) {
          if (event !== 'screenshot') return;
          writeFileSync(join(s.project, 'Assets/Mine.cs'), 'mine');
          s.git('add', 'Assets/Mine.cs');
          s.git('commit', '--quiet', '--message', 'mine');
          unity.playedByOthers(); // so the branch stays, and the switch is left to the person
        },
      },
    });
    assert.equal(await s.start(['title']), 1);
    assert.equal(s.git('branch', '--show-current'), s.preview());
    s.assertNotBack();
    s.followAdvice();
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.equal(readFileSync(join(s.project, 'Assets/Mine.cs'), 'utf8'), 'mine');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
  });

  test('a branch that cannot be left exits with 1 and prints the commands', async () => {
    const s = setUp();
    const hooks = join(s.project, '.git/hooks');
    mkdirSync(hooks, { recursive: true });
    writeFileSync(join(hooks, 'pre-commit'), '#!/bin/sh\nexit 1\n', { mode: 0o755 });
    assert.equal(await s.start(['title']), 1);
    assert.equal(readFileSync(join(s.project, 'Assets/New.cs'), 'utf8'), 'new file', 'the synced files are not thrown away');
    s.assertNotBack();
    s.followAdvice();
    assert.equal(s.git('branch', '--show-current'), 'feat/pictures');
    assert.equal(s.git('status', '--porcelain'), '');
    assert.equal(readFileSync(join(s.project, 'Assets/Core.cs'), 'utf8'), 'old code');
  });

  test('a detached HEAD is put back on its commit', async () => {
    const s = setUp({ detached: true });
    assert.equal(await s.start(['title']), 0, s.text());
    s.assertBack();
  });

  for (const [name, when, nth] of [['between two screens', 'Stop', 1], ['while a screen is captured', 'screenshot', 2]]) {
    for (const flags of [[], ['--no-sync']]) {
      test(`a branch somebody switched ${name} ends the run${flags.length ? ' (--no-sync)' : ''}`, async () => {
        let seen = 0;
        const s = setUp({
          editor: {
            at(event) {
              if (event !== when || (seen += 1) !== nth) return;
              s.git('switch', '--quiet', '--create', 'feat/other');
            },
          },
        });
        assert.equal(await s.start(['title', 'battle'], { flags }), 1);
        assert.deepEqual(s.shots(), ['title.png'], 'the picture of the other branch is not kept');
        assert.match(s.text(), /撮影中に feat\/other/);
        assert.equal(s.git('branch', '--show-current'), 'feat/other', 'their switch stands');
        s.assertNotBack();
      });
    }
  }

  test('--no-sync touches neither the branch nor the sync', async () => {
    const s = setUp({ editor: { width: 1280, height: 720 } });
    assert.equal(await s.start(['title'], { flags: ['--no-sync'] }), 0, s.text());
    assert.ok(!s.calls.some((c) => /switch|commit|sync/.test(c)));
    assert.equal(s.git('branch', '--list', 'preview/*'), '');
    assert.deepEqual([s.unity.width, s.unity.height], [1280, 720], 'the Game view gets its size back');
    s.assertBack();
  });
});
