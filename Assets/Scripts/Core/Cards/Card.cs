using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// すべてのカードが継承する基底 (docs/design/game-design.md「カードの種類」「駒とデッキタイプ」、docs/decisions/0018)。
    /// 名前・効果の種類・コスト・デッキタイプを共通の項目として持つ。値は作った後に変わらない。
    /// 効果は継承したカードが <see cref="CanApply"/> と <see cref="Apply"/> で書く。種類は種類ごとの中間クラス
    /// (<see cref="AttackCard"/>、<see cref="MoveSupportCard"/>、<see cref="HealCard"/>、<see cref="SpecialCard"/>) が決める。
    /// 同じカードは同じインスタンスを使い回して表し、参照で比べる (Equals は上書きしない)。
    /// デッキに同じカードを何枚か入れるときは、同じインスタンスを入れる。
    /// </summary>
    public abstract class Card
    {
        /// <summary>カードの名前。画面に出す。</summary>
        public string Name { get; }

        /// <summary>効果の種類 (攻撃・移動補助・回復・特殊)。</summary>
        public CardKind Kind { get; }

        /// <summary>使うときに払うコスト。0 以上。ドロー・移動と共用のコストから払う。</summary>
        public int Cost { get; }

        /// <summary>どの駒のデッキに入れられるか。</summary>
        public DeckType DeckType { get; }

        /// <summary>
        /// 共通の項目を決めて作る。継承したカードから呼ぶ。ふつうは種類ごとの中間クラスを継承する。
        /// 中間クラスを通さずに直接継承するときは、種類と効果を合わせるのは継承した側の責任 (docs/decisions/0018)。
        /// </summary>
        /// <param name="name">名前。空白だけは不可。</param>
        /// <param name="kind">効果の種類。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> が null のとき。</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> が空か空白だけのとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException">コストが負のとき、種類かデッキタイプが定義されていない値のとき。</exception>
        protected Card(string name, CardKind kind, int cost, DeckType deckType)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("名前が空。", nameof(name));
            }
            if (!Enum.IsDefined(typeof(CardKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類。");
            }
            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost), cost, "コストは 0 以上。");
            }
            if (!Enum.IsDefined(typeof(DeckType), deckType))
            {
                throw new ArgumentOutOfRangeException(nameof(deckType), deckType, "定義されていないデッキタイプ。");
            }
            Name = name;
            Kind = kind;
            Cost = cost;
            DeckType = deckType;
        }

        /// <summary>
        /// この場面で効果を与えられるかを返す。状態は変えない。false のカードは <see cref="CardActions.TryUse"/> で使えない
        /// (コストも払わず手札も変わらない)。画面で使えないカードを見分けるのにも使う。
        /// </summary>
        /// <param name="context">使う場面。</param>
        /// <returns>効果を与えられるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public abstract bool CanApply(CardContext context);

        /// <summary>
        /// 効果を与える。<see cref="CardActions.TryUse"/> が、<see cref="CanApply"/> を確かめ、コストを払って捨て札に置いた後に呼ぶ。
        /// コストを払わずに効果だけを与えられないよう、Core の外からは呼べない (継承したカードは上書きできる)。
        /// </summary>
        /// <param name="context">使う場面。</param>
        protected internal abstract void Apply(CardContext context);

        /// <summary>ログやテストの失敗表示用に "名前 (Heal, 2)" の形にする。</summary>
        public override string ToString() => $"{Name} ({Kind}, {Cost})";
    }
}
