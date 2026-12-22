using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃カード (docs/design/game-design.md「カードの種類」の攻撃、docs/decisions/0018、0020)。種類は <see cref="CardKind.Attack"/> に決まる。
    /// 範囲 (<see cref="AttackRange"/>) に入った駒に <see cref="Damage"/> を与える。複数いれば全員に同じダメージ。
    /// 範囲・ダメージ量・味方に当たるか (<see cref="FriendlyFire"/>) はカードごとの値で、仕様で決まっていないので外から渡す。
    /// 範囲に対象がいなくても使える (コストは消費し、何も起きない)。各駒の具体的な攻撃カードは、値を変えたインスタンスとして作れる (#13)。
    /// 継承では使える条件 (<see cref="CanApply"/>) だけを足せ、効果 (Apply) は上書きできない。
    /// </summary>
    public class AttackCard : Card
    {
        /// <summary>攻撃する範囲。</summary>
        public AttackRange Range { get; }

        /// <summary>範囲に入った駒に与えるダメージ。1 以上。</summary>
        public int Damage { get; }

        /// <summary>true なら使った駒を含む味方にも当たる。false なら相手の駒だけに当たる。</summary>
        public bool FriendlyFire { get; }

        /// <summary>攻撃カードを作る。</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <param name="range">攻撃する範囲。</param>
        /// <param name="damage">ダメージ。1 以上。</param>
        /// <param name="friendlyFire">味方にも当たるか。</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> が null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が 1 未満のとき (ほかは <see cref="Card"/> と同じ)。</exception>
        public AttackCard(string name, int cost, DeckType deckType, AttackRange range, int damage, bool friendlyFire)
            : base(name, CardKind.Attack, cost, deckType)
        {
            if (damage < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "ダメージは 1 以上。");
            }
            Range = range ?? throw new ArgumentNullException(nameof(range));
            Damage = damage;
            FriendlyFire = friendlyFire;
        }

        /// <summary>いつでも使える。範囲に対象がいなくても使える (コストは消費する)。</summary>
        /// <param name="context">使う場面。</param>
        /// <returns>常に true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return true;
        }

        /// <summary>
        /// 使った場合にダメージを受ける駒が範囲内にいるかを返す。状態は変えない。
        /// 画面 (#70) が「対象がいないが使うか」の確認を出すのに使う。
        /// </summary>
        /// <param name="context">使う場面。</param>
        /// <param name="buffer">範囲の計算に使う書き込み先。呼び出し側が持って使い回す。</param>
        /// <returns>対象がいれば true。</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        public bool HasTarget(CardContext context, List<BoardPosition> buffer)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            Range.GetPositions(context, buffer);
            foreach (var position in buffer)
            {
                if (context.Board.TryGetPieceAt(position, out var piece) && IsTarget(context, piece))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>範囲に入った対象の駒すべてにダメージを与える。<see cref="HasTarget"/> と食い違わないよう上書きできない。</summary>
        /// <param name="context">使う場面。</param>
        protected internal sealed override void Apply(CardContext context)
        {
            // 使うのは 1 回の操作につき 1 回だけなので、一覧を新しく作っても docs/decisions/0012 の範囲内 (毎フレームや繰り返しの生成ではない)。
            var positions = new List<BoardPosition>();
            Range.GetPositions(context, positions);
            foreach (var position in positions)
            {
                if (context.Board.TryGetPieceAt(position, out var piece) && IsTarget(context, piece))
                {
                    piece.Health.Damage(Damage);
                }
            }
        }

        /// <summary>駒がこのカードのダメージを受ける対象か。相手の駒か、<see cref="FriendlyFire"/> が true のときの味方。</summary>
        /// <param name="context">使う場面。</param>
        /// <param name="piece">範囲にいた駒。</param>
        private bool IsTarget(CardContext context, Pieces.Piece piece)
        {
            return FriendlyFire || piece.Owner != context.User.Owner;
        }
    }
}
