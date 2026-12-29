// Tools/sync-skills.sh のテスト `node --test Tools/hook-tests` で実行する
// 一時ディレクトリに使い捨てのルートを作り、SKILLS_ROOT で差し替えて実行するので、本物のスキルには触れない
import { test, beforeEach, afterEach } from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, writeFileSync, readFileSync, existsSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const script = join(dirname(fileURLToPath(import.meta.url)), "../sync-skills.sh");
let root;

/** スクリプトを一時ルートに対して実行する */
function run(...args) {
  return spawnSync("bash", [script, ...args], { encoding: "utf8", env: { ...process.env, SKILLS_ROOT: root } });
}

/** 一時ルートの .agents/skills に SKILL.md を書く */
function writeSkill(base, name, body) {
  mkdirSync(join(root, base, name), { recursive: true });
  writeFileSync(join(root, base, name, "SKILL.md"), body);
}

beforeEach(() => {
  root = mkdtempSync(join(tmpdir(), "sync-skills-"));
  writeSkill(".agents/skills", "a", "---\nname: a\n---\n本文\n");
});
afterEach(() => rmSync(root, { recursive: true, force: true }));

test("写す: .agents/skills の内容が .claude/skills に入る", () => {
  const r = run();
  assert.equal(r.status, 0, r.stderr);
  assert.equal(readFileSync(join(root, ".claude/skills/a/SKILL.md"), "utf8"), "---\nname: a\n---\n本文\n");
});

test("写す: 消したスキルが写した側に残らない", () => {
  writeSkill(".claude/skills", "old", "古い\n");
  assert.equal(run().status, 0);
  assert.equal(existsSync(join(root, ".claude/skills/old")), false);
});

test("--check: そろっていれば成功する", () => {
  run();
  assert.equal(run("--check").status, 0);
});

test("--check: 写した側がなければ失敗し、直すコマンドを出す", () => {
  const r = run("--check");
  assert.equal(r.status, 1);
  assert.match(r.stderr, /Tools\/sync-skills\.sh/);
});

test("--check: 内容が違えば失敗する", () => {
  run();
  writeFileSync(join(root, ".agents/skills/a/SKILL.md"), "変えた\n");
  assert.equal(run("--check").status, 1);
});

test("--check: 写した側にだけあるスキルがあれば失敗する", () => {
  run();
  writeSkill(".claude/skills", "extra", "余分\n");
  assert.equal(run("--check").status, 1);
});

test("--check: 改行コードだけの違いは差とみなさない", () => {
  run();
  writeFileSync(join(root, ".claude/skills/a/SKILL.md"), "---\r\nname: a\r\n---\r\n本文\r\n");
  assert.equal(run("--check").status, 0);
});
