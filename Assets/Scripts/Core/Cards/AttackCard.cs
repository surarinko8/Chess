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
    /// 継承では使える条件 (<see cref="Card.CanApply"/>) だけを足せ、効果 (Apply) は上書きできない。
    /// 効果は部品「範囲にダメージ」(<see cref="AttackEffect"/>) 1 つの並びで表す (docs/decisions/0024)
    /// </summary>
    public class AttackCard : Card
    {
        /// <summary>攻撃の部品 並び (<see cref="Card.Effects"/>) の唯一の部品で、問い合わせ (<see cref="HasTarget"/>) と効果が同じ範囲を使うよう持っておく</summary>
        private readonly AttackEffect _attack;

        /// <summary>攻撃する範囲。</summary>
        public AttackRange Range => _attack.Range;

        /// <summary>範囲に入った駒に与えるダメージ。1 以上。</summary>
        public int Damage => _attack.Damage;

        /// <summary>true なら使った駒を含む味方にも当たる。false なら相手の駒だけに当たる。</summary>
        public bool FriendlyFire => _attack.FriendlyFire;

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
            : this(name, cost, deckType, new AttackEffect(range, damage, friendlyFire))
        {
        }

        /// <summary>攻撃の部品を受け取って作る 部品を並びに入れつつ、問い合わせのために手元にも持つため、公開の作り方から分けている</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="attack">攻撃の部品</param>
        private AttackCard(string name, int cost, DeckType deckType, AttackEffect attack)
            : base(name, CardKind.Attack, cost, deckType, new CardEffect[] { attack })
        {
            _attack = attack;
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
            return _attack.HasTarget(context, buffer);
        }

        /// <summary>範囲に入った対象の駒すべてにダメージを与える。<see cref="HasTarget"/> と食い違わないよう上書きできない。</summary>
        /// <param name="context">使う場面。</param>
        protected internal sealed override void Apply(CardContext context)
        {
            // 並びは攻撃の部品だけなので、基底の既定 (部品を順に実行する) がそのまま攻撃になる
            base.Apply(context);
        }
    }
}
