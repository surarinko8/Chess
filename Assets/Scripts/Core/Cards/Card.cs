using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// すべてのカードが継承する基底 (docs/design/game-design.md「カードの種類」「駒とデッキタイプ」、docs/decisions/0018)。
    /// 名前・効果の種類・コスト・デッキタイプを共通の項目として持つ。値は作った後に変わらない。
    /// 効果は部品 (<see cref="CardEffect"/>) の並び (<see cref="Effects"/>) で表し、使うと並べた順に実行する (docs/decisions/0024)
    /// 種類は種類ごとの中間クラス (<see cref="AttackCard"/>、<see cref="MoveSupportCard"/>、<see cref="HealCard"/>、<see cref="SpecialCard"/>) が決める
    /// <see cref="CanApply"/> と <see cref="Apply"/> は、既定では部品の並びを確かめて実行する 継承したカードは上書きして条件や効果を足せる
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

        /// <summary>効果の部品の並び 使うと先頭から順に実行する 作った後に変わらない</summary>
        public IReadOnlyList<CardEffect> Effects { get; }

        /// <summary>並びの中で最初に行き先を使う部品 候補のマスを出すのに使う なければ null</summary>
        private readonly CardEffect _destinationEffect;

        /// <summary>
        /// 行き先を選んで使うカードか (移動補助カード、docs/decisions/0024 の 3-A、#109)
        /// 1 方向を選ぶ攻撃カード (鎖の一閃) も、方向ごとの候補のマスから選んで同じ口で使う (#120、docs/decisions/0032)
        /// true のカードは、候補のマス (<see cref="GetDestinations"/>) から選んだ行き先を付けて使う 付けずに使うと使えない (<see cref="CardActions.TryUse"/>)
        /// false のカードに行き先を付けても使えない
        /// </summary>
        public bool UsesDestination => _destinationEffect != null;

        /// <summary>
        /// 共通の項目を決めて作る。継承したカードから呼ぶ。ふつうは種類ごとの中間クラスを継承する。
        /// 中間クラスを通さずに直接継承するときは、種類と効果を合わせるのは継承した側の責任 (docs/decisions/0018)。
        /// 部品の並びは空になるので、このコンストラクタを使うときは <see cref="Apply"/> を上書きする
        /// </summary>
        /// <param name="name">名前。空白だけは不可。</param>
        /// <param name="kind">効果の種類。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> が null のとき。</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> が空か空白だけのとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException">コストが負のとき、種類かデッキタイプが定義されていない値のとき。</exception>
        protected Card(string name, CardKind kind, int cost, DeckType deckType)
            : this(name, kind, cost, deckType, Array.Empty<CardEffect>())
        {
        }

        /// <summary>
        /// 共通の項目と効果の部品の並びを決めて作る 継承したカードから呼ぶ (docs/decisions/0024)
        /// 並びは写して持つので、渡した配列を後で変えてもカードは変わらない
        /// </summary>
        /// <param name="name">名前 空白だけは不可</param>
        /// <param name="kind">効果の種類</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="effects">効果の部品の並び 空でもよい (効果を上書きするカードのため)</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> か <paramref name="effects"/> が null のとき</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> が空か空白だけのとき、部品に null が入っているとき</exception>
        /// <exception cref="ArgumentOutOfRangeException">コストが負のとき、種類かデッキタイプが定義されていない値のとき</exception>
        protected Card(string name, CardKind kind, int cost, DeckType deckType, IEnumerable<CardEffect> effects)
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
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }
            var copied = new List<CardEffect>(effects);
            if (copied.Contains(null))
            {
                throw new ArgumentException("部品に null が入っている", nameof(effects));
            }
            Name = name;
            Kind = kind;
            Cost = cost;
            DeckType = deckType;
            // 配列のまま公開すると書き換えられるので、読み取り専用の包みにして持つ (docs/decisions/0018 によりカードは作った後に変わらない)
            Effects = copied.AsReadOnly();
            // 部品は作った後に変わらないので、行き先を使う部品は作るときに 1 度だけ探す
            foreach (var effect in copied)
            {
                if (effect.UsesDestination)
                {
                    _destinationEffect = effect;
                    break;
                }
            }
        }

        /// <summary>
        /// 行き先の候補のマスを、呼び出し側のバッファに書く 状態は変えない (docs/decisions/0024 の 3-A、#109)
        /// 並びの中で最初に行き先を使う部品が出す 行き先を使わないカードでは空にする
        /// 試合の中の場面では、移動開始時の処理が断る行き先を含めない (docs/decisions/0025)
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (_destinationEffect == null)
            {
                results.Clear();
                return;
            }
            _destinationEffect.GetDestinations(context, results);
        }

        /// <summary>
        /// この場面で効果を与えられるかを返す。状態は変えない。false のカードは <see cref="CardActions.TryUse"/> で使えない
        /// (コストも払わず手札も変わらない)。画面で使えないカードを見分けるのにも使う。
        /// 既定では、並びのすべての部品が実行できるときだけ true (<see cref="CardEffect.CanApply"/>)
        /// </summary>
        /// <param name="context">使う場面。</param>
        /// <returns>効果を与えられるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面 (プレイヤーを持つ場面) が要る部品を持つカードを、駒と盤だけの場面で確かめたとき</exception>
        public virtual bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            // 画面が手札を描くたびに呼ぶので、列挙子を作らない添字の回し方にする (docs/decisions/0012)
            for (var i = 0; i < Effects.Count; i++)
            {
                if (!Effects[i].CanApply(context))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 効果を与える。<see cref="CardActions.TryUse"/> が、<see cref="CanApply"/> を確かめ、コストを払って捨て札に置いた後に呼ぶ。
        /// コストを払わずに効果だけを与えられないよう、Core の外からは呼べない (継承したカードは上書きできる)。
        /// 既定では、部品の並びを先頭から順に実行する
        /// </summary>
        /// <param name="context">使う場面。</param>
        protected internal virtual void Apply(CardContext context)
        {
            for (var i = 0; i < Effects.Count; i++)
            {
                Effects[i].Apply(context);
            }
        }

        /// <summary>ログやテストの失敗表示用に "名前 (Heal, 2)" の形にする。</summary>
        public override string ToString() => $"{Name} ({Kind}, {Cost})";
    }
}
