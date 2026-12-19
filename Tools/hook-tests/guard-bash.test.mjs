// guard-bash.mjs のテスト。`node --test Tools/hook-tests` で実行する。
// 一時ディレクトリに git リポジトリ (main) と worktree (feature) を作り、
// フックへ入力の JSON を標準入力で渡して、終了コード (0: 通す / 2: 止める) を確かめる。
import { test, before, after } from "node:test";
import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, realpathSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const hook = join(dirname(fileURLToPath(import.meta.url)), "../../.claude/hooks/guard-bash.mjs");

let root; // 一時ディレクトリ (日本語と空白を含む)
let mainDir; // main ブランチの作業ツリー
let featureDir; // feature ブランチの worktree
let otherDir; // 作業ツリーでも何でもないディレクトリ

/** テスト用の git を実行する。ユーザー設定に依存しないよう、名前と設定を渡す。 */
function git(cwd, ...args) {
  execFileSync("git", ["-c", "user.name=t", "-c", "user.email=t@example.com", "-c", "init.defaultBranch=main", ...args], {
    cwd,
    stdio: "pipe",
  });
}

/** Windows の Git Bash 風のパス (C:/...) に揃える。bash から渡すパスの書き方に合わせる。 */
function slash(p) {
  return p.replaceAll("\\", "/");
}

before(() => {
  root = realpathSync(mkdtempSync(join(tmpdir(), "ガード テスト-")));
  mainDir = join(root, "メイン 作業ツリー");
  featureDir = join(root, "worktrees", "機能 feature");
  otherDir = join(root, "other");
  mkdirSync(mainDir, { recursive: true });
  mkdirSync(otherDir, { recursive: true });
  git(mainDir, "init", "-q");
  git(mainDir, "commit", "-q", "--allow-empty", "-m", "init");
  git(mainDir, "worktree", "add", "-q", "-b", "feature", featureDir, "main");
});

after(() => {
  rmSync(root, { recursive: true, force: true });
});

/** フックを実行して終了コードと stderr を返す。 */
function run(cwd, command) {
  const r = spawnSync("node", [hook], {
    input: JSON.stringify({ cwd, tool_input: { command } }),
    encoding: "utf8",
  });
  return { code: r.status, stderr: r.stderr };
}

/** 通ることを確かめる。 */
function allowed(cwd, command) {
  const r = run(cwd, command);
  assert.equal(r.code, 0, `通るはずが止まった: ${command}\n${r.stderr}`);
}

/** 止まることを確かめる。 */
function blocked(cwd, command) {
  const r = run(cwd, command);
  assert.equal(r.code, 2, `止まるはずが通った: ${command}`);
  assert.match(r.stderr, /\[guard\]/);
}

test("cwd のブランチで判定する (従来どおり)", () => {
  blocked(mainDir, 'git commit -m "x"');
  allowed(featureDir, 'git commit -m "x"');
  blocked(mainDir, "git push");
  allowed(featureDir, "git push -u origin HEAD");
});

test("cd <パス> && git commit は <パス> のブランチで判定する", () => {
  allowed(mainDir, `cd "${slash(featureDir)}" && git commit -m "x"`);
  blocked(featureDir, `cd "${slash(mainDir)}" && git commit -m "x"`);
  allowed(otherDir, `cd '${slash(featureDir)}' && git add a && git commit -m x`);
  blocked(otherDir, `cd "${slash(mainDir)}"; git commit -m x`);
});

test("cd の相対パスは入力の cwd を基準にする", () => {
  allowed(join(root, "worktrees"), 'cd "機能 feature" && git commit -m x');
  blocked(featureDir, "cd .. && cd .. && cd 'メイン 作業ツリー' && git commit -m x");
});

test("パスに空白がある場合も、引用符なしのエスケープで判定できる", () => {
  allowed(mainDir, `cd ${slash(featureDir).replaceAll(" ", "\\ ")} && git commit -m x`);
});

test("git -C <パス> は <パス> のブランチで判定する", () => {
  blocked(featureDir, `git -C "${slash(mainDir)}" commit -m x`);
  blocked(featureDir, `git -C "${slash(mainDir)}" push`);
  blocked(featureDir, `git -C "${slash(mainDir)}" push origin HEAD:main`);
  allowed(mainDir, `git -C "${slash(featureDir)}" commit -m x`);
  allowed(mainDir, `git -C "${slash(featureDir)}" push -u origin HEAD`);
  allowed(otherDir, `git -C '${slash(featureDir)}' commit -m x`);
});

test("git -C の相対パスは cwd を基準にする", () => {
  allowed(join(root, "worktrees"), 'git -C "機能 feature" commit -m x');
  blocked(join(root, "worktrees"), 'git -C "../メイン 作業ツリー" commit -m x');
});

test("他のオプションが前にあっても判定できる", () => {
  blocked(featureDir, `git -c core.quotepath=off -C "${slash(mainDir)}" --no-pager commit -m x`);
});

test("判定できない --git-dir / --work-tree は止める", () => {
  blocked(featureDir, "git --git-dir=foo commit -m x");
  blocked(featureDir, "git --work-tree foo commit -m x");
});

test("ヒアドキュメントの本文は判定しない", () => {
  allowed(mainDir, "cat > note.md <<'EOF'\ngit commit -m x\ngit push origin main\ngh pr merge 3\nEOF");
  allowed(mainDir, 'gh issue create --body-file - <<EOF\n説明: git commit と git push --force について\nEOF');
  allowed(mainDir, "cat <<-'END'\n\tgit commit\n\tEND\necho done");
});

test("ヒアドキュメントの後ろのコマンドは判定する", () => {
  blocked(mainDir, "cat <<'EOF' > a.txt\nhello\nEOF\ngit commit -m x");
  blocked(mainDir, "git commit -F - <<'EOF'\nmessage\nEOF");
  allowed(featureDir, "git commit -F - <<'EOF'\nmessage\nEOF");
});

test("引用符の中の文字列は判定しない", () => {
  allowed(mainDir, 'echo "git commit -m x"');
  allowed(mainDir, "echo 'gh pr merge 1 && git push origin main'");
  allowed(mainDir, 'gh issue comment 1 --body "git push --force は禁止; git add -f も禁止"');
  allowed(mainDir, "grep 'git commit' README.md");
});

test("引用符の外の && ; | の後ろは判定する", () => {
  blocked(mainDir, 'echo "ok" && git commit -m x');
  blocked(mainDir, "echo ok; git commit -m x");
  blocked(mainDir, "echo ok | git commit -F -");
  blocked(mainDir, "echo ok\ngit commit -m x");
  blocked(mainDir, "(git commit -m x)");
});

test("bash -c や eval の中身も判定する", () => {
  blocked(mainDir, `bash -c "git commit -m x"`);
  blocked(mainDir, `eval 'git commit -m x'`);
  allowed(featureDir, `bash -c "git commit -m x"`);
});

test("環境変数の指定が前にあっても判定する", () => {
  blocked(mainDir, "GIT_EDITOR=true git commit -m x");
});

test("gh pr merge を止める", () => {
  blocked(featureDir, "gh pr merge 3");
  blocked(featureDir, "gh pr merge 3 --squash");
  blocked(featureDir, "echo a && gh pr merge 3");
  allowed(featureDir, "gh pr view 3");
});

test("force push を止める", () => {
  blocked(featureDir, "git push --force origin feature");
  blocked(featureDir, "git push -f origin feature");
  blocked(featureDir, "git push --force-with-lease origin feature");
  blocked(featureDir, "git push origin +feature");
});

test("main への push を止める", () => {
  blocked(featureDir, "git push origin main");
  blocked(featureDir, "git push origin HEAD:main");
  blocked(featureDir, "git push -u origin main");
  allowed(featureDir, "git push -u origin feature");
  allowed(featureDir, "git push origin main-fix");
});

test("git add -f を止める", () => {
  blocked(featureDir, "git add -f a.docx");
  blocked(featureDir, "git add --force a.docx");
  allowed(featureDir, "git add a.cs b.cs");
});

test("main へのコミットを止める", () => {
  blocked(mainDir, "git commit -m x");
  blocked(mainDir, "git commit --amend");
  allowed(mainDir, "git status && git log --oneline");
});

test("git 以外のコマンドや空のコマンドは通す", () => {
  allowed(mainDir, "ls -la");
  allowed(mainDir, "");
  allowed(mainDir, "dotnet test Chess.Tools.slnx");
});

test("リダイレクトの & を区切りと間違えない", () => {
  allowed(featureDir, "Tools/gate.sh 2>&1 | tail -5 && git commit -m x");
  blocked(mainDir, "Tools/gate.sh 2>&1 | tail -5 && git commit -m x");
});

/** フックに生の文字列を標準入力で渡す (壊れた JSON のテスト用)。 */
function runRaw(raw) {
  return spawnSync("node", [hook], { input: raw, encoding: "utf8" });
}

test("壊れた入力は例外で落とさず、終了コード 2 で止める", () => {
  assert.equal(runRaw("{ not json").status, 2);
  assert.equal(runRaw("").status, 2);
  assert.equal(runRaw("null").status, 2);
});

test("cd の先を追跡できないときは commit / push を止める", () => {
  blocked(featureDir, "d=.; cd $d && git commit -m x");
  blocked(featureDir, 'cd "$HOME" && git commit -m x');
  blocked(featureDir, "cd ~ && git commit -m x");
  blocked(featureDir, "cd 存在しない-dir && git commit -m x");
  blocked(featureDir, "cd && git push -u origin HEAD");
  blocked(featureDir, "cd - && git commit -m x");
  blocked(featureDir, `cd ${slash(featureDir).replaceAll(" ", "\\ ")}/存在しない && git commit -m x`);
  blocked(featureDir, "cd $d; cd sub && git commit -m x");
});

test("git -C の先を追跡できないときは止める", () => {
  blocked(featureDir, 'git -C "$d" commit -m x');
  blocked(featureDir, "git -C ~/x push -u origin HEAD");
  blocked(featureDir, "git -C 存在しない commit -m x");
  blocked(otherDir, "git -C . commit -m x"); // other は git リポジトリではない
});

test("追跡できない cd のあとでも、絶対パスの cd で判定を取り戻せる", () => {
  allowed(mainDir, `cd $d; cd "${slash(featureDir)}" && git commit -m x`);
});

test("シェルに渡したヒアドキュメントや -s の本文も判定する", () => {
  blocked(mainDir, "bash <<'EOF'\ngit commit -m x\nEOF");
  blocked(mainDir, "sh -s <<EOF\ngit commit -m x\nEOF");
  blocked(mainDir, "zsh <<EOF\ngit push origin main\nEOF");
  blocked(mainDir, "eval <<EOF\ngit commit -m x\nEOF");
  blocked(mainDir, "source /dev/stdin <<EOF\ngit commit -m x\nEOF");
  blocked(mainDir, ". /dev/stdin <<EOF\ngit commit -m x\nEOF");
  allowed(featureDir, "bash <<'EOF'\ngit commit -m x\nEOF");
  allowed(mainDir, "bash <<'EOF'\necho hello\nEOF");
});

test("パイプでシェルに渡す内容は判定できないので止める", () => {
  blocked(featureDir, "echo 'git commit -m x' | bash");
  blocked(featureDir, "cat script.sh | sh -s");
  allowed(featureDir, "echo hi | grep h");
});

test("算術式の << をヒアドキュメントと誤認しない", () => {
  blocked(mainDir, "echo $((1<<2))\ngit commit -m x");
  blocked(mainDir, "x=$(( 1 << 3 )); git commit -m x");
  blocked(mainDir, "((n = 1<<2))\ngit commit -m x");
  allowed(featureDir, "echo $((1<<2))\ngit commit -m x");
});

test("前置きコマンドとそのオプションを読み飛ばして判定する", () => {
  blocked(mainDir, "env -i git commit -m x");
  blocked(mainDir, "env -u FOO BAR=1 git commit -m x");
  blocked(mainDir, "sudo git commit -m x");
  blocked(mainDir, "sudo -u root git commit -m x");
  blocked(mainDir, "timeout 5 git commit -m x");
  blocked(mainDir, "timeout -s KILL 5 git commit -m x");
  blocked(mainDir, "nice -n 5 git commit -m x");
  blocked(mainDir, "nice git commit -m x");
  blocked(mainDir, "nohup git commit -m x");
  blocked(mainDir, "time git commit -m x");
  blocked(mainDir, "command git commit -m x");
  blocked(mainDir, "echo a | xargs git commit -m");
  blocked(mainDir, "xargs -n1 -I{} git commit -m {}");
  blocked(featureDir, "sudo gh pr merge 3");
  blocked(featureDir, "env -i gh pr merge 3");
  blocked(featureDir, "xargs -n 1 gh pr merge");
  blocked(featureDir, "sudo -u root git push --force");
  allowed(featureDir, "env -i git commit -m x");
  allowed(featureDir, "timeout 5 git commit -m x");
  allowed(mainDir, "sudo apt install curl");
});

test("読み飛ばせない前置きでも、後ろに git / gh が現れたら止める", () => {
  blocked(mainDir, "stdbuf -oL git commit -m x");
  blocked(featureDir, "someunknownwrapper --flag gh pr merge 3");
  allowed(mainDir, "echo git");
});

test("コマンド名は basename で比べ、.exe を除く", () => {
  blocked(mainDir, "/usr/bin/git commit -m x");
  blocked(mainDir, "git.exe commit -m x");
  blocked(mainDir, '"C:\\Program Files\\Git\\cmd\\git.exe" commit -m x');
  blocked(featureDir, "/usr/bin/gh pr merge 3");
  blocked(mainDir, "/bin/bash -c 'git commit -m x'");
  blocked(featureDir, "./git push --force origin x");
});

test("制御構文のキーワードを読み飛ばして判定する", () => {
  blocked(mainDir, "if true; then git commit -m x; fi");
  blocked(mainDir, "for f in a b; do git commit -m x; done");
  blocked(mainDir, "{ git commit -m x; }");
  blocked(mainDir, "! git commit -m x");
  blocked(mainDir, "while true; do git commit -m x; done");
  blocked(mainDir, "if false; then echo a; else git commit -m x; fi");
  blocked(mainDir, "if false; then echo a; elif true; then git commit -m x; fi");
  blocked(mainDir, "until false; do git commit -m x; done");
  allowed(featureDir, "if true; then git commit -m x; fi");
});

test("束ねた -c オプション (bash -lc) の中身も判定する", () => {
  blocked(mainDir, `bash -lc "git commit -m x"`);
  blocked(mainDir, `sh -ec 'git commit -m x'`);
  allowed(featureDir, `bash -lc "git commit -m x"`);
});

test("バッククォートの中も判定する", () => {
  blocked(mainDir, "echo `git commit -m x`");
  allowed(featureDir, "echo `git status`");
});

test("git のサブコマンドが展開される書き方は止める", () => {
  blocked(featureDir, "c=commit; git $c -m x");
  blocked(featureDir, "git $'commit' -m x");
  blocked(featureDir, "git `echo commit` -m x");
  blocked(featureDir, 'git "$c" -m x');
});

test("値が直付けされた git のオプションに対応する", () => {
  blocked(featureDir, `git -C"${slash(mainDir)}" commit -m x`);
  blocked(featureDir, `git -C${slash(mainDir).replaceAll(" ", "\\ ")} commit -m x`);
  blocked(featureDir, "git -ccore.quotepath=off --no-pager -C . commit -m x".replace("-C .", `-C "${slash(mainDir)}"`));
  allowed(mainDir, `git -ccore.quotepath=off -C"${slash(featureDir)}" commit -m x`);
});

test("束ねた -f の git add も止める", () => {
  blocked(featureDir, "git add -fA x");
  blocked(featureDir, "git add -Af x");
  allowed(featureDir, "git add -A x");
});

test("引用符付きの Windows 形式のパスでも判定できる", () => {
  allowed(mainDir, `cd "${featureDir}" && git commit -m x`);
  blocked(featureDir, `cd "${mainDir}" && git commit -m x`);
  blocked(featureDir, `git -C "${mainDir}" commit -m x`);
});
