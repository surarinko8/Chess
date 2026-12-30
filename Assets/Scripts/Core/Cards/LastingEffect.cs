using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 今かかっている続く効果の 1 つ (#110、docs/decisions/0030) HUD などが <see cref="LastingEffects.GetActive"/> で読んで表示する
    /// 欄の値を写したもので、変えても試合の状態は変わらない
    /// </summary>
    public readonly struct LastingEffect : IEquatable<LastingEffect>
    {
        /// <summary>種類</summary>
        public LastingEffectKind Kind { get; }

        /// <summary>量 (ダメージ +2 なら 2、鉛の足枷なら 1 マスあたりのコスト) 1 以上</summary>
        public int Amount { get; }

        /// <summary>消えるとき</summary>
        public LastingEffectExpiry Expiry { get; }

        /// <summary>不利な効果 (デバフ) か (清めの香炉で消える) 種類で決まる</summary>
        public bool IsDebuff => LastingEffects.IsDebuff(Kind);

        /// <summary>重ねがけできる効果か 種類で決まる</summary>
        public bool IsStackable => LastingEffects.IsStackable(Kind);

        /// <summary>作る</summary>
        /// <param name="kind">種類</param>
        /// <param name="amount">量</param>
        /// <param name="expiry">消えるとき</param>
        public LastingEffect(LastingEffectKind kind, int amount, LastingEffectExpiry expiry)
        {
            Kind = kind;
            Amount = amount;
            Expiry = expiry;
        }

        /// <summary>種類・量・消えるときがすべて同じか</summary>
        /// <param name="other">比べる相手</param>
        /// <returns>同じなら true</returns>
        public bool Equals(LastingEffect other)
        {
            return Kind == other.Kind && Amount == other.Amount && Expiry == other.Expiry;
        }

        /// <summary>種類・量・消えるときがすべて同じか</summary>
        /// <param name="obj">比べる相手</param>
        /// <returns>同じ <see cref="LastingEffect"/> なら true</returns>
        public override bool Equals(object obj)
        {
            return obj is LastingEffect other && Equals(other);
        }

        /// <summary>種類・量・消えるときから作るハッシュ値</summary>
        /// <returns>ハッシュ値</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(Kind, Amount, Expiry);
        }

        /// <summary>ログやテストの失敗表示用に "AttackDamageBonus 2 (OwnTurnEnd)" の形にする</summary>
        /// <returns>文字列</returns>
        public override string ToString() => $"{Kind} {Amount} ({Expiry})";
    }
}
