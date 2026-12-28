#!/usr/bin/env node
// コメントの文末の「。」を検出する (CLAUDE.md の「コメント」、#103)
// 行頭がコメントの行だけを見る簡易な検出で、行末に書いたコメントや文の途中の「。」は見ない
// 文字列の中の「。」(例外のメッセージ、画面の文言、ログ) を誤って拾わないよう、この範囲に絞っている
//
//   node Tools/check-comment-period.mjs            # リポジトリの対象ファイルをすべて調べる
//   node Tools/check-comment-period.mjs <file...>  # 指定したファイルだけ調べる (テスト用)
//
// 見つかったら「パス:行番号: 行の中身」を出して終了コード 1 で終わる
import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

/** 言語ごとの、行頭がコメントであることを表す形 (行頭の空白は読み飛ばす) */
const COMMENT_START = {
  // `///` も `//` で始まる
  cs: /^\s*\/\//,
  // JSDoc の `/**` と、その続きの ` *` の行も含める
  mjs: /^\s*(\/\/|\/\*|\*)/,
  // 1 行目のシバン (`#!`) はコメントではないので除く
  sh: /^\s*#(?!!)/,
};

/**
 * 文末の「。」 後ろに XML コメントの閉じタグ (`</summary>` など) や `*\/` が続く 1 行のコメントも拾う
 * (例: `/// <summary>駒を動かす。</summary>`)
 */
const ENDS_WITH_PERIOD = /。\s*((<\/[A-Za-z]+>|\*\/)\s*)*$/;

/**
 * ファイルのパスから言語を返す 対象外なら null
 * @param {string} path パス (区切りは / でも \ でもよい)
 * @returns {"cs" | "mjs" | "sh" | null}
 */
export function languageOf(path) {
  const m = /\.(cs|mjs|sh)$/.exec(path);
  return m ? m[1] : null;
}

/**
 * リポジトリの中のパスが検出の対象かを返す
 * 対象は Assets と Tools の C#、Tools の .sh と .mjs、.claude/hooks の .mjs (#103 で直した範囲と同じ)
 * @param {string} path リポジトリのルートからの相対パス (区切りは /)
 */
export function isTarget(path) {
  return /^(Assets|Tools)\/.+\.cs$/.test(path)
    || /^Tools\/.+\.(sh|mjs)$/.test(path)
    || /^\.claude\/hooks\/.+\.mjs$/.test(path);
}

/**
 * 文末が「。」のコメントの行を探す
 * @param {string} text ファイルの中身
 * @param {"cs" | "mjs" | "sh"} lang 言語
 * @returns {{ line: number, text: string }[]} 見つかった行 (行番号は 1 から)
 */
export function findViolations(text, lang) {
  const start = COMMENT_START[lang];
  const found = [];
  text.split("\n").forEach((raw, i) => {
    const line = raw.replace(/\r$/, "");
    if (start.test(line) && ENDS_WITH_PERIOD.test(line)) found.push({ line: i + 1, text: line.trim() });
  });
  return found;
}

/**
 * リポジトリの対象ファイルを列挙する
 * まだ git add していない新しいファイルも調べるよう、追跡していないファイル (.gitignore で除外したものを除く) も含める
 * @param {string} root リポジトリのルート
 */
function listTargets(root) {
  const out = execFileSync("git", ["ls-files", "--cached", "--others", "--exclude-standard"], { cwd: root, encoding: "utf8" });
  // 消したが git rm していないファイルは --cached に残るので、読めるものだけにする
  return [...new Set(out.split("\n").filter((p) => p && isTarget(p)))];
}

/**
 * 検出を実行して終了コードを返す
 * @param {string[]} args 調べるファイル 空ならリポジトリの対象ファイルすべて
 */
function main(args) {
  const root = join(dirname(fileURLToPath(import.meta.url)), "..");
  const files = args.length > 0 ? args.map((p) => ({ show: p, path: p })) : listTargets(root).map((p) => ({ show: p, path: join(root, p) }));
  let count = 0;
  for (const { show, path } of files) {
    const lang = languageOf(path);
    if (!lang) continue;
    let text;
    try {
      text = readFileSync(path, "utf8");
    } catch (e) {
      if (e.code === "ENOENT" && args.length === 0) continue;
      throw e;
    }
    for (const v of findViolations(text, lang)) {
      console.error(`${show}:${v.line}: ${v.text}`);
      count++;
    }
  }
  if (count > 0) {
    console.error(`コメントの文末に「。」が ${count} 件あります。「。」を消してください (CLAUDE.md の「コメント」)`);
    return 1;
  }
  console.log("コメントの文末の「。」はありません");
  return 0;
}

// テストから import したときは実行しない
if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  process.exit(main(process.argv.slice(2)));
}
