using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 試合の中で数えた値と同じ量のダメージ (上限あり) (行軍の刻み目・祈りの数珠・浪費の報い・足音の代償、#120、docs/decisions/0026 の「欄の値と同じで上限あり」の決め方)
    /// 数えた値が 0 なら元のダメージも 0 で、ダメージを与えるとき・受けるときの処理 (「次の攻撃 +2」など) だけが量を足せる (ユーザーの判断、#120)
    /// 欄は試合のプレイヤーにしかないので、試合の中の場面でだけ量を決められる
    /// </summary>
    public sealed class CountDamage : AttackDamage
    {
        /// <summary>読む値の種類</summary>
        public CountKind Count { get; }

        /// <summary>ダメージの上限 1 以上 カードの文の「最大 N」</summary>
        public int Max { get; }

        /// <summary>読む値の種類と上限を決めて作る</summary>
        /// <param name="count">読む値の種類</param>
        /// <param name="max">ダメージの上限 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> が 1 未満のとき、<paramref name="count"/> が定義されていない値のとき</exception>
        public CountDamage(CountKind count, int max)
        {
            if (max < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "上限は 1 以上");
            }
            if (!Enum.IsDefined(typeof(CountKind), count))
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "定義されていない値の種類");
            }
            Count = count;
            Max = max;
        }

        /// <summary>使った人か相手の欄の値を上限で切って返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>ダメージの量 0 以上、上限以下</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override int GetAmount(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var player = context.Player ?? throw new InvalidOperationException("数えた値のダメージは試合の中の場面 (プレイヤーを持つ CardContext) でだけ決められる");
            return Math.Min(Read(player, context.Opponent), Max);
        }

        /// <summary>プレイヤーの欄から、読む種類の値を返す</summary>
        /// <param name="player">使った人</param>
        /// <param name="opponent">相手</param>
        /// <returns>数えた値</returns>
        private int Read(CardPlayer player, CardPlayer opponent)
        {
            switch (Count)
            {
                case CountKind.ForwardDiagonalSteps: return player.ForwardDiagonalSteps;
                case CountKind.HealCount: return player.HealCount;
                // 相手の「その人の手番の値」は相手の次の手番の始めまで残るので、自分の手番に読むと直前の相手の手番の値になる (docs/decisions/0032)
                case CountKind.OpponentMoveCost: return opponent.MoveCostThisTurn;
                case CountKind.OpponentCardAndDrawCost: return opponent.CardAndDrawCostThisTurn;
                default:
                    // 作るときに定義された値だけを受け付けているので、種類を足して読み方を足し忘れたときだけ来る
                    throw new InvalidOperationException("読み方のない値の種類: " + Count);
            }
        }
    }
}
