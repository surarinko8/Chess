using System;
using Chess.Core.Cards;

namespace Chess.Core.Placements
{
    /// <summary>
    /// 罠の決まり (仕様書「罠」、#134、docs/decisions/0033) 罠を置く部品 (<see cref="PlaceTrapEffect"/>) が持ち、置いた罠はこれを指す
    /// 相手から見えるか・置ける数・残る長さはカードごとに決まる (仕様書「罠」) 発動したときの効果 (ダメージと、止まった人にかける続く効果) もここに持つ
    /// 発動させるのはタイミングの処理 (Timings.TrapRule) で、相手の駒が罠のマスに止まったとき (移動終了時) だけ発動する
    /// 作った後に変わらないので、カードの定義 (CardCatalog) で 1 度だけ作って使い回す
    /// </summary>
    public sealed class TrapDefinition
    {
        /// <summary>種類 画面が絵を選ぶのと、置ける数を数えるのに使う</summary>
        public PlacedObjectKind Kind { get; }

        /// <summary>相手から見えるか false の罠は、置いた人と、角灯で見えるようにした人だけに見える</summary>
        public bool VisibleToOpponent { get; }

        /// <summary>
        /// 持ち主ごとに盤に残しておける数 0 なら上限なし
        /// 超えて置くと、同じ種類の一番古いものを消して置き直す (ユーザーの判断、#134)
        /// </summary>
        public int Limit { get; }

        /// <summary>盤に残る長さ</summary>
        public TrapLifetime Lifetime { get; }

        /// <summary>止まった駒に与えるダメージ 0 ならダメージはない</summary>
        public int Damage { get; }

        /// <summary>止まった駒の持ち主にかける続く効果 なければ null</summary>
        public LastingEffectKind? VictimEffect { get; }

        /// <summary>止まった駒の持ち主にかける続く効果の量 効果がなければ 0</summary>
        public int VictimEffectAmount { get; }

        /// <summary>
        /// 続く効果が、止まった人のその次の手番から効くか (落とし穴・毒の薔薇、ユーザーの判断、#134) false ならすぐに効く (くくり罠の「その手番」)
        /// </summary>
        public bool VictimEffectFromNextTurn { get; }

        /// <summary>決まりを指定して作る</summary>
        /// <param name="kind">種類</param>
        /// <param name="visibleToOpponent">相手から見えるか</param>
        /// <param name="limit">持ち主ごとに盤に残しておける数 0 なら上限なし</param>
        /// <param name="lifetime">盤に残る長さ</param>
        /// <param name="damage">止まった駒に与えるダメージ 0 以上</param>
        /// <param name="victimEffect">止まった駒の持ち主にかける続く効果 なければ null</param>
        /// <param name="victimEffectAmount">続く効果の量 効果があれば 1 以上、なければ 0</param>
        /// <param name="victimEffectFromNextTurn">続く効果を、止まった人のその次の手番から効かせるか</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// 種類か残る長さが定義されていない値のとき、置ける数かダメージが負のとき、効果の量が効果のあるなしに合わないとき
        /// </exception>
        /// <exception cref="ArgumentException">ダメージも続く効果もないとき (発動しても何も起きない罠になるため)</exception>
        public TrapDefinition(PlacedObjectKind kind, bool visibleToOpponent, int limit, TrapLifetime lifetime, int damage,
            LastingEffectKind? victimEffect = null, int victimEffectAmount = 0, bool victimEffectFromNextTurn = false)
        {
            if (!Enum.IsDefined(typeof(PlacedObjectKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            if (!Enum.IsDefined(typeof(TrapLifetime), lifetime)) throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "定義されていない長さ");
            if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit), limit, "置ける数は 0 (上限なし) 以上");
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage), damage, "ダメージは 0 以上");
            if (victimEffect.HasValue ? victimEffectAmount < 1 : victimEffectAmount != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(victimEffectAmount), victimEffectAmount, "効果があれば量は 1 以上、なければ 0");
            }
            if (damage == 0 && !victimEffect.HasValue)
            {
                throw new ArgumentException("ダメージか続く効果のどちらかが要る", nameof(damage));
            }
            Kind = kind;
            VisibleToOpponent = visibleToOpponent;
            Limit = limit;
            Lifetime = lifetime;
            Damage = damage;
            VictimEffect = victimEffect;
            VictimEffectAmount = victimEffectAmount;
            VictimEffectFromNextTurn = victimEffectFromNextTurn;
        }
    }
}
