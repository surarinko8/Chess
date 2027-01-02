using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Placements
{
    /// <summary>
    /// 盤に置かれたもの 1 つ (今は罠だけ、#134、docs/decisions/0033) 置き場 (<see cref="PlacedObjects"/>) が持つ
    /// 相手に見えない罠を外から読めないよう、Core の外には出さず、見る人ごとに写した <see cref="PlacedObjectView"/> だけを渡す
    /// 建造物 (#138) は体力などの項目をここに足す
    /// </summary>
    internal sealed class PlacedObject
    {
        /// <summary>罠の決まり</summary>
        internal TrapDefinition Trap { get; }

        /// <summary>置いた人</summary>
        internal PlayerSide Owner { get; }

        /// <summary>置かれたマス 置いた後は動かない</summary>
        internal BoardPosition Position { get; }

        /// <summary>もとになったカード 罠のダメージをタイミングに渡すとき、どのカードのダメージかに使う</summary>
        internal Card Card { get; }

        /// <summary>角灯で、置いた人の相手から見えるようにされたか (#134) 一度見えたら、盤から消えるまで見える</summary>
        internal bool IsRevealed { get; private set; }

        /// <summary>置いた人の相手から見えるか (相手から見える罠か、角灯で見えるようにされた罠)</summary>
        internal bool IsVisibleToOpponent => Trap.VisibleToOpponent || IsRevealed;

        /// <summary>作る</summary>
        /// <param name="trap">罠の決まり</param>
        /// <param name="owner">置いた人</param>
        /// <param name="position">置くマス</param>
        /// <param name="card">もとになったカード</param>
        internal PlacedObject(TrapDefinition trap, PlayerSide owner, BoardPosition position, Card card)
        {
            Trap = trap;
            Owner = owner;
            Position = position;
            Card = card;
        }

        /// <summary>見る人から見えるか 置いた人にはいつも見える</summary>
        /// <param name="viewer">見る人</param>
        /// <returns>見えるなら true</returns>
        internal bool IsVisibleTo(PlayerSide viewer)
        {
            return viewer == Owner || IsVisibleToOpponent;
        }

        /// <summary>置いた人の相手から見えるようにする (角灯)</summary>
        internal void Reveal()
        {
            IsRevealed = true;
        }

        /// <summary>見る人に渡す形に写す</summary>
        /// <returns>写したもの</returns>
        internal PlacedObjectView ToView()
        {
            return new PlacedObjectView(Trap.Kind, Owner, Position, IsVisibleToOpponent);
        }
    }
}
