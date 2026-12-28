// Tools/review-checkout.sh のテスト `node --test Tools/hook-tests` で実行する
// 一時ディレクトリに作った使い捨ての git リポジトリにスクリプトのコピーを置いて実行するので、
// 本物のリポジトリや作業ツリーには触れない リモートも一時ディレクトリの bare リポジトリで、
// PR は GitHub と同じ refs/pull/<番号>/head に置く 破壊的な操作 (checkout -f / clean) が走る成功ケースも、
// この使い捨てリポジトリの中でだけ試す
import { test, before, after } from "node:test";
import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, copyFileSync, writeFileSync, existsSync, readFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const script = join(dirname(fileURLToPath(import.meta.url)), "../review-checkout.sh");
let root, remoteDir, mainDir, devDir, wtDir;

/** テスト用の git を実行して標準出力を返す。 */
function git(cwd, ...args) {
  return execFileSync("git", ["-c", "user.name=t", "-c", "user.email=t@example.com", ...args], { cwd, encoding: "utf8" });
}

/** git rev-parse の結果を改行なしで返す */
function rev(cwd, ref) {
  return git(cwd, "rev-parse", ref).trim();
}

/**
 * スクリプトを実行する dir を REVIEW_DIR として渡す repo はスクリプトを置いたリポジトリ (既定はメイン)
 * cwd を一時ディレクトリにして、スクリプトの中の gh が本物のリポジトリを見ないようにする
 */
function run(args, dir, repo = mainDir) {
  const env = { ...process.env };
  if (dir) env.REVIEW_DIR = dir; else delete env.REVIEW_DIR;
  return spawnSync("bash", [join(repo, "Tools/review-checkout.sh"), ...args], { encoding: "utf8", env, cwd: root });
}

/**
 * 開発用のクローンで、今の origin/main から PR を作って refs/pull/<n>/head に push する
 * @param {number} n PR 番号
 * @param {Record<string,string>} files PR で書くファイル (パス → 中身)
 * @returns {string} PR の head のコミット
 */
function pushPr(n, files) {
  git(devDir, "fetch", "-q", "origin");
  git(devDir, "checkout", "-q", "--detach", "origin/main");
  for (const [p, c] of Object.entries(files)) writeFileSync(join(devDir, p), c);
  git(devDir, "add", "-A");
  git(devDir, "commit", "-q", "-m", `pr ${n}`);
  git(devDir, "push", "-q", "origin", `HEAD:refs/pull/${n}/head`);
  return rev(devDir, "HEAD");
}

/**
 * 開発用のクローンで main にコミットを足して push する (PR を作ったあとに main が進んだ状態を作る)
 * @param {Record<string,string>} files main で書くファイル (パス → 中身)
 * @returns {string} 新しい main のコミット
 */
function pushMain(files) {
  git(devDir, "fetch", "-q", "origin");
  git(devDir, "checkout", "-q", "--detach", "origin/main");
  for (const [p, c] of Object.entries(files)) writeFileSync(join(devDir, p), c);
  git(devDir, "add", "-A");
  git(devDir, "commit", "-q", "-m", "main");
  git(devDir, "push", "-q", "origin", "HEAD:refs/heads/main");
  return rev(devDir, "HEAD");
}

before(() => {
  root = mkdtempSync(join(tmpdir(), "review-co-"));
  remoteDir = join(root, "remote.git");
  git(root, "init", "-q", "--bare", "-b", "main", remoteDir);
  mainDir = join(root, "main repo");
  mkdirSync(join(mainDir, "Tools"), { recursive: true });
  git(mainDir, "init", "-q", "-b", "main");
  // 環境の core.autocrlf で取り出したファイルの改行が変わらないよう、リポジトリごとに切る (スクリプトの git にも効く)
  git(mainDir, "config", "core.autocrlf", "false");
  copyFileSync(script, join(mainDir, "Tools/review-checkout.sh"));
  writeFileSync(join(mainDir, ".gitignore"), "Library/\nTemp/\n");
  writeFileSync(join(mainDir, "a.txt"), "a\n");
  git(mainDir, "add", "-A");
  git(mainDir, "commit", "-q", "-m", "init");
  git(mainDir, "remote", "add", "origin", remoteDir);
  git(mainDir, "push", "-q", "origin", "main");
  devDir = join(root, "dev");
  git(root, "clone", "-q", "-c", "core.autocrlf=false", remoteDir, devDir);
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

test("メインの作業ツリーを指すと名前で弾かれ、状態が変わらない", () => {
  writeFileSync(join(mainDir, "dirty.txt"), "x");
  const before = git(mainDir, "status", "--porcelain");
  const r = run(["main"], mainDir);
  assert.equal(r.status, 1);
  assert.equal(git(mainDir, "status", "--porcelain"), before);
  assert.equal(existsSync(join(mainDir, "dirty.txt")), true);
  rmSync(join(mainDir, "dirty.txt"));
});

test("メインの作業ツリーの名前が review でも、メインの作業ツリーは対象にせず状態が変わらない", () => {
  const other = join(root, "other", "review");
  mkdirSync(join(other, "Tools"), { recursive: true });
  git(other, "init", "-q", "-b", "main");
  git(other, "config", "core.autocrlf", "false");
  copyFileSync(script, join(other, "Tools/review-checkout.sh"));
  writeFileSync(join(other, "a.txt"), "a\n");
  git(other, "add", "-A");
  git(other, "commit", "-q", "-m", "init");
  writeFileSync(join(other, "dirty.txt"), "x");
  const before = git(other, "status", "--porcelain");
  const r = run(["main"], other, other);
  assert.equal(r.status, 1);
  assert.match(r.stderr, /メインの作業ツリー/);
  assert.equal(git(other, "status", "--porcelain"), before);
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

test("同じ親に review-24 があり review が未作成なら、prune を案内せず新しく作る (日本語パス)", () => {
  const parent = join(root, "親 フォルダ");
  mkdirSync(parent);
  git(mainDir, "worktree", "add", "-q", "--detach", join(parent, "review-24"));
  const d = join(parent, "review");
  const r = run(["main"], d);
  assert.equal(r.status, 0, r.stderr);
  assert.doesNotMatch(r.stderr, /prune|登録されていますが/);
  assert.equal(existsSync(join(d, "a.txt")), true);
  git(mainDir, "worktree", "remove", "--force", d);
  git(mainDir, "worktree", "remove", "--force", join(parent, "review-24"));
});

test("PR を指定すると、main の最新に PR をマージした状態を取り出し、両方の変更が入る", () => {
  const pr = pushPr(7, { "pr.txt": "pr\n" });
  const main = pushMain({ "main.txt": "main\n" });
  mkdirSync(join(wtDir, "Library"), { recursive: true });
  writeFileSync(join(wtDir, "Library/cache.txt"), "x");
  writeFileSync(join(wtDir, "junk.txt"), "x");
  writeFileSync(join(wtDir, "a.txt"), "Unity が書き換えた\n");
  const branches = git(mainDir, "for-each-ref", "refs/heads");
  const remoteRefs = git(remoteDir, "for-each-ref");

  const r = run(["7"], wtDir);
  assert.equal(r.status, 0, r.stderr);
  // main 側と PR 側の変更が両方入り、Unity が書き換えたものは捨て、Library は残す
  assert.equal(readFileSync(join(wtDir, "main.txt"), "utf8"), "main\n");
  assert.equal(readFileSync(join(wtDir, "pr.txt"), "utf8"), "pr\n");
  assert.equal(readFileSync(join(wtDir, "a.txt"), "utf8"), "a\n");
  assert.equal(existsSync(join(wtDir, "junk.txt")), false);
  assert.equal(existsSync(join(wtDir, "Library/cache.txt")), true);
  // 取り出したのは origin/main と PR の head を親に持つマージのコミット
  assert.equal(rev(wtDir, "HEAD^1"), main);
  assert.equal(rev(wtDir, "HEAD^2"), pr);
  assert.equal(git(wtDir, "status", "--porcelain"), "");
  // 出力に「main (コミット) + PR #N (コミット)」を出す
  assert.match(r.stdout, new RegExp(`main \\(${main.slice(0, 7)}[0-9a-f]*\\) \\+ PR #7 \\(${pr.slice(0, 7)}[0-9a-f]*\\)`));
  // ブランチは作らず、リモートにも何も送らない
  assert.equal(git(mainDir, "for-each-ref", "refs/heads"), branches);
  assert.equal(git(remoteDir, "for-each-ref"), remoteRefs);
  assert.equal(git(wtDir, "branch", "--show-current").trim(), "");
});

test("PR が main とコンフリクトすると、確認用フォルダを変えずに終了コード 1 とファイル名を出す", () => {
  pushPr(8, { "a.txt": "pr side\n", "日本語.txt": "pr\n", "ok.txt": "ok\n" });
  pushMain({ "a.txt": "main side\n", "日本語.txt": "main\n" });
  const head = rev(wtDir, "HEAD");
  writeFileSync(join(wtDir, "junk2.txt"), "x");
  const status = git(wtDir, "status", "--porcelain");

  const r = run(["8"], wtDir);
  assert.equal(r.status, 1);
  assert.match(r.stderr, /コンフリクト/);
  assert.match(r.stderr, /^ +a\.txt$/m);
  // 日本語のファイル名も 8 進エスケープにせずに出し、コンフリクトしていないファイルは出さない
  assert.match(r.stderr, /^ +日本語\.txt$/m);
  assert.doesNotMatch(r.stderr, /ok\.txt/);
  assert.equal(rev(wtDir, "HEAD"), head);
  assert.equal(git(wtDir, "status", "--porcelain"), status);
  assert.equal(readFileSync(join(wtDir, "junk2.txt"), "utf8"), "x");

  // 確認用フォルダがまだ無いときも、作らずに止まる
  const r2 = run(["8"], join(root, "conflict-parent", "review"));
  assert.equal(r2.status, 1);
  assert.equal(existsSync(join(root, "conflict-parent")), false);
});

test("main を指定すると、今までどおり main の最新をそのまま取り出す", () => {
  rmSync(join(wtDir, "Temp"), { recursive: true, force: true });
  const main = pushMain({ "main2.txt": "main2\n" });
  const r = run(["main"], wtDir);
  assert.equal(r.status, 0, r.stderr);
  assert.equal(rev(wtDir, "HEAD"), main);
  assert.equal(existsSync(join(wtDir, "junk2.txt")), false);
  assert.match(r.stdout, /main の最新/);
  assert.doesNotMatch(r.stdout, /読み込み直/);
});

test("UnityLockfile があっても止まらずに取り出し、Unity に戻ると読み込み直す旨を出す", () => {
  mkdirSync(join(wtDir, "Temp"), { recursive: true });
  writeFileSync(join(wtDir, "Temp/UnityLockfile"), "");
  writeFileSync(join(wtDir, "junk3.txt"), "x");
  const pr = pushPr(9, { "pr9.txt": "pr9\n" });

  const r = run(["9"], wtDir);
  assert.equal(r.status, 0, r.stderr);
  assert.match(r.stdout, /Unity に戻ると.*読み込み直/);
  assert.equal(rev(wtDir, "HEAD^2"), pr);
  assert.equal(existsSync(join(wtDir, "pr9.txt")), true);
  assert.equal(existsSync(join(wtDir, "junk3.txt")), false);
  // Lockfile は .gitignore 済みの Temp にあるので消さない (開いている Unity のもの)
  assert.equal(existsSync(join(wtDir, "Temp/UnityLockfile")), true);
});
