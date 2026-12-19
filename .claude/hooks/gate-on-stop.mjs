// Stop / SubagentStop フック: Assets/Scripts か Tools に変更があり、その状態でまだゲートを通していなければ
// Tools/gate.sh を実行する。失敗したら終了コード 2 で Claude に作業を続けさせる。
// 通過した状態の指紋を .claude/.gate-pass に記録し、同じ状態では再実行しない。
import { execFileSync, spawnSync } from "node:child_process";
import { createHash } from "node:crypto";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const input = JSON.parse(readFileSync(0, "utf8") || "{}");
// フックで続けさせた直後の Stop では、無限ループを避けるため再度止めない
if (input.stop_hook_active) process.exit(0);

// サブエージェントは worktree (別の作業ツリー) で動くことがあるので、フックが呼ばれた場所のリポジトリを対象にする
const cwd = input.cwd || process.env.CLAUDE_PROJECT_DIR || process.cwd();
let root;
try {
  root = execFileSync("git", ["rev-parse", "--show-toplevel"], { cwd, encoding: "utf8" }).trim();
} catch {
  process.exit(0); // git の管理下でなければ何もしない
}
const watched = ["Assets/Scripts", "Tools"];
const git = (...args) => execFileSync("git", args, { cwd: root, encoding: "utf8" });

let base;
try {
  base = git("merge-base", "HEAD", "origin/main").trim();
} catch {
  base = "HEAD";
}

// main との差分 + 未コミットの変更 + 未追跡ファイルの一覧で、今の状態を表す
const changed = git("diff", "--name-only", base, "--", ...watched).trim();
const untracked = git("ls-files", "--others", "--exclude-standard", "--", ...watched).trim();
if (!changed && !untracked) process.exit(0);

const fingerprint = createHash("sha256")
  .update(git("diff", base, "--", ...watched))
  .update(untracked)
  .update(
    untracked
      .split("\n")
      .filter(Boolean)
      .map((f) => {
        try {
          return readFileSync(join(root, f));
        } catch {
          return "";
        }
      })
      .join("\0"),
  )
  .digest("hex");

const passFile = join(root, ".claude", ".gate-pass");
if (existsSync(passFile) && readFileSync(passFile, "utf8").trim() === fingerprint) process.exit(0);

const result = spawnSync("bash", ["Tools/gate.sh"], { cwd: root, encoding: "utf8" });
if (result.status === 0) {
  writeFileSync(passFile, fingerprint);
  process.exit(0);
}

const output = `${result.stdout ?? ""}${result.stderr ?? ""}`.split("\n").slice(-40).join("\n");
process.stderr.write(
  `[gate] Tools/gate.sh が失敗しました。原因を直してからゲートを通してください。\n${output}\n`,
);
process.exit(2);
