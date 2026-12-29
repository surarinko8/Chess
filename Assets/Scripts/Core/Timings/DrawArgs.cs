using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// ドロー時 (<see cref="EffectTiming.Draw"/>) に処理へ渡すもの 1 枚引くごとに、引く前に呼ぶ
    /// 通常のドローでは処理がコスト (<see cref="Cost"/>) を書き換えられる 次のドローのコストの問い合わせ (PlayerState.NextDrawCost) からも呼ぶので、処理は状態を変えない (docs/decisions/0025)
    /// 問い合わせのたびに作らないよう試合が 1 つを使い回すので、処理はこれを持ち続けない
    /// </summary>
    public sealed class DrawArgs
    {
        /// <summary>引くプレイヤー</summary>
        public CardPlayer Player { get; private set; }

        /// <summary>相手のプレイヤー</summary>
        public CardPlayer Opponent { get; private set; }

        /// <summary>通常のドローか効果で引くか</summary>
        public DrawKind Kind { get; private set; }

        /// <summary>
        /// 払うドローのコスト 一覧の前の処理が変えた値が次の処理に渡り、全部終わってから 0 で切る (docs/decisions/0025)
        /// 効果で引くときはコストを払わないので 0 で、書き換えても使われない
        /// </summary>
        public int Cost { get; set; }

        /// <summary>試合が使い回すために、中身なしで作る</summary>
        internal DrawArgs()
        {
        }

        /// <summary>中身を入れ直す 使い回すために試合のタイミングが呼ぶ</summary>
        /// <param name="player">引くプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="kind">ドローの種類</param>
        /// <param name="cost">元のドローのコスト</param>
        internal void Reset(CardPlayer player, CardPlayer opponent, DrawKind kind, int cost)
        {
            Player = player;
            Opponent = opponent;
            Kind = kind;
            Cost = cost;
        }
    }
}
