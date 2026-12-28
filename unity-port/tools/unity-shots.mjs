#!/usr/bin/env node
// Capture the trial's screens from the Unity Editor at 1920x1080, and put everything back afterwards (#1159).
//
// Usage:
//   npm run unity:shots -- <screen> [<screen>...] --out <folder> [--no-sync]
//   npm run unity:shots -- --list
//
//   --no-sync   shoot what the Unity project holds now: no preview branch, no unity:sync
//
// Exit code: 0 every screen was captured and everything is back, 1 a screen is missing or something is not back,
// 2 nothing was started (a check failed; nothing was changed).
//
// The Unity project and the save folder are shared by every chat and by the player, so:
//   - this checkout's code is synced onto a `preview/<time>` branch, which is committed and kept, never reset;
//   - the running game writes to a temp folder (TrialBoot.saveFolder), so a killed run cannot cost the player's save.
//     The save folder is still copied first and compared by hash at the end;
//   - a lock in the Unity repo's git folder keeps two runs apart. It is not in TEMP, which can differ per chat.
//
// The folder rules and what was learned about driving the Editor are in docs/reports/parts-catalog/README.md.

import { createHash } from "node:crypto";
import { spawn } from "node:child_process";
import {
  copyFileSync, cpSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync,
} from "node:fs";
import { homedir, tmpdir } from "node:os";
import { delimiter, dirname, isAbsolute, join, relative, resolve, sep } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { resolveProjectPath, toSlash } from "./unity-sync-plan.mjs";

const REPO_ROOT = resolve(dirname(fileURLToPath(import.meta.url)), "../..");
const SAVE_DIR = join(homedir(), "AppData/LocalLow/DefaultCompany/RPG-by-card/trial");
const SCENE = "Assets/Scenes/Trial.unity";
const WIDTH = 1920;
const HEIGHT = 1080;

// --- the screens ------------------------------------------------------------

// Coordinates are stage px (1920x1080, top-left origin). Each screen starts from its own Play with an empty save, so
// one that fails does not take the next one down and the pictures do not depend on the player's progress.
const toBase = async (ui) => {
  await ui.screen("title");
  await ui.settle(3500);
  await ui.click(260, 592, "はじめから"); // TitleScene.cs: MenuX 152 + padding 48, MenuY 560, first row about 63 high
  await ui.screen("hall");
  await ui.settle(2500);
};
const descend = async (ui) => {
  await toBase(ui);
  await ui.hold(1610, 950, 3, "降りる"); // DepartGate.cs: Hold; HoldMs is 1000
};

export const SCREENS = {
  title: {
    about: "タイトル",
    drive: async (ui) => {
      await ui.screen("title");
      await ui.settle(3500); // the last entrance tween (the key guide) ends at 3100 ms
    },
  },
  base: { about: "拠点の降り口の前", drive: toBase },
  depart: {
    about: "支度の卓",
    drive: async (ui) => {
      await toBase(ui);
      await ui.click(110, 1026, "束の箱"); // DepartGate.cs: Box(0)
      await ui.screen("departure");
      await ui.settle(2500);
    },
  },
  map: {
    about: "探索の地図（第 1 層）",
    autobattle: true, // a layer's first room is a fight; unattended, it is over before the map comes up
    drive: async (ui) => {
      await descend(ui);
      await ui.screen("explore");
      await ui.clearCards();
      await ui.settle(3000);
    },
  },
  battle: {
    about: "戦闘（第 1 層の最初の戦闘、1 ターン目）",
    drive: async (ui) => {
      await descend(ui);
      await ui.screen("battle");
      await ui.playerTurn();
      await ui.settle(2500);
    },
  },
};

// --- C# run in the Editor (uloop execute-dynamic-code) ------------------------

const cs = (text) => JSON.stringify(text); // a JSON string is a valid C# literal for the paths and names used here

export const CODE = {
  editor: `using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i)).Where(s => s.isDirty).Select(s => s.path == "" ? "(untitled)" : s.path).ToList();
var stage = PrefabStageUtility.GetCurrentPrefabStage();
if (stage != null && stage.scene.isDirty) dirty.Add(stage.assetPath);
var setup = EditorSceneManager.GetSceneManagerSetup().Select(s => s.path + "|" + s.isLoaded + "|" + s.isActive);
return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode + "\\n" + string.Join(";", dirty) + "\\n" + string.Join(";", setup);`,

  // The fields are set without marking the scene dirty; opening a scene again drops them.
  prepare: (saveFolder, autobattle) => `UnityEditor.SceneManagement.EditorSceneManager.OpenScene(${cs(SCENE)});
var boot = UnityEngine.Object.FindAnyObjectByType<Trial.Boot.TrialBoot>();
if (boot == null) throw new System.Exception("no TrialBoot in the scene");
boot.saveFolder = ${cs(saveFolder)};
boot.autobattle = ${autobattle ? "true" : "false"};
return "ready";`,

  reopen: (setup) =>
    setup.length === 0
      ? `UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
return "ready";`
      : `UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(new UnityEditor.SceneManagement.SceneSetup[] {
${setup.map((s) => `  new UnityEditor.SceneManagement.SceneSetup { path = ${cs(s.path)}, isLoaded = ${s.isLoaded}, isActive = ${s.isActive} },`).join("\n")}
});
return "ready";`,

  screen: `var boot = Trial.Boot.TrialBoot.Current;
return boot == null || boot.Router == null ? "" : boot.Router.ScreenName;`,

  // ExploreScene keeps its open card and its busy flags private, hence the reflection.
  explore: `using System.Reflection;
var router = Trial.Boot.TrialBoot.Current.Router;
if (router.ScreenName != "explore" || router.Live == null) return "screen:" + router.ScreenName;
const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
object scene = router.Scene;
object plate = scene.GetType().GetField("Plate", F).GetValue(scene);
if (plate != null) return "card:" + plate.GetType().GetField("Kind").GetValue(plate);
bool busy = (bool)scene.GetType().GetField("Busy", F).GetValue(scene) || (bool)scene.GetType().GetField("FlowRunning", F).GetValue(scene);
return busy || router.Live.Raw.Session.HasPendingBattle || router.Live.Raw.PendingResult != null ? "busy" : "map";`,

  battle: `using System.Reflection;
const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
var scene = Trial.Boot.TrialBoot.Current.Router.Scene as Trial.Battle.BattleSceneHandle;
if (scene == null) return "";
object overlays = scene.GetType().GetField("Overlays", F).GetValue(scene);
if (overlays.GetType().GetProperty("Journal", F).GetValue(overlays) != null) return "journal";
return scene.Player.State.ToString();`,

  key: (name) => `Trial.Boot.TrialProbe.KeyTap(${cs(name)});
return "ready";`,
};

// --- the outside world, replaceable in the tests ------------------------------

const uloopBin = join(process.env.LOCALAPPDATA ?? join(homedir(), "AppData/Local"), "Programs/uloop/bin");

function childEnv() {
  const env = { ...process.env };
  const key = Object.keys(env).find((k) => k.toUpperCase() === "PATH") ?? "PATH";
  // a terminal opened before uloop was installed does not have it on PATH
  env[key] = `${env[key] ?? ""}${delimiter}${uloopBin}`;
  return env;
}

// windowsHide with no inherited stdio gives the child its own hidden console on Windows, so Ctrl+C reaches only this
// process: the command under way ends by itself and the restore's git commands cannot be cut short.
function exec(command, args, { cwd, timeout = 180_000 } = {}) {
  return new Promise((done) => {
    const child = spawn(command, args, { cwd, env: childEnv(), windowsHide: true, stdio: ["ignore", "pipe", "pipe"] });
    let stdout = "";
    let stderr = "";
    child.stdout.setEncoding("utf8").on("data", (d) => (stdout += d));
    child.stderr.setEncoding("utf8").on("data", (d) => (stderr += d));
    const timer = setTimeout(() => {
      stderr += `\n${timeout / 1000} 秒待っても終わりませんでした`;
      child.kill();
    }, timeout);
    child.on("error", (error) => {
      clearTimeout(timer);
      done({ code: null, stdout, stderr: error.message, missing: error.code === "ENOENT" });
    });
    child.on("close", (code) => {
      clearTimeout(timer);
      done({ code, stdout, stderr });
    });
  });
}

/** Every file (sha256) and folder under dir, or null when dir is not there. */
export function snapshot(dir) {
  if (!existsSync(dir)) return null;
  const entries = readdirSync(dir, { withFileTypes: true, recursive: true }).map((e) => {
    const path = join(e.parentPath, e.name);
    return [toSlash(relative(dir, path)), e.isDirectory() ? "folder" : createHash("sha256").update(readFileSync(path)).digest("hex")];
  });
  return new Map(entries.sort(([a], [b]) => (a < b ? -1 : 1)));
}

export const sameSnapshot = (a, b) =>
  a === null || b === null ? a === b : a.size === b.size && [...a].every(([path, hash]) => b.get(path) === hash);

/** Makes dir what the backup holds. Writes nothing when it already is. */
function restoreFolder(dir, backup, before) {
  const now = snapshot(dir);
  if (sameSnapshot(now, before)) return;
  if (before === null) {
    rmSync(dir, { recursive: true, force: true });
    return;
  }
  for (const path of now?.keys() ?? []) {
    if (!before.has(path)) rmSync(join(dir, path), { recursive: true, force: true });
  }
  cpSync(backup, dir, { recursive: true, force: true });
}

/** Width and height from a PNG's IHDR, or null when it is not a PNG. */
export function pngSize(path) {
  const head = readFileSync(path).subarray(0, 24);
  if (head.length < 24 || head.toString("latin1", 1, 4) !== "PNG") return null;
  return { width: head.readUInt32BE(16), height: head.readUInt32BE(20) };
}

const isAlive = (pid) => {
  try {
    process.kill(pid, 0);
    return true;
  } catch (error) {
    return error.code === "EPERM";
  }
};

export const realIo = () => ({
  exec,
  sleep: (ms) => new Promise((done) => setTimeout(done, ms)),
  now: () => new Date(),
  log: (line) => console.log(line),
  error: (line) => console.error(line),
  isAlive,
  snapshot,
  restoreFolder,
  copyFolder: (from, to) => cpSync(from, to, { recursive: true, errorOnExist: true, force: false }),
  removeFolder: (dir) => rmSync(dir, { recursive: true, force: true }),
  makeTemp: () => mkdtempSync(join(tmpdir(), "unity-shots-")),
});

// --- arguments and checks -----------------------------------------------------

export function parseArgs(argv) {
  const parsed = { screens: [], out: undefined, sync: true, list: false, problems: [] };
  for (let i = 0; i < argv.length; i += 1) {
    const arg = argv[i];
    if (arg === "--list") parsed.list = true;
    else if (arg === "--no-sync") parsed.sync = false;
    else if (arg === "--out") {
      const value = argv[i + 1];
      if (value !== undefined && !value.startsWith("--")) {
        parsed.out = value;
        i += 1;
      }
    } else if (arg.startsWith("--out=")) parsed.out = arg.slice("--out=".length) || undefined;
    else if (arg.startsWith("-")) parsed.problems.push(`知らない指定です: ${arg}。直し方: 使えるのは --out・--no-sync・--list です。`);
    else if (!parsed.screens.includes(arg)) parsed.screens.push(arg);
  }
  return parsed;
}

const isInside = (path, root) => {
  const rel = relative(resolve(root), resolve(path));
  return rel === "" || (rel !== ".." && !rel.startsWith(`..${sep}`) && !isAbsolute(rel));
};

const parseJson = (text) => {
  try {
    return JSON.parse(text.slice(text.indexOf("{"), text.lastIndexOf("}") + 1)); // uloop may print an update notice first
  } catch {
    return undefined;
  }
};

const firstLine = (text) => (text ?? "").trim().split(/\r?\n/)[0];
const messageOf = (error) => firstLine(error?.message ?? String(error));

const failureOf = (json, result) =>
  json?.CompilationErrors?.[0]?.Message ||
  json?.ErrorMessage ||
  json?.Error?.Message ||
  (typeof json?.Error === "string" && json.Error) ||
  json?.Message ||
  firstLine(result.stderr) ||
  `終了コード ${result.code}`;

const two = (n) => String(n).padStart(2, "0");
const stampOf = (d) =>
  `${d.getFullYear()}${two(d.getMonth() + 1)}${two(d.getDate())}-${two(d.getHours())}${two(d.getMinutes())}${two(d.getSeconds())}`;

class Interrupted extends Error {
  constructor() {
    super("途中で止められました");
  }
}

// --- the run ------------------------------------------------------------------

/**
 * @param {string[]} argv
 * @param {{ io?: object, signal?: AbortSignal, project?: string, saveDir?: string, repoRoot?: string }} [options]
 *   signal: aborting it stops before the next command and goes on to the restore.
 * @returns {Promise<0 | 1 | 2>} the exit code
 */
export async function run(argv, options = {}) {
  const { io = realIo(), signal, saveDir = SAVE_DIR, repoRoot = REPO_ROOT } = options;
  const project = options.project ?? resolveProjectPath();
  const args = parseArgs(argv);

  if (args.list) {
    for (const [name, { about }] of Object.entries(SCREENS)) io.log(`${name.padEnd(8)}${about}`);
    return 0;
  }

  let restoring = false;
  const stopIfAsked = () => {
    if (signal?.aborted && !restoring) throw new Interrupted();
  };

  const uloopRaw = async (list, timeout) => {
    const result = await io.exec("uloop", list, { cwd: project, timeout });
    return { ...result, json: parseJson(result.stdout) ?? parseJson(result.stderr) };
  };
  const uloop = async (list, timeout) => {
    stopIfAsked();
    const result = await uloopRaw(list, timeout);
    if (result.code !== 0 || result.json === undefined || result.json.Success === false) {
      throw new Error(`uloop ${list[0]}: ${failureOf(result.json, result)}`);
    }
    return result.json;
  };
  const csharp = async (code) => (await uloop(["execute-dynamic-code", "--code", code])).Result ?? "";
  const git = async (...list) => {
    const result = await io.exec("git", list, { cwd: project });
    if (result.code !== 0) throw new Error(`git ${list[0]}: ${firstLine(result.stderr) || `終了コード ${result.code}`}`);
    return result.stdout.trim();
  };
  const whereNow = async () => {
    const ref = await io.exec("git", ["symbolic-ref", "--quiet", "--short", "HEAD"], { cwd: project });
    return { branch: ref.code === 0 ? ref.stdout.trim() : null, commit: await git("rev-parse", "HEAD") };
  };
  const gitStatus = () => git("status", "--porcelain");
  const waitReady = async () => {
    let last = "";
    for (let i = 0; i < 60; i += 1) {
      stopIfAsked();
      const { json } = await uloopRaw(["status"]);
      if (json?.Ready === true) return;
      last = json?.State ?? "";
      await io.sleep(1000);
    }
    throw new Error(`Unity Editor が操作を受け付けません（${last || "状態を読めません"}）`);
  };
  const compile = async () => {
    await waitReady();
    const json = await uloop(["compile"], 660_000);
    if (json.Success !== true || json.ErrorCount > 0) throw new Error(`コンパイルが通りません: ${failureOf(json, {})}`);
    await waitReady();
  };

  // ---- checks: every one is read-only, and all that fail are listed at once

  const problems = [...args.problems];
  if (args.screens.length === 0) problems.push("撮る画面の名前がありません。直し方: `npm run unity:shots -- --list` で名前を確かめて渡します。");
  for (const name of args.screens) {
    if (!Object.hasOwn(SCREENS, name)) problems.push(`知らない画面の名前です: ${name}。直し方: 使える名前は ${Object.keys(SCREENS).join("・")} です。`);
  }
  if (args.out === undefined) problems.push("絵を置くフォルダがありません。直し方: `--out <フォルダ>` を足します。");
  else if (isInside(args.out, project)) problems.push(`--out が Unity のリポジトリの中です: ${args.out}。直し方: 外のフォルダを渡します。`);
  else if (isInside(args.out, saveDir)) problems.push(`--out が試遊版の保存フォルダの中です: ${args.out}。直し方: 外のフォルダを渡します。`);

  let start; // where the Unity repo stood
  let lock;
  if (!existsSync(join(project, "Assets")) || !existsSync(join(project, SCENE))) {
    problems.push(`Unity のプロジェクトが見つかりません: ${project}。直し方: UNITY_PROJECT_PATH に ${SCENE} のあるフォルダを入れます。`);
  } else {
    try {
      if ((await gitStatus()) !== "") {
        problems.push(`Unity のリポジトリに未コミットの変更があります。直し方: \`git -C "${project}" status\` で確かめ、commit してから打ち直します。`);
      }
      start = await whereNow();
      lock = join(await git("rev-parse", "--absolute-git-dir"), "unity-shots.lock");
      if (existsSync(lock)) problems.push(lockProblem(lock));
    } catch (error) {
      problems.push(`Unity のリポジトリの git を読めません（${messageOf(error)}）。直し方: \`git -C "${project}" status\` が通るようにします。`);
    }
  }

  let scenes = []; // what the Editor had open
  const status = await uloopRaw(["status"]);
  if (status.missing) problems.push("uloop が見つかりません。直し方: uloop を入れてから、新しい端末で打ち直します。");
  else if (status.json?.Ready !== true) {
    problems.push(`Unity Editor とつながりません（${status.json?.State ?? failureOf(status.json, status)}）。直し方: Unity で ${project} を開き、\`uloop status\` が Ready になるまで待ちます。`);
  } else if (status.json.IsPlaying === true) problems.push("Unity が Play 中です。直し方: 使っている人がいないことを確かめ、Play を止めます。");
  else {
    try {
      const [playing, dirty, setup] = (await csharp(CODE.editor)).split("\n");
      if (playing !== "False") problems.push("Unity が Play 中です。直し方: 使っている人がいないことを確かめ、Play を止めます。");
      // opening Trial.unity would drop these edits without asking
      if (dirty) problems.push(`Unity に保存していないシーンがあります: ${dirty}。直し方: Unity で保存するか、変更を捨てます。`);
      scenes = (setup ?? "").split(";").map((line) => line.split("|")).filter(([path]) => path)
        .map(([path, isLoaded, isActive]) => ({ path, isLoaded: isLoaded === "True", isActive: isActive === "True" }));
    } catch (error) {
      problems.push(`Unity Editor の状態を読めません（${messageOf(error)}）。直し方: \`uloop status\` を確かめ、打ち直します。`);
    }
  }

  function lockProblem(path) {
    let held = {};
    try {
      held = JSON.parse(readFileSync(path, "utf8"));
    } catch {
      // an unreadable lock is reported like one whose owner is gone
    }
    if (held.pid && io.isAlive(held.pid)) return `ほかの撮影が動いています（${held.started} から）。直し方: 終わるのを待って打ち直します。`;
    return `前の撮影が途中で止まり、元に戻っていません（元の場所: ${held.from ?? "不明"}、保存フォルダの控え: ${held.backup ?? "不明"}）。直し方: \`git -C "${project}" status\` と控えを確かめて戻し、${path} を消します。`;
  }

  if (signal?.aborted) problems.push("始める前に止められました。直し方: 打ち直します。");

  const stamp = stampOf(io.now());
  const backup = `${saveDir}.unity-shots-${stamp}`;
  if (problems.length === 0) {
    try {
      writeFileSync(lock, JSON.stringify({ pid: process.pid, started: stamp, from: start.branch ?? start.commit, backup }), { flag: "wx" });
    } catch (error) {
      problems.push(error.code === "EEXIST" ? lockProblem(lock) : `目印のファイルを作れません（${messageOf(error)}）。直し方: ${dirname(lock)} に書けるようにします。`);
    }
  }
  if (problems.length > 0) {
    io.error("撮影を始めませんでした。何も変えていません。");
    for (const problem of problems) io.error(`✗ ${problem}`);
    return 2;
  }

  // ---- the shots

  const outDir = resolve(args.out);
  const preview = `preview/${stamp}`;
  const results = new Map(args.screens.map((name) => [name, { ok: false, note: "撮る前に止まりました" }]));
  let saveBefore;
  let temp;
  let backedUp = false;
  let editorTouched = false;
  let gameView; // the size to put back

  const focus = async () => {
    stopIfAsked();
    await uloopRaw(["focus-window"]); // input lands late while another window is in front; a refusal here is not fatal
  };
  const poll = async (code, seconds, done, what) => {
    let last = "";
    for (let i = 0; i < seconds * 2; i += 1) {
      last = await csharp(code);
      if (await done(last)) return;
      await io.sleep(500);
    }
    throw new Error(`${what}を待ちましたが、出ませんでした（最後の状態: ${last || "なし"}）`);
  };
  const press = async (list, what, x, y) => {
    await focus();
    const json = await uloop(["simulate-mouse-ui", ...list, "--x", String(x), "--y", String(y)]);
    if (!json.HitGameObjectName) throw new Error(`「${what}」を押せませんでした（${x}, ${y} に押せる部品がありません）`);
  };
  const tap = async (name) => {
    await focus();
    await csharp(CODE.key(name));
  };
  const ui = {
    settle: (ms) => io.sleep(ms),
    screen: (name) => poll(CODE.screen, 20, (s) => s === name, `画面 ${name} `),
    click: (x, y, what) => press(["--action", "Click"], what, x, y),
    hold: (x, y, seconds, what) => press(["--action", "LongPress", "--duration", String(seconds)], what, x, y),
    // The next card opens a moment after one closes, so the map counts as clear only when it is seen twice in a row.
    clearCards: async () => {
      let clear = 0;
      await poll(CODE.explore, 40, async (state) => {
        clear = state === "map" ? clear + 1 : 0;
        if (state === "card:screen" || state === "screen:ending") throw new Error("最初の戦闘に負けて、地図に着けませんでした");
        // Esc with no card open would open the settings
        if (state.startsWith("card:")) await tap("Escape");
        return clear === 2;
      }, "地図");
    },
    playerTurn: () =>
      poll(CODE.battle, 40, async (state) => {
        if (state === "journal") await tap("J");
        return state === "Idle";
      }, "自分のターン"),
  };

  const shoot = async (name) => {
    const screen = SCREENS[name];
    await csharp(CODE.prepare(toSlash(join(temp, `save-${name}`)), screen.autobattle === true));
    await focus();
    await uloop(["control-play-mode", "--action", "Play"], 200_000);
    await screen.drive(ui);
    await focus();
    const json = await uloop(["screenshot", "--capture-mode", "rendering", "--resolution-scale", "1", "--output-directory", join(temp, name)]);
    const image = json.Screenshots?.[0]?.ImagePath;
    if (!image || !existsSync(image)) throw new Error("絵のファイルができませんでした");
    const size = pngSize(image);
    if (size?.width !== WIDTH || size?.height !== HEIGHT) {
      throw new Error(`絵の大きさが ${size ? `${size.width}×${size.height}` : "読めません"}。${WIDTH}×${HEIGHT} ではありません`);
    }
    mkdirSync(outDir, { recursive: true });
    const file = join(outDir, `${name}.png`);
    copyFileSync(image, file);
    return file;
  };

  let failure;
  try {
    stopIfAsked();
    saveBefore = io.snapshot(saveDir);
    if (saveBefore !== null) {
      io.copyFolder(saveDir, backup);
      if (!sameSnapshot(io.snapshot(backup), saveBefore)) throw new Error("保存フォルダの控えが元と一致しません");
    }
    backedUp = true;
    temp = io.makeTemp();

    if (args.sync) {
      stopIfAsked();
      await git("switch", "--create", preview);
      stopIfAsked();
      // --prune: a file this checkout no longer has would stop the Editor's compile; it stays in the original branch
      // (node runs the script behind `npm run unity:sync` itself: npm is a .cmd here, which spawn takes only through a shell)
      const sync = await io.exec(process.execPath, ["unity-port/tools/sync-unity-project.mjs", project, "--prune"], { cwd: repoRoot });
      if (sync.code !== 0) throw new Error(`unity:sync: ${firstLine(sync.stderr) || `終了コード ${sync.code}`}`);
    }
    editorTouched = true;
    await compile();

    const view = await uloop(["set-game-view-size"]);
    if (view.CurrentWidth !== WIDTH || view.CurrentHeight !== HEIGHT) {
      gameView = { width: view.CurrentWidth, height: view.CurrentHeight };
      await uloop(["set-game-view-size", "--width", String(WIDTH), "--height", String(HEIGHT)]);
    }

    for (const name of args.screens) {
      io.log(`撮っています: ${name}（${SCREENS[name].about}）`);
      try {
        results.set(name, { ok: true, note: await shoot(name) });
      } catch (error) {
        results.set(name, { ok: false, note: messageOf(error) });
        if (error instanceof Interrupted) throw error;
      }
      await uloop(["control-play-mode", "--action", "Stop"], 200_000);
    }
  } catch (error) {
    failure = messageOf(error);
  }

  // ---- the restore: each part runs whatever happened to the others

  restoring = true;
  io.log("元に戻しています。終わるまで待ってください。");
  const notBack = []; // { what, fix }: fix is one line, or the commands in order
  const notes = [];
  const attempt = async (what, fix, action) => {
    try {
      await action();
    } catch (error) {
      notBack.push({ what: `${what}（${messageOf(error)}）`, fix });
    }
  };
  const backTo = start.branch === null ? `switch --detach ${start.commit}` : `switch ${start.branch}`;

  if (editorTouched) {
    await attempt("Unity の Play を止められません", "Unity で Play を止めます。", async () => {
      await waitReady();
      await uloop(["control-play-mode", "--action", "Stop"], 200_000);
    });
    await attempt("Unity で開いていたシーンを開き直せません", "Unity で、保存せずに元のシーンを開き直します。", () => csharp(CODE.reopen(scenes)));
    if (gameView) {
      await attempt("Game ビューの大きさを戻せません", `uloop set-game-view-size --width ${gameView.width} --height ${gameView.height}`, () =>
        uloop(["set-game-view-size", "--width", String(gameView.width), "--height", String(gameView.height)]));
    }
  }

  let leftPreview = false;
  if (args.sync) {
    await attempt(
      "Unity のリポジトリを元のブランチに戻せません",
      [`git -C "${project}" add --all`, `git -C "${project}" commit -m "chore: keep the preview"`, `git -C "${project}" ${backTo}`],
      async () => {
        // an interrupted `git switch` may or may not have moved, so ask instead of remembering
        if ((await whereNow()).branch !== preview) return;
        leftPreview = true;
        if ((await gitStatus()) !== "") {
          await git("add", "--all");
          await git("commit", "--quiet", "--message", `chore: preview for unity:shots (from ${start.branch ?? start.commit})`);
        }
        await git(...backTo.split(" "));
      },
    );
    // the Editor would otherwise keep running the preview's code, and its import could still touch files after the check below
    if (leftPreview && editorTouched) await compile().catch((error) => notes.push(`元のブランチのコードを Unity が読み込めたかを確かめられません（${messageOf(error)}）。Unity を前面に出すと読み込みます。`));
  }

  await attempt("Unity のリポジトリの状態を読めません", `git -C "${project}" status`, async () => {
    const now = await whereNow();
    const dirty = await gitStatus();
    if (now.branch !== start.branch || now.commit !== start.commit) {
      notBack.push({ what: `Unity のリポジトリの場所が始める前と違います（いま: ${now.branch ?? now.commit}、元: ${start.branch ?? start.commit}）`, fix: `git -C "${project}" ${backTo}` });
    }
    if (dirty !== "") {
      notBack.push({ what: `Unity のリポジトリに変更が残っています（${dirty.split("\n").length} 件）`, fix: `git -C "${project}" stash push --include-untracked` });
    }
  });

  let saveIsBack = false;
  if (backedUp) {
    const fix = saveBefore === null ? `保存フォルダ ${saveDir} は始める前にありませんでした。中を確かめて消します。` : `${backup} の中身を ${saveDir} へ写します。`;
    await attempt("試遊版の保存フォルダを戻せません", fix, () => {
      io.restoreFolder(saveDir, backup, saveBefore);
      if (!sameSnapshot(io.snapshot(saveDir), saveBefore)) throw new Error("控えと一致しません");
      saveIsBack = true;
    });
  } else if (existsSync(backup)) notes.push(`保存フォルダの控えを作りかけて止まりました。保存フォルダは変えていません。残ったもの: ${backup}`);
  for (const folder of [temp, saveIsBack && saveBefore !== null && backup].filter(Boolean)) {
    try {
      io.removeFolder(folder);
    } catch {
      notes.push(`使い終わったフォルダを消せませんでした: ${folder}`);
    }
  }
  rmSync(lock, { force: true });

  // ---- the report

  io.log("");
  for (const [name, { ok, note }] of results) io.log(`${ok ? "✓ 撮れました    " : "✗ 撮れませんでした"}  ${name.padEnd(8)}${note}`);
  if (failure) io.error(`✗ 途中で止まりました: ${failure}`);
  if (leftPreview) io.log(`確認用のブランチを残しました: ${preview}（${project}）`);
  for (const note of notes) io.log(`! ${note}`);
  if (notBack.length === 0) io.log("✓ Unity のリポジトリと保存フォルダは、始める前と同じです。");
  for (const { what, fix } of notBack) {
    io.error(`✗ ${what}`);
    for (const line of [fix].flat()) io.error(`  手で戻すには: ${line}`);
  }
  return notBack.length > 0 || failure || [...results.values()].some((r) => !r.ok) ? 1 : 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const stop = new AbortController();
  for (const name of ["SIGINT", "SIGTERM", "SIGHUP", "SIGBREAK"]) {
    process.on(name, () => {
      if (!stop.signal.aborted) console.error("止めます。いまの操作が終わったら、元に戻します。");
      stop.abort();
    });
  }
  process.exitCode = await run(process.argv.slice(2), { signal: stop.signal });
}
