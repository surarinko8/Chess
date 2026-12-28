// Tools/check-comment-period.mjs のテスト `node --test Tools/hook-tests` で実行する
import { test } from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import { findViolations, isTarget, languageOf } from "../check-comment-period.mjs";

const script = join(dirname(fileURLToPath(import.meta.url)), "../check-comment-period.mjs");

/** 見つかった行の行番号だけを返す */
function lines(text, lang) {
  return findViolations(text, lang).map((v) => v.line);
}

test("C#: 文末が「。」の // と /// のコメントを見つける", () => {
  const text = [
    "// 駒を動かす。",
    "    /// <summary>",
    "    /// 盤の外へは動かさない。",
    "    /// </summary>",
  ].join("\n");
  assert.deepEqual(lines(text, "cs"), [1, 3]);
});

test("C#: 1 行の <summary> や <param> の閉じタグの前の「。」も見つける", () => {
  const text = [
    "/// <summary>駒を動かす。</summary>",
    "/// <param name=\"x\">横の位置。</param>",
    "/// <returns>動けたら true。 </returns>",
  ].join("\n");
  assert.deepEqual(lines(text, "cs"), [1, 2, 3]);
});

test("C#: 文字列の中の「。」と、行末に書いたコメントは見ない", () => {
  const text = [
    "throw new ArgumentException(\"その駒は盤上にない。\");",
    "var x = 1; // 行末のコメント。",
    "[Tooltip(\"未設定なら親。\")]",
  ].join("\n");
  assert.deepEqual(lines(text, "cs"), []);
});

test("C#: 文の途中の「。」や、「。」で終わらないコメントは見ない", () => {
  const text = [
    "// 駒を動かす 盤の外へは動かさない",
    "/// <summary>駒を動かす</summary>",
    "// 「。」の扱い (CLAUDE.md)",
  ].join("\n");
  assert.deepEqual(lines(text, "cs"), []);
});

test("mjs: //、/**、 * の行を見て、文字列は見ない", () => {
  const text = [
    "// フックを実行する。",
    "/** 止まることを確かめる。 */",
    "/**",
    " * コマンドを分解する。",
    " */",
    "block(\"force push は禁止です。\");",
    "const s = `テンプレートの中。`;",
  ].join("\n");
  assert.deepEqual(lines(text, "mjs"), [1, 2, 4]);
});

test("sh: # の行を見て、echo の文字列とシバンは見ない", () => {
  const text = [
    "#!/usr/bin/env bash",
    "# 後片付けをする。",
    "  # 字下げしたコメント。",
    "echo \"main に切り替えずに止めます。\" >&2",
    "x=1 # 行末のコメント。",
  ].join("\n");
  assert.deepEqual(lines(text, "sh"), [2, 3]);
});

test("CRLF の改行でも見つけ、行番号を 1 から数える", () => {
  assert.deepEqual(findViolations("// 一つ目\r\n// 二つ目。\r\n", "cs"), [{ line: 2, text: "// 二つ目。" }]);
});

test("対象のパスは Assets と Tools の C#、Tools の .sh と .mjs、.claude/hooks の .mjs", () => {
  for (const p of ["Assets/Scripts/Core/Board/GameBoard.cs", "Tools/Core.Tests/Board/GameBoardTests.cs", "Tools/gate.sh",
    "Tools/hook-tests/guard-bash.test.mjs", ".claude/hooks/guard-bash.mjs"]) {
    assert.equal(isTarget(p), true, p);
  }
  for (const p of ["Tools/blender/export_chess_models.py", ".github/scripts/teams-notify.mjs", "Tools/Core/Chess.Core.csproj",
    "Tools/review-scenes.txt", "docs/architecture.md", "Assets/Scripts/Core/Board/GameBoard.cs.meta"]) {
    assert.equal(isTarget(p), false, p);
  }
});

test("言語は拡張子で決まる", () => {
  assert.equal(languageOf("a/b.cs"), "cs");
  assert.equal(languageOf("a\\b.mjs"), "mjs");
  assert.equal(languageOf("b.sh"), "sh");
  assert.equal(languageOf("b.py"), null);
});

test("コマンド: 見つかればファイルと行番号を出して終了コード 1、なければ 0", () => {
  const dir = mkdtempSync(join(tmpdir(), "comment-period-"));
  try {
    const bad = join(dir, "Bad.cs");
    const good = join(dir, "Good.cs");
    writeFileSync(bad, "namespace X\n{\n    /// <summary>駒。</summary>\n    class A { string s = \"文字列。\"; }\n}\n");
    writeFileSync(good, "// 駒を動かす\nclass B { string s = \"文字列。\"; }\n");

    const ng = spawnSync(process.execPath, [script, bad, good], { encoding: "utf8" });
    assert.equal(ng.status, 1);
    assert.match(ng.stderr, /Bad\.cs:3: \/\/\/ <summary>駒。<\/summary>/);
    assert.doesNotMatch(ng.stderr, /Good\.cs/);

    const ok = spawnSync(process.execPath, [script, good], { encoding: "utf8" });
    assert.equal(ok.status, 0, ok.stderr);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
});
