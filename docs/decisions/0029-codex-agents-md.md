# 0029 決まりは AGENTS.md を正にして CLAUDE.md から読み込み、スキルは .agents/skills を正にして .claude/skills へ写す

- 日付: 2026-12-30
- Issue: #128
- 状態: 決定

## 問題

Claude Code だけでなく Codex でも、このリポジトリで作業できるようにしたい。
Codex はリポジトリの `AGENTS.md` を決まりとして読み、スキルは `.agents/skills/<名前>/SKILL.md` から読む。Claude Code は `CLAUDE.md` と `.claude/skills` を読む。
決まりとスキルの置き場を決める必要があった。

## 選択肢

### A. AGENTS.md と .agents/skills を正にする (選択)

- 内容: 決まりの本文を `AGENTS.md` に置き、`CLAUDE.md` は先頭で `@AGENTS.md` を読み込んで Claude Code だけのこと (フック、サブエージェント) を書く。スキルは `.agents/skills` を正にし、`Tools/sync-skills.sh` で `.claude/skills` へ写して、写した側も git に入れる。ゲートが差を検出する。
- よい点: 決まりとスキルの本文が 1 か所にあり、2 つのツールで食い違わない。Claude Code で読む決まりの中身は変わらない。
- 気になる点: スキルを直したあとに写す手間がある (忘れるとゲートが失敗して気づける)。`.claude/skills` に同じ内容が重複して入る。

### B. AGENTS.md は案内だけにして、本文は CLAUDE.md に置く

- 内容: `AGENTS.md` には「`CLAUDE.md` を読む」とだけ書く。
- よい点: 今の文書をほとんど動かさずに済む。
- 気になる点: Codex は案内先のファイルを読み込まないので、読み忘れると決まりが効かない。

### C. シンボリックリンクにする

- 内容: `AGENTS.md` と `.claude/skills` を、もう一方へのシンボリックリンクにする。
- よい点: 写す手間がなく、本文が 1 つで済む。
- 気になる点: Windows と Git のシンボリックリンクの扱いが環境で変わり、クローンしたときに壊れることがある。Claude Code だけのことを分けて書けない。

### D. .claude/skills を正にする

- 内容: スキルは今の場所のままにし、Codex 用に `.agents/skills` へ写す。
- よい点: 今の置き場が変わらない。
- 気になる点: Codex が標準で読む場所のほうが共通の正になるほうが自然で、ユーザーが A を選んだ。

## 決定

A を選んだ (ユーザーの判断)。

## 影響

- 決まりは `AGENTS.md` に書く。`CLAUDE.md` には Claude Code だけのこと (サブエージェント、スキルの写し方、フック) だけを書く。
- スキルは `.agents/skills` を編集し、`Tools/sync-skills.sh` で `.claude/skills` へ写して一緒にコミットする。`Tools/gate.sh` が `Tools/sync-skills.sh --check` で差を検出する。
- Codex ではフックとサブエージェントが動かないので、`AGENTS.md` の「Codex で作業するとき」に自分で守ることと道具の名前の読み替えを書いた。
- `.claude/agents` の文書にある「CLAUDE.md の ...」は、`CLAUDE.md` が `AGENTS.md` を読み込むので、今の指し先で通じる。
