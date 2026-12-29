# CLAUDE.md

@AGENTS.md

上の AGENTS.md が、エージェント共通の決まり。ここには Claude Code だけのことを書く (docs/decisions/0029)。

## Claude Code のサブエージェント

- 実装役 (`.claude/agents/implementer.md`) とレビュー役 (`.claude/agents/reviewer.md`) は Claude Code のサブエージェント。`/orchestrate` が起動する (`docs/orchestration.md`)。
- AGENTS.md の「開発ループ」のオーケストレーターは、Claude Code のメインのセッションが担う。
- AskUserQuestion、Agent、SendMessage、SendUserFile、Skill は Claude Code の道具の名前で、文書にある名前はそのまま使う。

## Claude Code のスキル

- スキルの正は `.agents/skills/` にある。Claude Code が読む `.claude/skills/` は、そこから `Tools/sync-skills.sh` で写したもので、直接編集しない。
- スキルを足す・直すときは `.agents/skills/` を編集して `Tools/sync-skills.sh` を実行し、`.claude/skills/` も一緒にコミットする。ゲートは差があると失敗する (`Tools/sync-skills.sh --check`)。

## フック

フック (`.claude/settings.json`):

- **Stop**: `Assets/Scripts` か `Tools` に変更があるのに、その状態でゲートを通していなければ、ゲートを実行する。失敗したら作業を続けさせる。
- **PreToolUse**: `main` へのコミット・push、PR のマージ、force push、`git add -f` を止める。

  - 簡易な解析なので、止められないものがある (`gh api` で直接マージする操作、変数の展開で組み立てたコマンドなど)。判定できない書き方 (`cd $dir`、`git -C ~/x` など) は commit / push を止める側に倒す。
  - テストは `Tools/hook-tests/` にあり、ゲートで実行される。
