// PreToolUse(Bash) フック: 開発ルールに反する git / gh 操作を止める。
// 終了コード 2 で止め、stderr の内容が Claude に伝わる。
import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";

const input = JSON.parse(readFileSync(0, "utf8"));
const command = String(input?.tool_input?.command ?? "");

function currentBranch() {
  try {
    return execFileSync("git", ["branch", "--show-current"], {
      cwd: input.cwd || process.cwd(),
      encoding: "utf8",
    }).trim();
  } catch {
    return "";
  }
}

function block(reason) {
  process.stderr.write(`[guard] ${reason}\n`);
  process.exit(2);
}

// 1つのコマンドに && や ; で複数つないでいる場合も見る
const parts = command.split(/&&|\|\||;|\n/).map((s) => s.trim());

for (const part of parts) {
  if (/^gh\s+pr\s+merge\b/.test(part)) {
    block("PR のマージはユーザーが行います。PR を出したところで止めてください。");
  }
  if (/^git\s+push\b/.test(part) && /(\s--force\b|\s-f\b|\s--force-with-lease\b|\s\+)/.test(part)) {
    block("force push は禁止です。");
  }
  // `git push origin main` / `HEAD:main` / main ブランチ上での引数なし push を止める
  if (/^git\s+push\b/.test(part) && (/\s(\S+:)?main(\s|$)/.test(part) || currentBranch() === "main")) {
    block("main へ直接 push しないでください。ブランチを push して PR を出してください。");
  }
  if (/^git\s+add\b/.test(part) && /\s(-f|--force)\b/.test(part)) {
    block("git add -f は禁止です。.gitignore で除外しているもの (企画書の docx など) はコミットしません。");
  }
  if (/^git\s+commit\b/.test(part) && currentBranch() === "main") {
    block("main に直接コミットしないでください。`<タグ>/<Issue番号>-<内容>` のブランチを切ってください。");
  }
}
process.exit(0);
