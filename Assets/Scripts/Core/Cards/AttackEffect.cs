using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「範囲に入った駒にダメージを与える」(docs/design/game-design.md「カードの種類」の攻撃、docs/decisions/0020、0024)
    /// 範囲に入った対象の駒すべてに同じダメージを与える 味方 (使った駒を含む) に当たるかは <see cref="FriendlyFire"/> で決まる
    /// ダメージの量は決め方 (<see cref="AttackDamage"/>) で、使う場面によって変わることがある (風車への突撃など、docs/decisions/0026)
    /// 敵の駒に当たったら、後ろの部品が読めるよう場面に記録する (<see cref="CardContext.HasHitEnemy"/>、docs/decisions/0026)
    /// 範囲に対象がいなくても実行できる (何も起きない)
    /// </summary>
    public sealed class AttackEffect : CardEffect
    {
        /// <summary>攻撃する範囲</summary>
        public AttackRange Range { get; }

        /// <summary>範囲に入った駒に与えるダメージの決め方</summary>
        public AttackDamage Damage { get; }

        /// <summary>true なら使った駒を含む味方にも当たる false なら相手の駒だけに当たる</summary>
        public bool FriendlyFire { get; }

        /// <summary>範囲と決まった量のダメージで作る</summary>
        /// <param name="range">攻撃する範囲</param>
        /// <param name="damage">ダメージ 1 以上</param>
        /// <param name="friendlyFire">味方にも当たるか</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> が null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が 1 未満のとき</exception>
        public AttackEffect(AttackRange range, int damage, bool friendlyFire)
            : this(range, new FixedDamage(damage), friendlyFire)
        {
        }

        /// <summary>範囲とダメージの決め方で作る</summary>
        /// <param name="range">攻撃する範囲</param>
        /// <param name="damage">ダメージの決め方</param>
        /// <param name="friendlyFire">味方にも当たるか</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> か <paramref name="damage"/> が null のとき</exception>
        public AttackEffect(AttackRange range, AttackDamage damage, bool friendlyFire)
        {
            Range = range ?? throw new ArgumentNullException(nameof(range));
            Damage = damage ?? throw new ArgumentNullException(nameof(damage));
            FriendlyFire = friendlyFire;
        }

        /// <summary>この場面で与える元のダメージの量 (タイミングで変わる前) を返す 状態は変えない 画面が使う前に見せるのに使う</summary>
        /// <param name="context">使う場面</param>
        /// <returns>元のダメージの量</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面が要る決め方を、駒と盤だけの場面で呼んだとき</exception>
        public int GetDamage(CardContext context)
        {
            return Damage.GetAmount(context);
        }

        /// <summary>実行した場合にダメージを受ける駒が範囲内にいるかを返す 状態は変えない</summary>
        /// <param name="context">使う場面</param>
        /// <param name="buffer">範囲の計算に使う書き込み先 呼び出し側が持って使い回す</param>
        /// <returns>対象がいれば true</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public bool HasTarget(CardContext context, List<BoardPosition> buffer)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            // 乱数で選ぶ範囲でも、使う前は乱数を使わず、選ばれうるマスに対象がいるかで答える
            Range.GetCandidatePositions(context, buffer);
            foreach (var position in buffer)
            {
                if (context.Board.TryGetPieceAt(position, out var piece) && IsTarget(context, piece))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>範囲に入った対象の駒すべてにダメージを与え、敵の駒に当たったら場面に記録する</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            // 範囲のすべての駒に同じ量を与えるので、量は 1 回だけ決める
            var amount = Damage.GetAmount(context);
            // 使うのは 1 回の操作につき 1 回だけなので、一覧を新しく作っても docs/decisions/0012 の範囲内 (毎フレームや繰り返しの生成ではない)
            var positions = new List<BoardPosition>();
            Range.GetPositions(context, positions);
            foreach (var position in positions)
            {
                if (!context.Board.TryGetPieceAt(position, out var piece) || !IsTarget(context, piece))
                {
                    continue;
                }
                // 当たったかはダメージの量によらない (タイミングで 0 に減っても当たり、ユーザーの判断、docs/decisions/0026)
                if (piece.Owner != context.User.Owner)
                {
                    context.RecordHitEnemy();
                }
                // 決め方が 0 以下を返すことは今のカードではないが、体力のダメージは 1 以上しか受け付けないので与えない
                if (amount > 0)
                {
                    // 試合の中ではダメージを与えるとき・受けるときを通して量が変わるので、場面を通して与える (docs/decisions/0025)
                    context.DealDamage(piece, amount);
                }
            }
        }

        /// <summary>駒がこの部品のダメージを受ける対象か 相手の駒か、<see cref="FriendlyFire"/> が true のときの味方</summary>
        /// <param name="context">使う場面</param>
        /// <param name="piece">範囲にいた駒</param>
        /// <returns>対象なら true</returns>
        private bool IsTarget(CardContext context, Piece piece)
        {
            return FriendlyFire || piece.Owner != context.User.Owner;
        }
    }
}
