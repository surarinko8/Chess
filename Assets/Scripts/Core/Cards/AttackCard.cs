using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃カード (docs/design/game-design.md「カードの種類」の攻撃、docs/decisions/0018、0020)。種類は <see cref="CardKind.Attack"/> に決まる。
    /// 範囲 (<see cref="AttackRange"/>) に入った駒に <see cref="Damage"/> で決まる量のダメージを与える 複数いれば全員に同じダメージ
    /// 範囲・ダメージ・味方に当たるか (<see cref="FriendlyFire"/>) はカードごとの値で、仕様で決まっていないので外から渡す
    /// 範囲に対象がいなくても使える (コストは消費し、何も起きない)。各駒の具体的な攻撃カードは、値を変えたインスタンスとして作れる (#13)。
    /// 継承では使える条件 (<see cref="Card.CanApply"/>) だけを足せ、効果 (Apply) は上書きできない。
    /// 効果は部品「範囲にダメージ」(<see cref="AttackEffect"/>) を先頭にした並びで表す (docs/decisions/0024)
    /// 攻撃のあとに部品を並べると、攻撃の結果を使う効果 (祈りの灯火の「当たったら回復」) も表せる (docs/decisions/0026)
    /// </summary>
    public class AttackCard : Card
    {
        /// <summary>攻撃の部品 並び (<see cref="Card.Effects"/>) の先頭の部品で、問い合わせ (<see cref="HasTarget"/>) と効果が同じ範囲を使うよう持っておく</summary>
        private readonly AttackEffect _attack;

        /// <summary>攻撃する範囲。</summary>
        public AttackRange Range => _attack.Range;

        /// <summary>範囲に入った駒に与えるダメージの決め方</summary>
        public AttackDamage Damage => _attack.Damage;

        /// <summary>true なら使った駒を含む味方にも当たる。false なら相手の駒だけに当たる。</summary>
        public bool FriendlyFire => _attack.FriendlyFire;

        /// <summary>決まった量のダメージの攻撃カードを作る</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <param name="range">攻撃する範囲。</param>
        /// <param name="damage">ダメージ。1 以上。</param>
        /// <param name="friendlyFire">味方にも当たるか。</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> が null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が 1 未満のとき (ほかは <see cref="Card"/> と同じ)。</exception>
        public AttackCard(string name, int cost, DeckType deckType, AttackRange range, int damage, bool friendlyFire)
            : this(name, cost, deckType, new AttackEffect(range, damage, friendlyFire), Array.Empty<CardEffect>())
        {
        }

        /// <summary>ダメージの決め方を渡して攻撃カードを作る</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="range">攻撃する範囲</param>
        /// <param name="damage">ダメージの決め方</param>
        /// <param name="friendlyFire">味方にも当たるか</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> か <paramref name="damage"/> が null のとき</exception>
        public AttackCard(string name, int cost, DeckType deckType, AttackRange range, AttackDamage damage, bool friendlyFire)
            : this(name, cost, deckType, new AttackEffect(range, damage, friendlyFire), Array.Empty<CardEffect>())
        {
        }

        /// <summary>攻撃のあとに部品を並べた攻撃カードを作る 部品は攻撃の部品のあとに、渡した順で実行する</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="range">攻撃する範囲</param>
        /// <param name="damage">ダメージの決め方</param>
        /// <param name="friendlyFire">味方にも当たるか</param>
        /// <param name="followUps">攻撃のあとに実行する部品 (祈りの灯火の「当たったら回復」など)</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/>・<paramref name="damage"/>・<paramref name="followUps"/> のいずれかが null のとき</exception>
        /// <exception cref="ArgumentException"><paramref name="followUps"/> に null が入っているとき</exception>
        public AttackCard(string name, int cost, DeckType deckType, AttackRange range, AttackDamage damage, bool friendlyFire,
            IEnumerable<CardEffect> followUps)
            : this(name, cost, deckType, new AttackEffect(range, damage, friendlyFire), followUps ?? throw new ArgumentNullException(nameof(followUps)))
        {
        }

        /// <summary>攻撃の部品とその後ろの部品を受け取って作る 部品を並びに入れつつ、問い合わせのために攻撃の部品を手元にも持つため、公開の作り方から分けている</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="attack">攻撃の部品</param>
        /// <param name="followUps">攻撃のあとに実行する部品</param>
        private AttackCard(string name, int cost, DeckType deckType, AttackEffect attack, IEnumerable<CardEffect> followUps)
            : base(name, CardKind.Attack, cost, deckType, Prepend(attack, followUps))
        {
            _attack = attack;
        }

        /// <summary>この場面で与える元のダメージの量 (タイミングで変わる前) を返す 状態は変えない 画面が使う前に見せるのに使う</summary>
        /// <param name="context">使う場面</param>
        /// <returns>元のダメージの量</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面が要る決め方 (風車への突撃など) を、駒と盤だけの場面で呼んだとき</exception>
        public int GetDamage(CardContext context)
        {
            return _attack.GetDamage(context);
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

        /// <summary>攻撃の部品から順に並びを実行する <see cref="HasTarget"/> と食い違わないよう上書きできない</summary>
        /// <param name="context">使う場面。</param>
        protected internal sealed override void Apply(CardContext context)
        {
            // 並びの先頭は攻撃の部品なので、基底の既定 (部品を順に実行する) がそのまま「攻撃してから後ろの部品」になる
            base.Apply(context);
        }

        /// <summary>攻撃の部品を先頭にした並びを作る 後ろの部品の null は基底のコンストラクタが確かめる</summary>
        /// <param name="attack">攻撃の部品</param>
        /// <param name="followUps">後ろに並べる部品</param>
        /// <returns>部品の並び</returns>
        private static List<CardEffect> Prepend(AttackEffect attack, IEnumerable<CardEffect> followUps)
        {
            var effects = new List<CardEffect> { attack };
            effects.AddRange(followUps);
            return effects;
        }
    }
}
