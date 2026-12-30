using System;
using Chess.Core.Cards;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 手札のカードに出す文字 (Issue #26 の「名前・コスト・種類がわかる形で表示」) 名前・コスト・種類をカードから写し取って持つ
    /// 種類の名前は docs/design/game-design.md の「カードの種類」の表に合わせる 並べ方と色は表示側 (HandCardView) と Prefab が決める
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる (docs/decisions/0010)
    /// </summary>
    public readonly struct CardFace
    {
        /// <summary>カードの名前</summary>
        public string Name { get; }

        /// <summary>コストの文字 (数字だけ)</summary>
        public string CostText { get; }

        /// <summary>種類の名前 (攻撃・移動補助・回復・特殊)</summary>
        public string KindText { get; }

        /// <summary>値を指定して作る</summary>
        /// <param name="name">名前</param>
        /// <param name="costText">コストの文字</param>
        /// <param name="kindText">種類の名前</param>
        public CardFace(string name, string costText, string kindText)
        {
            Name = name;
            CostText = costText;
            KindText = kindText;
        }

        /// <summary>カードから出す文字を作る カードは変えない</summary>
        /// <param name="card">カード</param>
        /// <returns>出す文字</returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき</exception>
        public static CardFace From(Card card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            // カードの値は作った後に変わらない (docs/decisions/0018) ので、表示側はカードが替わったときだけ作り直せばよい
            return new CardFace(card.Name, card.Cost.ToString(System.Globalization.CultureInfo.InvariantCulture), KindLabel(card.Kind));
        }

        /// <summary>種類の名前を返す (仕様書の「カードの種類」の表の名前)</summary>
        /// <param name="kind">種類</param>
        /// <returns>種類の名前</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき</exception>
        public static string KindLabel(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Attack: return "攻撃";
                case CardKind.MoveSupport: return "移動補助";
                case CardKind.Heal: return "回復";
                case CardKind.Special: return "特殊";
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }
    }
}
