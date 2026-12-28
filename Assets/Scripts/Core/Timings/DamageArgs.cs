using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// ダメージを与えるときと受けるとき (<see cref="EffectTiming.DealDamage"/>、<see cref="EffectTiming.TakeDamage"/>) に処理へ渡すもの
    /// 1 つの駒へのダメージごとに作り、与えるときの処理をすべて呼んでから、同じものを受けるときの処理に渡す
    /// 処理は量 (<see cref="Amount"/>) を書き換えられ、全部終わってから 0 で切って体力を減らす (docs/decisions/0025)
    /// 自分へのダメージ (狼煙台、自分にも当たる攻撃) も両方を通り、そのときは <see cref="Source"/> と <see cref="Target"/> が同じ
    /// </summary>
    public sealed class DamageArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>ダメージを与えるプレイヤー (カードを使った人)</summary>
        public CardPlayer Source { get; }

        /// <summary>ダメージを受ける駒の持ち主</summary>
        public CardPlayer Target { get; }

        /// <summary>ダメージを受ける駒</summary>
        public Piece TargetPiece { get; }

        /// <summary>ダメージのもとになったカード カードによらないダメージ (罠など) では null</summary>
        public Card Card { get; }

        /// <summary>ダメージの量 一覧の前の処理が変えた値が次の処理に渡る 途中でマイナスになってもよい</summary>
        public int Amount { get; set; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="source">ダメージを与えるプレイヤー</param>
        /// <param name="target">ダメージを受ける駒の持ち主</param>
        /// <param name="targetPiece">ダメージを受ける駒</param>
        /// <param name="card">もとになったカード なければ null</param>
        /// <param name="amount">元のダメージの量</param>
        internal DamageArgs(GameBoard board, CardPlayer source, CardPlayer target, Piece targetPiece, Card card, int amount)
        {
            Board = board;
            Source = source;
            Target = target;
            TargetPiece = targetPiece;
            Card = card;
            Amount = amount;
        }
    }
}
