// 対応が必要な出来事 (判断待ちの Issue・PR・CI の失敗) を Teams の Webhook に Adaptive Card で通知する。
// docs/decisions/0005-teams-mention.md を参照。Node.js の標準機能だけで動く。
//   環境変数: GITHUB_EVENT_NAME, GITHUB_EVENT_PATH (GitHub Actions が設定する)
//             TEAMS_WEBHOOK_URL (空なら何もしない), TEAMS_MENTION_UPN (メンション先), DRY_RUN=1 (送らずに JSON を出力)
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

/** 判断待ちを表すラベル。 */
export const DECISION_LABEL = "needs-decision";
/** CI の失敗を通知する対象のワークフロー名 (.github/workflows/gate.yml)。 */
export const GATE_WORKFLOW = "gate";
/** メンションの表示名。 */
export const MENTION_NAME = "surarinko8";

/**
 * 入力 (タイトルなど) を Adaptive Card に載せられる形にする。
 * `<at>` のようなタグで偽のメンションを作られないよう、山括弧を全角にする。改行は空白にまとめる。
 * @param {unknown} text 元の文字列
 * @returns {string} 無害化した文字列
 */
export function sanitize(text) {
  return String(text ?? "")
    .replace(/[\r\n\t]+/g, " ")
    .replace(/</g, "＜")
    .replace(/>/g, "＞")
    .trim();
}

/**
 * イベントから、通知する内容 (見出し・タイトル・番号・リンク) を取り出す。
 * 通知の対象外なら null を返す。
 * @param {string} eventName GitHub のイベント名
 * @param {any} payload イベントの JSON
 * @returns {{heading:string, title:string, number:string, url:string, buttonTitle:string}|null}
 */
export function describeEvent(eventName, payload) {
  const action = payload?.action;
  if (eventName === "issues") {
    const issue = payload.issue;
    // ラベル付きで作られた Issue では、GitHub が opened に加えてラベルごとに labeled も発行する。
    // 二重に届かないよう、labeled で付いたラベルが needs-decision のときだけ通知する (docs/decisions/0005)
    if (action !== "labeled" || payload.label?.name !== DECISION_LABEL) return null;
    return { heading: "判断してほしいことがあります", title: issue.title, number: `Issue #${issue.number}`, url: issue.html_url, buttonTitle: "Issue を開く" };
  }
  if (eventName === "pull_request") {
    const pr = payload.pull_request;
    // 下書きの PR は対象外。下書きから ready_for_review になったときに通知する
    const target = (action === "opened" && !pr?.draft) || action === "ready_for_review";
    if (!target) return null;
    return { heading: "PR が出ました", title: pr.title, number: `PR #${pr.number}`, url: pr.html_url, buttonTitle: "PR を開く" };
  }
  if (eventName === "workflow_run") {
    const run = payload.workflow_run;
    if (action !== "completed" || run?.conclusion !== "failure" || payload.workflow?.name !== GATE_WORKFLOW) return null;
    const title = run.display_title ?? run.name ?? GATE_WORKFLOW;
    return { heading: "CI が失敗しました", title: `${title} (${run.head_branch ?? ""})`, number: `実行 #${run.run_number}`, url: run.html_url, buttonTitle: "実行を開く" };
  }
  return null;
}

/**
 * 通知するイベントから、Teams に送るメッセージ (Adaptive Card) を組み立てる。純粋な関数で、送信はしない。
 * @param {string} eventName GitHub のイベント名
 * @param {any} payload イベントの JSON
 * @param {{upn?:string}} options メンション先の UPN
 * @returns {object|null} 送る JSON。対象外のイベントなら null
 */
export function buildCard(eventName, payload, options = {}) {
  const info = describeEvent(eventName, payload);
  if (!info) return null;
  const mentionText = `<at>${MENTION_NAME}</at>`;
  // メンション先が分からないときに <at> だけ付けると表示が崩れるので、メンションごと外す
  const mention = Boolean(options.upn);
  const content = {
    $schema: "http://adaptivecards.io/schemas/adaptive-card.json",
    type: "AdaptiveCard",
    version: "1.4",
    body: [
      { type: "TextBlock", text: mention ? `${mentionText} ${info.heading}` : info.heading, weight: "Bolder", size: "Medium", wrap: true },
      { type: "TextBlock", text: sanitize(info.title), wrap: true },
      { type: "TextBlock", text: sanitize(info.number), isSubtle: true, spacing: "None" },
    ],
    actions: [{ type: "Action.OpenUrl", title: info.buttonTitle, url: info.url }],
  };
  if (mention) {
    content.msteams = { entities: [{ type: "mention", text: mentionText, mentioned: { id: options.upn, name: MENTION_NAME } }] };
  }
  return { type: "message", attachments: [{ contentType: "application/vnd.microsoft.card.adaptive", content }] };
}

/**
 * Webhook にメッセージを送る。15 秒で打ち切る。失敗・タイムアウトの例外には URL を含めない (ログに出さないため)。
 * @param {string} url Webhook の URL
 * @param {object} message 送る JSON
 * @param {typeof fetch} fetchImpl 送信に使う関数 (テストで差し替える)
 * @returns {Promise<void>}
 */
export async function send(url, message, fetchImpl = fetch) {
  let res;
  try {
    res = await fetchImpl(url, { method: "POST", headers: { "Content-Type": "application/json" }, signal: AbortSignal.timeout(15000), body: JSON.stringify(message) });
  } catch {
    // 元の例外のメッセージに URL が入ることがあるので、内容を捨てる
    throw new Error("Teams への送信に失敗しました (接続エラー)");
  }
  if (!res.ok) throw new Error(`Teams への送信に失敗しました (HTTP ${res.status})`);
}

/**
 * 環境変数とイベントの JSON を読んで、カードを組み立てて送る。
 * @param {Record<string,string|undefined>} env 環境変数
 * @param {typeof fetch} fetchImpl 送信に使う関数 (テストで差し替える)
 * @returns {Promise<number>} 終了コード
 */
export async function main(env = process.env, fetchImpl = fetch) {
  const url = env.TEAMS_WEBHOOK_URL ?? "";
  const dryRun = env.DRY_RUN === "1";
  // fork などで Secret がないときは、何もせずに成功で終わる
  if (!url && !dryRun) {
    console.log("TEAMS_WEBHOOK_URL が未設定のため通知しません");
    return 0;
  }
  const payload = JSON.parse(readFileSync(env.GITHUB_EVENT_PATH, "utf8"));
  const card = buildCard(env.GITHUB_EVENT_NAME, payload, { upn: env.TEAMS_MENTION_UPN });
  if (!card) {
    console.log("通知の対象外のイベントです");
    return 0;
  }
  if (!env.TEAMS_MENTION_UPN) console.warn("TEAMS_MENTION_UPN が未設定のため、メンションなしで通知します");
  if (dryRun) {
    console.log(JSON.stringify(card, null, 2));
    return 0;
  }
  try {
    await send(url, card, fetchImpl);
  } catch (e) {
    console.error(e.message);
    return 1;
  }
  console.log("通知しました");
  return 0;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  process.exitCode = await main();
}
