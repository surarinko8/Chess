using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 回復カード (docs/design/game-design.md「カードの種類」の回復、docs/decisions/0018)。種類は <see cref="CardKind.Heal"/> に決まる。
    /// 使った駒の体力を <see cref="Amount"/> だけ回復する。回復の上限と戦闘不能の扱いは駒の体力 (PieceHealth) に従う。
    /// 体力が満タンでも使える (上限で切られるだけ)。満タンで効果がないことは、画面 (#26) が注意書きを出せるよう
    /// <see cref="HasNoEffect"/> で使う前に問い合わせられる。
    /// 各駒の具体的な回復カードは、名前と値を変えたこのクラスのインスタンスとして作れる (#13)。
    /// 継承したクラスは使える条件 (<see cref="Card.CanApply"/>) だけを足せ、効果 (Apply) は上書きできない。
    /// 効果は部品「回復する」(<see cref="HealEffect"/>) を先頭にした並びで表す (docs/decisions/0024)
    /// 回復のあとに部品を並べられる (祝福の鐘の「受けるダメージ -1」、#110) そのときは回復しなくても効果があるので、<see cref="HasNoEffect"/> は false になる
    /// </summary>
    public class HealCard : Card
    {
        /// <summary>回復の部品 並び (<see cref="Card.Effects"/>) の先頭の部品で、問い合わせと効果が同じ量を使うよう持っておく</summary>
        private readonly HealEffect _heal;

        /// <summary>決まった量の回復のときの回復量 (1 以上) 手札の枚数で決まる回復 (野営の鍋) では 0 で、使う場面での量は <see cref="PreviewHealAmount"/> で問い合わせる</summary>
        public int Amount => _heal.Amount;

        /// <summary>回復カードを作る。</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <param name="amount">回復量。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき (ほかは <see cref="Card"/> と同じ)。</exception>
        public HealCard(string name, int cost, DeckType deckType, int amount)
            : this(name, cost, deckType, new HealEffect(amount), Array.Empty<CardEffect>())
        {
        }

        /// <summary>回復量の決め方を渡して回復カードを作る (野営の鍋の「手札の枚数と同じだけ」など、#137)</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="amount">回復量の決め方</param>
        /// <exception cref="ArgumentNullException"><paramref name="amount"/> が null のとき</exception>
        public HealCard(string name, int cost, DeckType deckType, HealAmount amount)
            : this(name, cost, deckType, new HealEffect(amount), Array.Empty<CardEffect>())
        {
        }

        /// <summary>回復のあとに部品を並べた回復カードを作る 部品は回復の部品のあとに、渡した順で実行する (祝福の鐘、#110)</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="amount">回復量 1 以上</param>
        /// <param name="followUps">回復のあとに実行する部品</param>
        /// <exception cref="ArgumentNullException"><paramref name="followUps"/> が null のとき</exception>
        /// <exception cref="ArgumentException"><paramref name="followUps"/> に null が入っているとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき (ほかは <see cref="Card"/> と同じ)</exception>
        public HealCard(string name, int cost, DeckType deckType, int amount, IEnumerable<CardEffect> followUps)
            : this(name, cost, deckType, new HealEffect(amount), followUps ?? throw new ArgumentNullException(nameof(followUps)))
        {
        }

        /// <summary>回復の部品とその後ろの部品を受け取って作る 部品を並びに入れつつ、問い合わせのために回復の部品を手元にも持つため、公開の作り方から分けている</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="heal">回復の部品</param>
        /// <param name="followUps">回復のあとに実行する部品</param>
        private HealCard(string name, int cost, DeckType deckType, HealEffect heal, IEnumerable<CardEffect> followUps)
            : base(name, CardKind.Heal, cost, deckType, Prepend(heal, followUps))
        {
            _heal = heal;
        }

        /// <summary>回復の部品を先頭にした並びを作る</summary>
        /// <param name="heal">回復の部品</param>
        /// <param name="followUps">回復のあとに実行する部品</param>
        /// <returns>部品の並び</returns>
        private static IEnumerable<CardEffect> Prepend(HealEffect heal, IEnumerable<CardEffect> followUps)
        {
            var effects = new List<CardEffect> { heal };
            effects.AddRange(followUps);
            return effects;
        }

        /// <summary>使った場合に実際に回復する量を返す。状態は変えない。</summary>
        /// <param name="context">使う場面。</param>
        /// <returns>上限で切った後の回復量。満タンか戦闘不能なら 0。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public int PreviewHealAmount(CardContext context)
        {
            return _heal.PreviewAmount(context);
        }

        /// <summary>使っても効果がない (体力が満タンか戦闘不能で、回復のほかに部品がない) かを返す 画面 (#26) が注意書きを出すのに使う</summary>
        /// <param name="context">使う場面</param>
        /// <returns>回復する量が 0 で、回復のあとに部品がなければ true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public bool HasNoEffect(CardContext context)
        {
            // 回復のあとの部品 (祝福の鐘の「受けるダメージ -1」など) は満タンでも効果があるので、回復だけのカードに限る
            return PreviewHealAmount(context) == 0 && Effects.Count == 1;
        }

        /// <summary>
        /// 使った駒の体力を回復する。継承したクラスが上書きすると <see cref="PreviewHealAmount"/> / <see cref="HasNoEffect"/> と
        /// 実際の効果がずれるので sealed にしている。継承では <see cref="Card.CanApply"/> (使える条件) だけを足せる。
        /// </summary>
        /// <param name="context">使う場面。</param>
        protected internal sealed override void Apply(CardContext context)
        {
            // 並びは回復の部品とその後ろの部品なので、基底の既定 (部品を順に実行する) で回復してから後ろの部品を実行する
            base.Apply(context);
        }
    }
}
