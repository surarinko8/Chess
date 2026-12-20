// Tools/review-checkout.sh の「拒否する場合」のテスト。`node --test Tools/hook-tests` で実行する。
// 一時ディレクトリに作った使い捨ての git リポジトリにスクリプトのコピーを置いて実行するので、
// 本物のリポジトリや作業ツリーには触れない。破壊的な操作 (checkout -f / clean) が走る成功ケースは試さない。
import { test, before, after } from "node:test";
import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, copyFileSync, writeFileSync, existsSync, readFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const script = join(dirname(fileURLToPath(import.meta.url)), "../review-checkout.sh");
let root, mainDir, wtDir;

/** テスト用の git を実行して標準出力を返す。 */
function git(cwd, ...args) {
  return execFileSync("git", ["-c", "user.name=t", "-c", "user.email=t@example.com", ...args], { cwd, encoding: "utf8" });
}

/** スクリプトを実行する。dir を REVIEW_DIR として渡す。 */
function run(args, dir) {
  const env = { ...process.env };
  if (dir) env.REVIEW_DIR = dir; else delete env.REVIEW_DIR;
  return spawnSync("bash", [join(mainDir, "Tools/review-checkout.sh"), ...args], { encoding: "utf8", env });
}

before(() => {
  root = mkdtempSync(join(tmpdir(), "review-co-"));
  mainDir = join(root, "main repo");
  mkdirSync(join(mainDir, "Tools"), { recursive: true });
  git(mainDir, "init", "-q", "-b", "main");
  copyFileSync(script, join(mainDir, "Tools/review-checkout.sh"));
  writeFileSync(join(mainDir, "a.txt"), "a");
  git(mainDir, "add", "-A");
  git(mainDir, "commit", "-q", "-m", "init");
  wtDir = join(root, "wt", "review");
  mkdirSync(join(root, "wt"));
  git(mainDir, "worktree", "add", "-q", "--detach", wtDir);
});

after(() => {
  try { git(mainDir, "worktree", "remove", "--force", wtDir); } catch {}
  rmSync(root, { recursive: true, force: true });
});

test("引数が不正だと終了コード 2", () => {
  assert.equal(run(["abc"]).status, 2);
  assert.notEqual(run([]).status, 0);
});

test("名前が review でないと止まり、フォルダも作らない", () => {
  const d = join(root, "newparent", "other");
  const r = run(["main"], d);
  assert.equal(r.status, 1);
  assert.equal(existsSync(join(root, "newparent")), false);
});

test("worktree list にない既存フォルダは何も変えずに止まる", () => {
  const d = join(root, "plain", "review");
  mkdirSync(d, { recursive: true });
  writeFileSync(join(d, "keep.txt"), "x");
  const r = run(["main"], d);
  assert.equal(r.status, 1);
  assert.equal(readFileSync(join(d, "keep.txt"), "utf8"), "x");
});

test("UnityLockfile があると何も変えずに止まる", () => {
  mkdirSync(join(wtDir, "Temp"), { recursive: true });
  writeFileSync(join(wtDir, "Temp/UnityLockfile"), "");
  writeFileSync(join(wtDir, "junk.txt"), "x");
  const r = run(["main"], wtDir);
  assert.equal(r.status, 1);
  assert.match(r.stderr, /Unity/);
  assert.equal(existsSync(join(wtDir, "junk.txt")), true);
});

test("メインの作業ツリーを指すと名前で弾かれ、状態が変わらない", () => {
  writeFileSync(join(mainDir, "dirty.txt"), "x");
  const before = git(mainDir, "status", "--porcelain");
  const r = run(["main"], mainDir);
  assert.equal(r.status, 1);
  assert.equal(git(mainDir, "status", "--porcelain"), before);
  assert.equal(existsSync(join(mainDir, "dirty.txt")), true);
});

test("登録だけ残ってフォルダが無いと prune を案内して止まる", () => {
  const d = join(root, "gone", "review");
  mkdirSync(join(root, "gone"));
  git(mainDir, "worktree", "add", "-q", "--detach", d);
  rmSync(d, { recursive: true, force: true });
  const r = run(["main"], d);
  assert.equal(r.status, 1);
  assert.match(r.stderr, /prune/);
  git(mainDir, "worktree", "prune");
});

test("同じ親に review-24 があり review が未作成なら、prune を案内せず新規作成に進む (日本語パス)", () => {
  const parent = join(root, "親 フォルダ");
  mkdirSync(parent);
  git(mainDir, "worktree", "add", "-q", "--detach", join(parent, "review-24"));
  const d = join(parent, "review");
  // fetch できない一時リポジトリなので失敗するが、prune 案内や安全確認の拒否で止まっていないことを確かめる
  const r = run(["main"], d);
  assert.doesNotMatch(r.stderr, /prune|登録されていますが|ありません。何も|開いています/);
  // 新規作成は破壊的でないので、実際に作れることも確かめる (origin を用意して fetch を通す)
  git(mainDir, "remote", "add", "origin", mainDir);
  git(mainDir, "fetch", "-q", "origin");
  const r2 = run(["main"], d);
  assert.equal(r2.status, 0, r2.stderr);
  assert.equal(existsSync(join(d, "a.txt")), true);
  git(mainDir, "worktree", "remove", "--force", d);
  git(mainDir, "worktree", "remove", "--force", join(parent, "review-24"));
});
