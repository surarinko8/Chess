// PreToolUse(Bash) フック: 開発ルールに反する git / gh 操作を止める。
// 終了コード 2 で止め、stderr の内容が Claude に伝わる。
//
// コマンドは簡易なトークナイザで「引用符・ヒアドキュメントを理解した語の列」に分解し、
// 先頭の語がコマンド名のものだけを判定する。完全なシェルの構文解析ではないので、
// 判定できない書き方 (`--git-dir` など) は止める側に倒す。
// テストは Tools/hook-tests/guard-bash.test.mjs。
import { execFileSync } from "node:child_process";
import { readFileSync, statSync } from "node:fs";
import { isAbsolute, resolve } from "node:path";

/**
 * 入力 JSON を読んで検査し、問題がなければ終了コード 0 で終わる。
 * Claude Code は終了コード 2 以外を「止めない」扱いにするので、
 * 例外 (壊れた JSON など) も 2 にして、判定できないものを通さない。
 */
function main() {
  try {
    const input = JSON.parse(readFileSync(0, "utf8"));
    const command = String(input?.tool_input?.command ?? "");
    checkCommand(command, { path: input.cwd || process.cwd() }, 0);
  } catch (e) {
    block(`フックが入力を解釈できませんでした (安全のため止めます): ${e?.message ?? e}`);
  }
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

/** コマンド名の前に付けられる前置きコマンドと、その値を取るオプション・位置引数の数。 */
const WRAPPERS = {
  env: { valOpts: ["-u", "-C", "-S", "--unset", "--chdir", "--split-string"] },
  sudo: { valOpts: ["-u", "-g", "-h", "-p", "-C", "-D", "-R", "-T", "-U", "-r", "-t"] },
  timeout: { valOpts: ["-s", "-k", "--signal", "--kill-after"], positional: 1 },
  nice: { valOpts: ["-n", "--adjustment"] },
  nohup: {},
  time: {},
  command: {},
  exec: { valOpts: ["-a"] },
  xargs: { valOpts: ["-I", "-n", "-P", "-L", "-s", "-d", "-E", "-a", "-l", "-i"] },
};
/** 後ろにコマンドを取るが引数の読み方が不明なもの。git が現れたら、その後ろを git として検査する。 */
const UNKNOWN_WRAPPERS = ["stdbuf", "ionice", "setsid", "watch", "doas", "unbuffer", "parallel", "chrt", "taskset", "strace", "ltrace", "fakeroot", "flock", "runuser", "su", "find"];
/** 制御構文のキーワード。コマンドの前に付くので読み飛ばす。 */
const KEYWORDS = new Set(["then", "do", "else", "{", "!", "if", "while", "until", "elif"]);
const SHELLS = ["bash", "sh", "zsh", "dash", "ksh"];

/**
 * コマンド名の比較用に、ディレクトリと `.exe` を除いた小文字の名前にする。
 * @param {string} word コマンド名の語 (`/usr/bin/git` など)
 */
function baseName(word) {
  return (word.split(/[\\/]/).pop() ?? "").toLowerCase().replace(/\.exe$/, "");
}

/**
 * コマンド名の前の「前置き」を読み飛ばして、本当のコマンドから始まる語の配列にする。
 * 前置きは、環境変数の指定 (`FOO=1`)、制御構文のキーワード、WRAPPERS のコマンドとそのオプション・引数。
 * @param {string[]} words 区切りごとの語の配列
 */
function stripPrefix(words) {
  const w = [...words];
  for (;;) {
    if (w.length === 0) return w;
    const h = w[0];
    if (KEYWORDS.has(h) || /^[A-Za-z_]\w*=/.test(h)) {
      w.shift();
      continue;
    }
    const b = baseName(h);
    const spec = Object.hasOwn(WRAPPERS, b) ? WRAPPERS[b] : null;
    if (!spec) return w;
    w.shift();
    let positional = spec.positional ?? 0;
    while (w.length > 0) {
      const a = w[0];
      if (a === "--") {
        w.shift();
        break;
      }
      if (a.startsWith("-") && a.length > 1) {
        w.shift();
        if (spec.valOpts?.includes(a)) w.shift(); // 値が直付けでないオプションは次の語も値
        continue;
      }
      if (b === "env" && /^[A-Za-z_]\w*=/.test(a)) {
        w.shift();
        continue;
      }
      if (positional > 0) {
        positional--;
        w.shift();
        continue;
      }
      break;
    }
  }
}

/**
 * bash が受け取るパスを、この OS の node が扱える形にする。
 * Windows の Git Bash は `/c/Users/...` と書くので `C:/Users/...` に直す。
 * @param {string} p 指定されたパス
 */
function toNativePath(p) {
  if (process.platform === "win32") {
    const m = /^\/([a-zA-Z])(\/.*)?$/.exec(p);
    if (m) return `${m[1].toUpperCase()}:${m[2] ?? "/"}`;
  }
  return p;
}

/**
 * `cd` や `git -C` の移動先を、新しい作業ディレクトリにする。
 * 変数・チルダ・存在しないパス・追跡できない基準からの相対パスは、判定できない扱い (path: null) にして理由を持たせる。
 * @param {{path: string|null, reason?: string}} dir 今の作業ディレクトリ
 * @param {string|undefined} target 指定されたパス
 * @returns {{path: string|null, reason?: string}}
 */
function moveDir(dir, target) {
  if (target === undefined || target === "-") {
    return { path: null, reason: "`cd` の移動先 (引数なし / `-`) を追跡できません" };
  }
  if (/[$`~]/.test(target)) {
    return { path: null, reason: `パス「${target}」に変数・コマンド置換・チルダが含まれ、展開後の場所を判定できません` };
  }
  const native = toNativePath(target);
  if (dir.path === null && !isAbsolute(native)) {
    return { path: null, reason: `${dir.reason} (そのあとの相対パス「${target}」も判定できません)` };
  }
  const full = resolve(dir.path ?? "/", native);
  try {
    if (!statSync(full).isDirectory()) throw new Error("not a directory");
  } catch {
    return { path: null, reason: `パス「${target}」が存在しません (この Bash コマンドの前には存在しない可能性があります)` };
  }
  return { path: full };
}

/**
 * 作業ディレクトリで今チェックアウトされているブランチ名を返す (detached HEAD は空文字)。
 * 判定できないときは止める。
 * @param {{path: string|null, reason?: string}} dir 作業ディレクトリ
 */
function branchOrBlock(dir) {
  if (dir.path === null) {
    block(`ブランチを判定できないため止めます: ${dir.reason}。\`cd <存在する絶対パス> && git ...\` の形で書いてください。`);
  }
  try {
    return execFileSync("git", ["branch", "--show-current"], {
      cwd: dir.path,
      encoding: "utf8",
      stdio: ["ignore", "pipe", "ignore"],
    }).trim();
  } catch {
    return block(`ブランチを判定できないため止めます: 「${dir.path}」は git の作業ツリーではありません。`);
  }
}

/**
 * コマンド文字列を、区切り (`&&` `||` `;` `|` 改行 `&` 括弧 バッククォート) ごとに分解する。
 * - 引用符の中は 1 つの語に含め、区切りとして扱わない (引用符自体は外す)。
 * - ヒアドキュメント (`<<EOF` `<<-'EOF'`) の本文は語に含めず、bodies に取っておく。
 * - `$((...))` と `((...))` の中は算術式なので、`<<` などを解釈せず読み飛ばす。
 * - `#` から行末まではコメント。
 * @param {string} src コマンド文字列
 * @returns {{words: string[], bodies: string[], pipedIn: boolean, expands: boolean}[]}
 *   words: 語、bodies: この区切りに渡るヒアドキュメントの本文、pipedIn: 直前が `|` か、expands: 直後がバッククォート (置換結果が引数になりうる) か
 */
function tokenize(src) {
  const segments = [];
  let words = [];
  let bodies = [];
  let cur = "";
  let inWord = false;
  let nextPiped = false;
  let pending = []; // 次の改行から本文が始まるヒアドキュメント
  const n = src.length;
  let i = 0;

  const endWord = () => {
    if (inWord) words.push(cur);
    cur = "";
    inWord = false;
  };
  const endSegment = (expands = false) => {
    endWord();
    if (words.length > 0) {
      segments.push({ words, bodies, pipedIn: nextPiped, expands });
      nextPiped = false;
    }
    words = [];
    bodies = [];
  };
  /** i の位置の `((` から対応する `))` の直後まで進める。 */
  const skipArithmetic = () => {
    let depth = 0;
    while (i < n) {
      if (src[i] === "(") depth++;
      else if (src[i] === ")") depth--;
      i++;
      if (depth === 0) break;
    }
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
      // ヒアドキュメントの本文を、終わりの行まで読む
      for (const { delim, strip, target } of pending) {
        const lines = [];
        while (i < n) {
          let end = src.indexOf("\n", i);
          if (end < 0) end = n;
          let line = src.slice(i, end).replace(/\r$/, "");
          if (strip) line = line.replace(/^\t+/, "");
          i = end + 1;
          if (line === delim) break;
          lines.push(line);
        }
        target.push(lines.join("\n"));
      }
      pending = [];
    } else if (c === " " || c === "\t" || c === "\r") {
      endWord();
      i++;
    } else if (c === "#" && !inWord) {
      while (i < n && src[i] !== "\n") i++;
    } else if (c === "$" && src[i + 1] === "(" && src[i + 2] === "(") {
      inWord = true;
      cur += "$";
      i++;
      skipArithmetic();
    } else if (c === "(" && src[i + 1] === "(") {
      skipArithmetic();
    } else if (c === "|") {
      endSegment();
      if (src[i + 1] === "|") {
        i += 2; // `||`
      } else {
        nextPiped = true;
        i++;
      }
    } else if (c === "`") {
      endSegment(true); // バッククォートの置換結果が、直前のコマンドの引数になりうる
      i++;
    } else if (c === ";" || c === "(" || c === ")") {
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
      pending.push({ delim, strip, target: bodies });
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
 * @param {{path: string|null, reason?: string}} startDir 最初の作業ディレクトリ
 * @param {number} depth `bash -c` やヒアドキュメントなどの入れ子の深さ
 */
function checkCommand(command, startDir, depth) {
  if (depth > 3) block("コマンドの入れ子が深すぎて判定できないため止めます。");
  let dir = startDir;
  for (const seg of tokenize(command)) {
    const words = stripPrefix(seg.words);
    if (words.length === 0) continue;
    const head = baseName(words[0]);

    // 前置きが何であっても `gh ... pr merge` は止める
    for (let k = 0; k < words.length; k++) {
      if (baseName(words[k]) !== "gh") continue;
      for (let m = k + 1; m + 1 < words.length; m++) {
        if (words[m] === "pr" && words[m + 1] === "merge") {
          block("PR のマージはユーザーが行います。PR を出したところで止めてください。");
        }
      }
    }

    if (head === "cd" || head === "pushd") {
      dir = moveDir(dir, words[1]);
    } else if (head === "git") {
      checkGit(words.slice(1), dir, seg.expands);
    } else if (SHELLS.includes(head)) {
      // `bash -c "..."` (`-lc` など束ねたものも) の中身を検査する
      const k = words.findIndex((w, idx) => idx > 0 && /^-[a-zA-Z]*c[a-zA-Z]*$/.test(w));
      if (k >= 0 && words[k + 1] !== undefined) {
        checkCommand(words[k + 1], dir, depth + 1);
      } else if (seg.pipedIn) {
        block("パイプでシェルに渡す内容は判定できないため止めます。コマンドを直接書いてください。");
      }
      for (const body of seg.bodies) checkCommand(body, dir, depth + 1); // `bash <<EOF` の本文
    } else if (head === "eval") {
      checkCommand(words.slice(1).join(" "), dir, depth + 1);
      for (const body of seg.bodies) checkCommand(body, dir, depth + 1);
    } else if (head === "source" || head === ".") {
      for (const body of seg.bodies) checkCommand(body, dir, depth + 1);
    } else if (UNKNOWN_WRAPPERS.includes(head)) {
      // 引数の読み方がわからない前置き。git が現れたら、その後ろを git の引数として検査する
      const k = words.findIndex((w) => baseName(w) === "git");
      if (k >= 0) checkGit(words.slice(k + 1), dir, seg.expands);
    }
  }
}

/**
 * `git` の引数 (git の後ろ) を検査する。
 * `-C <パス>` は、そのパスの作業ツリーのブランチで判定する。
 * @param {string[]} args `git` を除いた語の配列
 * @param {{path: string|null, reason?: string}} dir 作業ディレクトリ (`cd` の結果を含む)
 * @param {boolean} expands 引数の直後にバッククォートがあり、置換結果が引数に加わるか
 */
function checkGit(args, dir, expands) {
  let workDir = dir;
  let i = 0;
  // サブコマンドの前のグローバルオプションを読む
  for (; i < args.length && args[i].startsWith("-"); i++) {
    const a = args[i];
    if (a === "-C") {
      if (args[i + 1] === undefined) break;
      workDir = moveDir(workDir, args[i + 1]);
      i++;
    } else if (a.startsWith("-C") && !a.startsWith("--")) {
      workDir = moveDir(workDir, a.slice(2)); // `-Cfoo` (値が直付け)
    } else if (a === "-c" || a === "--namespace" || a === "--exec-path") {
      i++; // 値を 1 つ取るオプション (`-ccore.x=y` と `--exec-path=...` は直付けなので読み飛ばすだけ)
    } else if (/^--(git-dir|work-tree)\b/.test(a)) {
      block("`--git-dir` / `--work-tree` はブランチを判定できません。`cd <パス> &&` で作業ツリーに移動して実行してください。");
    }
  }
  const sub = args[i];
  const rest = args.slice(i + 1);
  if (sub === undefined) {
    if (expands) block("git のサブコマンドがコマンド置換で書かれているため判定できません。サブコマンドは直接書いてください。");
    return;
  }
  if (/[$`]/.test(sub)) {
    block("git のサブコマンドが変数やコマンド置換で書かれているため判定できません。サブコマンドは直接書いてください。");
  }

  if (sub === "push") {
    if (rest.some((a) => /^--force/.test(a) || /^-[a-zA-Z]*f[a-zA-Z]*$/.test(a) || a.startsWith("+"))) {
      block("force push は禁止です。");
    }
    // `git push origin main` / `HEAD:main` / main ブランチ上での引数なし push を止める
    if (rest.some((a) => /^(\S+:)?(refs\/heads\/)?main$/.test(a)) || branchOrBlock(workDir) === "main") {
      block("main へ直接 push しないでください。ブランチを push して PR を出してください。");
    }
  } else if (sub === "add") {
    if (rest.some((a) => a === "--force" || /^-[a-zA-Z]*f[a-zA-Z]*$/.test(a))) {
      block("git add -f は禁止です。.gitignore で除外しているもの (企画書の docx など) はコミットしません。");
    }
  } else if (sub === "commit") {
    if (branchOrBlock(workDir) === "main") {
      block("main に直接コミットしないでください。`<タグ>/<Issue番号>-<内容>` のブランチを切ってください。");
    }
  }
}

main();
