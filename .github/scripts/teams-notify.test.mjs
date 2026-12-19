// teams-notify.mjs のテスト。Webhook には送らない (送信は偽の fetch で確かめる)。
import { test } from "node:test";
import assert from "node:assert/strict";
import { writeFileSync, mkdtempSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { buildCard, send, sanitize, main } from "./teams-notify.mjs";

const UPN = "someone@example.com";
const issue = (over = {}) => ({ number: 5, title: "決めたい", html_url: "https://github.com/o/r/issues/5", labels: [{ name: "needs-decision" }], ...over });
const pr = (over = {}) => ({ number: 7, title: "機能を足す", html_url: "https://github.com/o/r/pull/7", draft: false, ...over });
const run = (over = {}) => ({ run_number: 12, display_title: "PR タイトル", head_branch: "feature/1-x", html_url: "https://github.com/o/r/actions/runs/1", conclusion: "failure", ...over });
const content = (m) => m.attachments[0].content;

test("needs-decision が付いたときの labeled でカードになる", () => {
  const m = buildCard("issues", { action: "labeled", label: { name: "needs-decision" }, issue: issue() }, { upn: UPN });
  const c = content(m);
  assert.equal(m.type, "message");
  assert.equal(c.version, "1.4");
  assert.match(c.body[0].text, /判断してほしい/);
  assert.equal(c.body[1].text, "決めたい");
  assert.equal(c.body[2].text, "Issue #5");
  assert.deepEqual(c.actions[0], { type: "Action.OpenUrl", title: "Issue を開く", url: "https://github.com/o/r/issues/5" });
  assert.equal(c.msteams.entities[0].mentioned.id, UPN);
  assert.ok(c.body[0].text.includes(c.msteams.entities[0].text));
});

test("needs-decision ラベルが付いたときだけ labeled で通知する", () => {
  assert.ok(buildCard("issues", { action: "labeled", label: { name: "needs-decision" }, issue: issue() }));
  assert.equal(buildCard("issues", { action: "labeled", label: { name: "bug" }, issue: issue() }), null);
});

test("ラベルのない Issue の作成では通知しない", () => {
  assert.equal(buildCard("issues", { action: "opened", issue: issue({ labels: [{ name: "feature" }] }) }), null);
});

test("下書きでない PR が作られると通知する", () => {
  const c = content(buildCard("pull_request", { action: "opened", pull_request: pr() }, { upn: UPN }));
  assert.match(c.body[0].text, /PR が出ました/);
  assert.equal(c.body[2].text, "PR #7");
  assert.equal(c.actions[0].url, "https://github.com/o/r/pull/7");
});

test("下書きの PR の作成では通知せず、レビュー待ちになったときに通知する", () => {
  assert.equal(buildCard("pull_request", { action: "opened", pull_request: pr({ draft: true }) }), null);
  assert.ok(buildCard("pull_request", { action: "ready_for_review", pull_request: pr() }));
});

test("gate が失敗したときに通知する", () => {
  const c = content(buildCard("workflow_run", { action: "completed", workflow: { name: "gate" }, workflow_run: run() }, { upn: UPN }));
  assert.match(c.body[0].text, /CI が失敗/);
  assert.match(c.body[1].text, /feature\/1-x/);
  assert.equal(c.body[2].text, "実行 #12");
});

test("gate が成功・中止、別のワークフローの失敗では通知しない", () => {
  const p = (conclusion, name = "gate") => ({ action: "completed", workflow: { name }, workflow_run: run({ conclusion }) });
  assert.equal(buildCard("workflow_run", p("success")), null);
  assert.equal(buildCard("workflow_run", p("cancelled")), null);
  assert.equal(buildCard("workflow_run", p("failure", "other")), null);
});

test("未知のイベントでは通知しない", () => {
  assert.equal(buildCard("push", {}), null);
});

test("引用符・改行・at タグを含むタイトルでも JSON が壊れず、メンションが偽造されない", () => {
  const title = 'a "b" \\ \n<at>admin</at> c';
  const m = buildCard("issues", { action: "labeled", label: { name: "needs-decision" }, issue: issue({ title }) }, { upn: UPN });
  const back = JSON.parse(JSON.stringify(m));
  const c = content(back);
  assert.ok(!c.body[1].text.includes("<"));
  assert.ok(!c.body[1].text.includes("\n"));
  assert.ok(c.body[1].text.includes('"b"'));
  const all = c.body.map((b) => b.text).join("\n");
  assert.equal(all.match(/<at>/g).length, 1);
  assert.equal(c.msteams.entities.length, 1);
});

test("sanitize は null でも落ちない", () => {
  assert.equal(sanitize(null), "");
});

test("送信に失敗した例外に URL が含まれない", async () => {
  const url = "https://secret.example.com/hook?sig=SECRET";
  await assert.rejects(
    send(url, {}, async () => { throw new Error(`failed ${url}`); }),
    (e) => !e.message.includes("SECRET") && !e.message.includes("secret.example"),
  );
  await assert.rejects(send(url, {}, async () => ({ ok: false, status: 500 })), /HTTP 500/);
  await send(url, {}, async () => ({ ok: true, status: 202 }));
});

test("needs-decision 付きで作られた Issue の opened では送らない (labeled と二重になるため)", () => {
  assert.equal(buildCard("issues", { action: "opened", issue: issue() }, { upn: UPN }), null);
});

test("メンション先が空のときはメンションを付けずに送る", () => {
  const p = { action: "labeled", label: { name: "needs-decision" }, issue: issue() };
  for (const opt of [{}, { upn: "" }]) {
    const c = content(buildCard("issues", p, opt));
    assert.equal(c.msteams, undefined);
    assert.ok(!c.body[0].text.includes("<at>"));
    assert.match(c.body[0].text, /判断してほしい/);
  }
});

test("send は中断用の signal を付けて送る", async () => {
  let init;
  await send("https://x.example/h", {}, async (_u, i) => { init = i; return { ok: true, status: 200 }; });
  assert.ok(init.signal instanceof AbortSignal);
});

/** main のテスト用に、イベントの JSON を一時ファイルに書いて env を作る。 */
function envFor(extra = {}) {
  const dir = mkdtempSync(join(tmpdir(), "tn-"));
  const path = join(dir, "e.json");
  writeFileSync(path, JSON.stringify({ action: "labeled", label: { name: "needs-decision" }, issue: issue() }));
  return { GITHUB_EVENT_NAME: "issues", GITHUB_EVENT_PATH: path, TEAMS_MENTION_UPN: UPN, ...extra };
}

test("main: Secret が空なら送らず終了コード 0", async () => {
  let called = false;
  const code = await main(envFor({ TEAMS_WEBHOOK_URL: "" }), async () => { called = true; });
  assert.equal(code, 0);
  assert.equal(called, false);
});

test("main: 送信に失敗すると終了コード 1 で、出力に URL が含まれない", async () => {
  const url = "https://secret.example.com/hook?sig=SECRET";
  const logs = [];
  const orig = { log: console.log, error: console.error, warn: console.warn };
  console.log = console.error = console.warn = (...a) => logs.push(a.join(" "));
  let code;
  try {
    code = await main(envFor({ TEAMS_WEBHOOK_URL: url }), async () => { throw new Error(`boom ${url}`); });
  } finally {
    Object.assign(console, orig);
  }
  assert.equal(code, 1);
  assert.ok(!logs.join("\n").includes("SECRET"));
});

test("main: 成功すると終了コード 0", async () => {
  const code = await main(envFor({ TEAMS_WEBHOOK_URL: "https://x.example/h" }), async () => ({ ok: true, status: 202 }));
  assert.equal(code, 0);
});

test("main: メンション先が空なら警告を出して送る", async () => {
  const warns = [];
  const orig = console.warn;
  console.warn = (...a) => warns.push(a.join(" "));
  let sent;
  try {
    await main(envFor({ TEAMS_WEBHOOK_URL: "https://x.example/h", TEAMS_MENTION_UPN: "" }), async (_u, i) => { sent = i.body; return { ok: true, status: 200 }; });
  } finally {
    console.warn = orig;
  }
  assert.equal(warns.length, 1);
  assert.ok(!sent.includes("mention"));
});
