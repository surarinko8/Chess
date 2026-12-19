// PreToolUse(Bash) フック: 開発ルールに反する git / gh 操作を止める。
// 終了コード 2 で止め、stderr の内容が Claude に伝わる。
//
// コマンドは簡易なトークナイザで「引用符・ヒアドキュメントを理解した語の列」に分解し、
// 先頭の語がコマンド名のものだけを判定する。完全なシェルの構文解析ではないので、
// 判定できない書き方 (`--git-dir` など) は止める側に倒す。
// テストは Tools/hook-tests/guard-bash.test.mjs。
import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";

/** 入力 JSON を読んで検査し、問題がなければ終了コード 0 で終わる。 */
function main() {
  const input = JSON.parse(readFileSync(0, "utf8"));
  const command = String(input?.tool_input?.command ?? "");
  const startDir = input.cwd || process.cwd();
  checkCommand(command, startDir, 0);
  process.exit(0);
}

/**
 * 止めるときの出口。理由を stderr に出して終了コード 2 で終わる。
 * @param {string} reason Claude に伝える理由
 */
function block(reason) {
  process.stderr.write(`[guard] ${reason}\n`);
  process.exit(2);
}

/**
 * dir の作業ツリーで今チェックアウトされているブランチ名を返す。取れなければ空文字。
 * @param {string} dir 作業ツリーのパス
 */
function currentBranch(dir) {
  try {
    return execFileSync("git", ["branch", "--show-current"], {
      cwd: dir,
      encoding: "utf8",
      stdio: ["ignore", "pipe", "ignore"],
    }).trim();
  } catch {
    return "";
  }
}

/**
 * bash が受け取るパスを、この OS の node が扱える絶対パスにする。
 * Windows の Git Bash は `/c/Users/...` と書くので、`C:/Users/...` に直す。
 * @param {string} base 相対パスの基準 (入力の cwd など)
 * @param {string} p 指定されたパス
 */
function resolvePath(base, p) {
  let q = p;
  if (process.platform === "win32") {
    const m = /^\/([a-zA-Z])(\/.*)?$/.exec(q);
    if (m) q = `${m[1].toUpperCase()}:${m[2] ?? "/"}`;
  }
  return resolve(base, q);
}

/**
 * コマンド文字列を、区切り (`&&` `||` `;` `|` 改行 `&` 括弧) ごとの語の配列に分解する。
 * - 引用符の中は 1 つの語に含め、区切りとして扱わない (引用符自体は外す)。
 * - ヒアドキュメント (`<<EOF` `<<-'EOF'`) の本文は読み飛ばす。
 * - `#` から行末まではコメント。
 * @param {string} src コマンド文字列
 * @returns {string[][]} 区切りごとの語の配列
 */
function tokenize(src) {
  const segments = [];
  let words = [];
  let cur = "";
  let inWord = false;
  let pending = []; // 次の改行から本文が始まるヒアドキュメント
  const n = src.length;
  let i = 0;

  const endWord = () => {
    if (inWord) words.push(cur);
    cur = "";
    inWord = false;
  };
  const endSegment = () => {
    endWord();
    if (words.length > 0) segments.push(words);
    words = [];
  };

  while (i < n) {
    const c = src[i];
    if (c === "\\") {
      if (src[i + 1] === "\n") {
        i += 2; // 行継続
      } else {
        inWord = true;
        cur += src[i + 1] ?? "";
        i += 2;
      }
    } else if (c === "'") {
      inWord = true;
      let j = src.indexOf("'", i + 1);
      if (j < 0) j = n;
      cur += src.slice(i + 1, j);
      i = j + 1;
    } else if (c === '"') {
      inWord = true;
      i++;
      while (i < n && src[i] !== '"') {
        if (src[i] === "\\" && i + 1 < n && '$`"\\\n'.includes(src[i + 1])) {
          if (src[i + 1] !== "\n") cur += src[i + 1];
          i += 2;
        } else {
          cur += src[i];
          i++;
        }
      }
      i++;
    } else if (c === "\n") {
      endSegment();
      i++;
      // ヒアドキュメントの本文を、終わりの行まで読み飛ばす
      for (const { delim, strip } of pending) {
        while (i < n) {
          let end = src.indexOf("\n", i);
          if (end < 0) end = n;
          let line = src.slice(i, end).replace(/\r$/, "");
          if (strip) line = line.replace(/^\t+/, "");
          i = end + 1;
          if (line === delim) break;
        }
      }
      pending = [];
    } else if (c === " " || c === "\t" || c === "\r") {
      endWord();
      i++;
    } else if (c === "#" && !inWord) {
      while (i < n && src[i] !== "\n") i++;
    } else if (c === ";" || c === "|" || c === "(" || c === ")") {
      endSegment();
      i++;
    } else if (c === "&") {
      // `2>&1` `&>` の & は区切りではない
      if (src[i - 1] === ">" || src[i - 1] === "<" || src[i + 1] === ">") {
        inWord = true;
        cur += c;
      } else {
        endSegment();
      }
      i++;
    } else if (c === "<" && src[i + 1] === "<" && src[i + 2] !== "<") {
      // ヒアドキュメント。区切り語を読む (引用符は外す)
      i += 2;
      let strip = false;
      if (src[i] === "-") {
        strip = true;
        i++;
      }
      while (src[i] === " " || src[i] === "\t") i++;
      let delim = "";
      while (i < n && !/[\s;|&()<>]/.test(src[i])) {
        if (src[i] === "'" || src[i] === '"') {
          const q = src[i];
          let j = src.indexOf(q, i + 1);
          if (j < 0) j = n;
          delim += src.slice(i + 1, j);
          i = j + 1;
        } else if (src[i] === "\\") {
          delim += src[i + 1] ?? "";
          i += 2;
        } else {
          delim += src[i];
          i++;
        }
      }
      pending.push({ delim, strip });
    } else {
      inWord = true;
      cur += c;
      i++;
    }
  }
  endSegment();
  return segments;
}

/**
 * コマンド全体を検査する。止めるべきものがあれば block() で終了する。
 * `cd <パス>` は以降の区切りの作業ディレクトリを変えるものとして追跡する。
 * @param {string} command コマンド文字列
 * @param {string} startDir 最初の作業ディレクトリ
 * @param {number} depth `bash -c` などの入れ子の深さ
 */
function checkCommand(command, startDir, depth) {
  let dir = startDir;
  for (const raw of tokenize(command)) {
    const words = [...raw];
    // `FOO=1 git ...` や `command git ...` のような前置きを飛ばす
    while (words.length > 0 && (/^[A-Za-z_]\w*=/.test(words[0]) || ["command", "exec", "time", "nohup", "env"].includes(words[0]))) {
      words.shift();
    }
    if (words.length === 0) continue;

    const head = words[0];
    if (head === "cd" || head === "pushd") {
      if (words[1] && words[1] !== "-") dir = resolvePath(dir, words[1]);
    } else if (head === "git") {
      checkGit(words.slice(1), dir);
    } else if (head === "gh") {
      for (let k = 1; k + 1 < words.length; k++) {
        if (words[k] === "pr" && words[k + 1] === "merge") {
          block("PR のマージはユーザーが行います。PR を出したところで止めてください。");
        }
      }
    } else if (depth < 3 && ["bash", "sh", "zsh"].includes(head)) {
      // `bash -c "..."` の中身も同じ規則で検査する
      const k = words.indexOf("-c");
      if (k >= 0 && words[k + 1] !== undefined) checkCommand(words[k + 1], dir, depth + 1);
    } else if (depth < 3 && head === "eval") {
      checkCommand(words.slice(1).join(" "), dir, depth + 1);
    }
  }
}

/**
 * `git` の引数 (git の後ろ) を検査する。
 * `-C <パス>` は、そのパスの作業ツリーのブランチで判定する。
 * @param {string[]} args `git` を除いた語の配列
 * @param {string} dir 作業ディレクトリ (`cd` の結果を含む)
 */
function checkGit(args, dir) {
  let workDir = dir;
  let i = 0;
  // サブコマンドの前のグローバルオプションを読む
  for (; i < args.length && args[i].startsWith("-"); i++) {
    const a = args[i];
    if (a === "-C") {
      if (args[i + 1] === undefined) break;
      workDir = resolvePath(workDir, args[i + 1]);
      i++;
    } else if (a === "-c" || a === "--namespace" || a === "--exec-path") {
      i++; // 値を 1 つ取るオプション
    } else if (/^--(git-dir|work-tree)\b/.test(a)) {
      block("`--git-dir` / `--work-tree` はブランチを判定できません。`cd <パス> &&` で作業ツリーに移動して実行してください。");
    }
  }
  const sub = args[i];
  const rest = args.slice(i + 1);
  if (sub === undefined) return;

  if (sub === "push") {
    if (rest.some((a) => /^--force/.test(a) || a === "-f" || /^-[a-zA-Z]*f[a-zA-Z]*$/.test(a) || a.startsWith("+"))) {
      block("force push は禁止です。");
    }
    // `git push origin main` / `HEAD:main` / main ブランチ上での引数なし push を止める
    if (rest.some((a) => /^(\S+:)?(refs\/heads\/)?main$/.test(a)) || currentBranch(workDir) === "main") {
      block("main へ直接 push しないでください。ブランチを push して PR を出してください。");
    }
  } else if (sub === "add") {
    if (rest.some((a) => a === "-f" || a === "--force")) {
      block("git add -f は禁止です。.gitignore で除外しているもの (企画書の docx など) はコミットしません。");
    }
  } else if (sub === "commit") {
    if (currentBranch(workDir) === "main") {
      block("main に直接コミットしないでください。`<タグ>/<Issue番号>-<内容>` のブランチを切ってください。");
    }
  }
}

main();
