using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの効果の部品 (「引く」「この手番のコスト +2」「自分に2ダメージ」など、docs/decisions/0024)
    /// カード (<see cref="Card"/>) は部品の並びを持ち、使うと試合 (Match.TryUseCard) から <see cref="CardActions.TryUse"/> を通して並べた順に実行される
    /// 新しい種類の効果は、この部品を継承したクラスを足して表す 部品は作った後に変わらないので、複数のカードで共有してよい
    /// </summary>
    public abstract class CardEffect
    {
        /// <summary>
        /// この場面で部品を実行できるかを返す 状態は変えない 既定ではいつでも実行できる
        /// カードは並びのすべての部品が実行できるときだけ使える (<see cref="Card.CanApply"/>)
        /// </summary>
        /// <param name="context">使う場面 カードを払う前に呼ばれるので、使うカードはまだ手札にある</param>
        /// <returns>実行できるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public virtual bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return true;
        }

        /// <summary>
        /// この部品が、選んだ行き先 (<see cref="CardContext.Destination"/>) を使うか 既定では使わない
        /// 使う部品 (移動の <see cref="MoveEffect"/>) を持つカードは、行き先を選んで使う (docs/decisions/0024 の 3-A、#109)
        /// </summary>
        public virtual bool UsesDestination => false;

        /// <summary>
        /// 行き先の候補のマスを、呼び出し側のバッファに書く 状態は変えない 既定では候補がない (空にする)
        /// 行き先を使う部品 (<see cref="UsesDestination"/> が true) が上書きする
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public virtual void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
        }

        /// <summary>
        /// 部品を実行する カードのコストを払って捨て札に置いた後に、並べた順に呼ばれる
        /// コストを払わずに効果だけを与えられないよう、カードと同じく Core の外からは呼べない (docs/decisions/0018)
        /// </summary>
        /// <param name="context">使う場面</param>
        protected internal abstract void Apply(CardContext context);

        /// <summary>
        /// 場面から使ったプレイヤーと相手を取り出す 手札・山札・コストに触れる部品が使う
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <returns>使ったプレイヤー</returns>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        protected static CardPlayer RequirePlayer(CardContext context)
        {
            // 駒と盤だけの場面は、攻撃と回復のテストのために残している (docs/decisions/0018) 手札やコストに触れる部品は試合の中でしか動かない
            return context.Player ?? throw new InvalidOperationException("この部品は試合の中の場面 (プレイヤーを持つ CardContext) でだけ使える");
        }
    }
}
