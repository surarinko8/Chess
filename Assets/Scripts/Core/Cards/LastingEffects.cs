using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 1 人のプレイヤーにかかっている、しばらく続く効果の欄 (仕様書「カード一覧」、#110、docs/decisions/0024 の 2-A、0030)
    /// 欄に書くのはカードの効果の部品 (<see cref="AddLastingEffect"/> など)、欄を読んで効果を働かせ、期限で戻すのはタイミングの処理 (Timings の既定の処理、docs/decisions/0025)
    /// 読むのは公開し (HUD などの表示、<see cref="GetActive"/>)、書くのは Core の中だけにする (変更は試合を通す約束、docs/decisions/0019)
    /// 種類ごとに、重ねがけできるか (<see cref="IsStackable"/>) と、不利な効果 (デバフ) か (<see cref="IsDebuff"/>) が決まっている (ユーザーの判断、#110)
    /// 罠でかかる効果 (#134) のうち落とし穴と毒の薔薇は、持ち主の次の手番から効く分として書き、次の手番の始めに効かせ始める (<see cref="AddFromOwnNextTurn"/>、docs/decisions/0030 の追記)
    /// </summary>
    public sealed class LastingEffects
    {
        /// <summary>種類の一覧 不利な効果をまとめて消すときに回す 型の初期化で 1 度だけ作る</summary>
        private static readonly LastingEffectKind[] AllKinds = (LastingEffectKind[])Enum.GetValues(typeof(LastingEffectKind));

        /// <summary>鍛冶場の蹄鉄の値引きのうち、持ち主の今の (相手の手番なら次の) 手番の終わりに消える分</summary>
        private int _discountUntilTurnEnd;

        /// <summary>鍛冶場の蹄鉄の値引きのうち、持ち主の次の手番の終わりに消える分 (使った手番に足し、持ち主の手番が終わると上の分に移す)</summary>
        private int _discountUntilNextTurnEnd;

        /// <summary>落とし穴の「移動補助カードを使えない」のうち、持ち主の次の手番から効く分 (まだ効いていない、#134)</summary>
        private int _pendingMoveSupportBan;

        /// <summary>毒の薔薇の「通常の移動のコストが 1 マスにつき +」のうち、持ち主の次の手番から効く分 (まだ効いていない、#134)</summary>
        private int _pendingMoveCostIncrease;

        /// <summary>Core の中でだけ作る プレイヤーの状態 (<see cref="CardPlayer"/>) が 1 つ持つ</summary>
        internal LastingEffects()
        {
        }

        /// <summary>この手番に次に使う攻撃カードのダメージに足す量 (大弩の巻き上げ・騎士の挑戦状) 攻撃カードを使うか、持ち主の手番が終わると 0 に戻る</summary>
        public int AttackDamageBonus { get; private set; }

        /// <summary>
        /// 移動補助カードのコストから引く量 (鍛冶場の蹄鉄) 使った手番と、持ち主の次の手番の終わりまで
        /// 重ねがけできないので、消えるときの違う分が残っていても、大きいほうだけが効く
        /// </summary>
        public int MoveSupportCostDiscount => IsStackable(LastingEffectKind.MoveSupportCostDiscount)
            ? _discountUntilTurnEnd + _discountUntilNextTurnEnd
            : Math.Max(_discountUntilTurnEnd, _discountUntilNextTurnEnd);

        /// <summary>持ち主の駒が受けるダメージから 1 回ごとに引く量 (祝福の鐘) 持ち主の相手の手番が終わると 0 に戻る</summary>
        public int DamageReduction { get; private set; }

        /// <summary>持ち主の次の手番の始めに、その手番に使えるコストへ足す量 (宝物庫の扉) 足したら 0 に戻る</summary>
        public int NextTurnCostBonus { get; private set; }

        /// <summary>持ち主のコストを払うドローに、1 枚ごとに足す量 (霧の帳) 持ち主の手番が終わると 0 に戻る</summary>
        public int DrawCostIncrease { get; private set; }

        /// <summary>
        /// 持ち主の駒の通常の移動にかかる 1 マスあたりのコスト (鉛の足枷) かかっていなければ 0 持ち主の手番が終わると 0 に戻る
        /// ナイトは 1 回あたりのコストが別に決まっている (Timings.LeadShackleRule)
        /// </summary>
        public int LeadShackleCostPerSquare { get; private set; }

        /// <summary>
        /// 自分で動かす移動ができないか (くくり罠、#134) 1 以上なら止まっている 今の手番の終わりに 0 に戻る
        /// 止めるのは通常の移動と移動補助カードの移動で、相手の女王の扇で動かされるのは止めない (ユーザーの判断、#134)
        /// </summary>
        public int MoveLock { get; private set; }

        /// <summary>移動補助カードを使えないか (落とし穴、#134) 1 以上なら使えない 効いている分だけで、次の手番から効く分は含めない 持ち主の手番が終わると 0 に戻る</summary>
        public int MoveSupportBan { get; private set; }

        /// <summary>
        /// 持ち主の駒の通常の移動にかかるコストへ、1 マスにつき足す量 (毒の薔薇、ナイトは 1 回につき、#134)
        /// 効いている分だけで、次の手番から効く分は含めない 持ち主の手番が終わると 0 に戻る
        /// </summary>
        public int MoveCostIncreasePerSquare { get; private set; }

        /// <summary>持ち主の駒が使う攻撃カードのダメージから 1 回ごとに引く量 (朝霧) 持ち主の手番が終わると 0 に戻る</summary>
        public int AttackDamageReduction { get; private set; }

        /// <summary>持ち主の次の手番の始めに回復する量 (薬草の干し場の 1 回目) 回復したら 0 になり、次の次の分がここへ移る</summary>
        private int _healAtNextTurnStart;

        /// <summary>持ち主の次の次の手番の始めに回復する量 (薬草の干し場の 2 回目)</summary>
        private int _healAtSecondTurnStart;

        /// <summary>
        /// 持ち主の次の手番の始めに、その手番に使えるコストから引く量 (借り物の時間・王の関所の相手の分、#136) 引いたら 0 に戻る
        /// 引くのは <see cref="NextTurnCostBonus"/> を足したあと (コストは 0 より下にしない、Timings.NextTurnCostPenaltyRule)
        /// </summary>
        public int NextTurnCostPenalty { get; private set; }

        /// <summary>持ち主の次の手番の始めに引く枚数 (狼煙、#136) 引いたら (手札が上限で引けなかった分も) 0 に戻る</summary>
        public int NextTurnDraw { get; private set; }

        /// <summary>この試合のあいだ、持ち主の攻撃カードのダメージに足す量 (王の賭け、#136) 試合の終わりまで戻らない</summary>
        public int MatchAttackDamageBonus { get; private set; }

        /// <summary>不利な効果 (デバフ) が 1 つでもかかっているか (清めの香炉で消えるものがあるか) 次の手番から効く分も含める</summary>
        public bool HasDebuffs
        {
            get
            {
                foreach (var kind in AllKinds)
                {
                    if (IsDebuff(kind) && GetAmount(kind) > 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// その種類の効果が、不利な効果 (デバフ) か 清めの香炉は、だれがかけたかに関係なく、これが true の種類をすべて消す (ユーザーの判断、#110)
        /// だれの欄に書くかは種類ではなく部品 (<see cref="AddLastingEffect.Target"/>) が決める
        /// </summary>
        /// <param name="kind">種類</param>
        /// <returns>不利な効果なら true、有利な効果なら false</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき</exception>
        public static bool IsDebuff(LastingEffectKind kind)
        {
            switch (kind)
            {
                case LastingEffectKind.AttackDamageBonus:
                case LastingEffectKind.MoveSupportCostDiscount:
                case LastingEffectKind.DamageReduction:
                case LastingEffectKind.NextTurnCostBonus:
                case LastingEffectKind.HealAtTurnStart:
                case LastingEffectKind.NextTurnDraw:
                case LastingEffectKind.MatchAttackDamageBonus:
                    return false;
                case LastingEffectKind.DrawCostIncrease:
                case LastingEffectKind.LeadShackle:
                case LastingEffectKind.MoveLock:
                case LastingEffectKind.MoveSupportBan:
                case LastingEffectKind.MoveCostIncrease:
                case LastingEffectKind.AttackDamageReduction:
                case LastingEffectKind.NextTurnCostPenalty:
                    return true;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }

        /// <summary>
        /// その種類の効果を重ねがけできるか 重ねがけできる種類は、重ねてかけると量を足す できない種類は、何枚使っても 1 枚ぶん (大きいほう) のまま
        /// 基本は重ねがけできる (ユーザーの判断、#110) 今のカードで重ならないのは、大弩の巻き上げ・騎士の挑戦状・鍛冶場の蹄鉄・祝福の鐘・霧の帳・鉛の足枷だけ
        /// 罠でかかる不利な効果 (くくり罠・落とし穴・毒の薔薇) は重なる (毒の薔薇 2 つで 1 マスにつき +2、ユーザーの判断、#134)
        /// 朝霧と薬草の干し場は仕様に重ならないとは書かれていないので、基本どおり重ねがけできる (#137)
        /// #136 の借り物の時間・王の関所の「次の手番のコスト -」、狼煙の「次の手番に引く」、王の賭けの「この試合のあいだ攻撃 +」は、基本のとおり重なる
        /// </summary>
        /// <param name="kind">種類</param>
        /// <returns>重ねがけできるなら true</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき</exception>
        public static bool IsStackable(LastingEffectKind kind)
        {
            switch (kind)
            {
                case LastingEffectKind.NextTurnCostBonus:
                case LastingEffectKind.MoveLock:
                case LastingEffectKind.MoveSupportBan:
                case LastingEffectKind.MoveCostIncrease:
                case LastingEffectKind.AttackDamageReduction:
                case LastingEffectKind.HealAtTurnStart:
                case LastingEffectKind.NextTurnCostPenalty:
                case LastingEffectKind.NextTurnDraw:
                case LastingEffectKind.MatchAttackDamageBonus:
                    return true;
                case LastingEffectKind.AttackDamageBonus:
                case LastingEffectKind.MoveSupportCostDiscount:
                case LastingEffectKind.DamageReduction:
                case LastingEffectKind.DrawCostIncrease:
                case LastingEffectKind.LeadShackle:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }

        /// <summary>
        /// 今かかっている効果を、呼び出し側のバッファに書く (HUD などの表示のため、#110) 量が 0 の欄は含めない
        /// 並びは <see cref="LastingEffectKind"/> の順 鍛冶場の蹄鉄は、消えるときが違う分を別々に書く
        /// 次の手番から効く分 (落とし穴・毒の薔薇) は、効いている分のあとに消えるとき <see cref="LastingEffectExpiry.OwnNextTurn"/> で書く
        /// 画面が表示を直すたびに呼べるよう、一覧は呼び出し側が持って使い回す (docs/decisions/0016 と同じ形)
        /// </summary>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき</exception>
        public void GetActive(List<LastingEffect> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            AddIfActive(results, LastingEffectKind.AttackDamageBonus, AttackDamageBonus, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveSupportCostDiscount, _discountUntilTurnEnd, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveSupportCostDiscount, _discountUntilNextTurnEnd, LastingEffectExpiry.OwnNextTurnEnd);
            AddIfActive(results, LastingEffectKind.DamageReduction, DamageReduction, LastingEffectExpiry.OpponentTurnEnd);
            AddIfActive(results, LastingEffectKind.NextTurnCostBonus, NextTurnCostBonus, LastingEffectExpiry.OwnTurnStart);
            AddIfActive(results, LastingEffectKind.DrawCostIncrease, DrawCostIncrease, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.LeadShackle, LeadShackleCostPerSquare, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveLock, MoveLock, LastingEffectExpiry.CurrentTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveSupportBan, MoveSupportBan, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveSupportBan, _pendingMoveSupportBan, LastingEffectExpiry.OwnNextTurn);
            AddIfActive(results, LastingEffectKind.MoveCostIncrease, MoveCostIncreasePerSquare, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.MoveCostIncrease, _pendingMoveCostIncrease, LastingEffectExpiry.OwnNextTurn);
            AddIfActive(results, LastingEffectKind.AttackDamageReduction, AttackDamageReduction, LastingEffectExpiry.OwnTurnEnd);
            AddIfActive(results, LastingEffectKind.HealAtTurnStart, _healAtNextTurnStart, LastingEffectExpiry.OwnTurnStart);
            AddIfActive(results, LastingEffectKind.HealAtTurnStart, _healAtSecondTurnStart, LastingEffectExpiry.OwnSecondTurnStart);
            AddIfActive(results, LastingEffectKind.NextTurnCostPenalty, NextTurnCostPenalty, LastingEffectExpiry.OwnTurnStart);
            AddIfActive(results, LastingEffectKind.NextTurnDraw, NextTurnDraw, LastingEffectExpiry.OwnTurnStart);
            AddIfActive(results, LastingEffectKind.MatchAttackDamageBonus, MatchAttackDamageBonus, LastingEffectExpiry.MatchEnd);
        }

        /// <summary>
        /// 効果をかける (欄に書く) カードの部品が呼ぶ 重ねがけできる種類は量を足し、できない種類は大きいほうにする (<see cref="IsStackable"/>)
        /// 鍛冶場の蹄鉄は、使った手番から持ち主の次の手番の終わりまで効くので、「次の手番の終わりに消える分」に書く
        /// </summary>
        /// <param name="kind">種類</param>
        /// <param name="amount">量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき、<paramref name="kind"/> が定義されていない値のとき</exception>
        internal void Add(LastingEffectKind kind, int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "量は 1 以上");
            }
            var stackable = IsStackable(kind);
            switch (kind)
            {
                case LastingEffectKind.AttackDamageBonus:
                    AttackDamageBonus = Combine(AttackDamageBonus, amount, stackable);
                    break;
                case LastingEffectKind.MoveSupportCostDiscount:
                    _discountUntilNextTurnEnd = Combine(_discountUntilNextTurnEnd, amount, stackable);
                    // 重ならないとき、今の手番の終わりに消える分が新しい分以下なら、新しい分が期限も量も上回るので消しておく (HUD に同じ効果を 2 つ出さないため)
                    if (!stackable && _discountUntilTurnEnd <= _discountUntilNextTurnEnd)
                    {
                        _discountUntilTurnEnd = 0;
                    }
                    break;
                case LastingEffectKind.DamageReduction:
                    DamageReduction = Combine(DamageReduction, amount, stackable);
                    break;
                case LastingEffectKind.NextTurnCostBonus:
                    NextTurnCostBonus = Combine(NextTurnCostBonus, amount, stackable);
                    break;
                case LastingEffectKind.DrawCostIncrease:
                    DrawCostIncrease = Combine(DrawCostIncrease, amount, stackable);
                    break;
                case LastingEffectKind.LeadShackle:
                    LeadShackleCostPerSquare = Combine(LeadShackleCostPerSquare, amount, stackable);
                    break;
                case LastingEffectKind.MoveLock:
                    MoveLock = Combine(MoveLock, amount, stackable);
                    break;
                case LastingEffectKind.MoveSupportBan:
                    MoveSupportBan = Combine(MoveSupportBan, amount, stackable);
                    break;
                case LastingEffectKind.MoveCostIncrease:
                    MoveCostIncreasePerSquare = Combine(MoveCostIncreasePerSquare, amount, stackable);
                    break;
                case LastingEffectKind.AttackDamageReduction:
                    AttackDamageReduction = Combine(AttackDamageReduction, amount, stackable);
                    break;
                case LastingEffectKind.HealAtTurnStart:
                    // 使った手番から数えて、次と次の次の自分の手番の始めに同じ量を回復する
                    _healAtNextTurnStart = Combine(_healAtNextTurnStart, amount, stackable);
                    _healAtSecondTurnStart = Combine(_healAtSecondTurnStart, amount, stackable);
                    break;
                case LastingEffectKind.NextTurnCostPenalty:
                    NextTurnCostPenalty = Combine(NextTurnCostPenalty, amount, stackable);
                    break;
                case LastingEffectKind.NextTurnDraw:
                    NextTurnDraw = Combine(NextTurnDraw, amount, stackable);
                    break;
                case LastingEffectKind.MatchAttackDamageBonus:
                    MatchAttackDamageBonus = Combine(MatchAttackDamageBonus, amount, stackable);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }

        /// <summary>
        /// その種類の欄をすべて 0 に戻す 期限が来たときと、不利な効果を消すとき (清めの香炉) に呼ぶ
        /// 鍛冶場の蹄鉄は、消えるときの違う分をどちらも戻す 落とし穴・毒の薔薇は、次の手番から効く分も戻す
        /// </summary>
        /// <param name="kind">種類</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき</exception>
        internal void Clear(LastingEffectKind kind)
        {
            switch (kind)
            {
                case LastingEffectKind.AttackDamageBonus:
                    AttackDamageBonus = 0;
                    break;
                case LastingEffectKind.MoveSupportCostDiscount:
                    _discountUntilTurnEnd = 0;
                    _discountUntilNextTurnEnd = 0;
                    break;
                case LastingEffectKind.DamageReduction:
                    DamageReduction = 0;
                    break;
                case LastingEffectKind.NextTurnCostBonus:
                    NextTurnCostBonus = 0;
                    break;
                case LastingEffectKind.DrawCostIncrease:
                    DrawCostIncrease = 0;
                    break;
                case LastingEffectKind.LeadShackle:
                    LeadShackleCostPerSquare = 0;
                    break;
                case LastingEffectKind.MoveLock:
                    MoveLock = 0;
                    break;
                case LastingEffectKind.MoveSupportBan:
                    MoveSupportBan = 0;
                    _pendingMoveSupportBan = 0;
                    break;
                case LastingEffectKind.MoveCostIncrease:
                    MoveCostIncreasePerSquare = 0;
                    _pendingMoveCostIncrease = 0;
                    break;
                case LastingEffectKind.AttackDamageReduction:
                    AttackDamageReduction = 0;
                    break;
                case LastingEffectKind.HealAtTurnStart:
                    _healAtNextTurnStart = 0;
                    _healAtSecondTurnStart = 0;
                    break;
                case LastingEffectKind.NextTurnCostPenalty:
                    NextTurnCostPenalty = 0;
                    break;
                case LastingEffectKind.NextTurnDraw:
                    NextTurnDraw = 0;
                    break;
                case LastingEffectKind.MatchAttackDamageBonus:
                    MatchAttackDamageBonus = 0;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }

        /// <summary>
        /// 持ち主の手番が終わったときに、鍛冶場の蹄鉄の値引きを 1 手番ぶん進める
        /// 今の手番の終わりに消える分を捨て、次の手番の終わりに消える分をそこへ移す
        /// </summary>
        internal void AdvanceMoveSupportCostDiscount()
        {
            _discountUntilTurnEnd = _discountUntilNextTurnEnd;
            _discountUntilNextTurnEnd = 0;
        }

        /// <summary>
        /// 効果を、持ち主の次の手番から効く分としてかける (落とし穴・毒の薔薇の「罠に止まった人のその次の手番」、ユーザーの判断、#134、docs/decisions/0030 に書き足した)
        /// 次の手番の始め (<see cref="ActivatePending"/>) までは効かない 重ねがけできる種類は量を足す
        /// </summary>
        /// <param name="kind">種類 次の手番から効く分を持てるのは <see cref="LastingEffectKind.MoveSupportBan"/> と <see cref="LastingEffectKind.MoveCostIncrease"/> だけ</param>
        /// <param name="amount">量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき、<paramref name="kind"/> が次の手番から効く分を持てない種類のとき</exception>
        internal void AddFromOwnNextTurn(LastingEffectKind kind, int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "量は 1 以上");
            }
            var stackable = IsStackable(kind);
            switch (kind)
            {
                case LastingEffectKind.MoveSupportBan:
                    _pendingMoveSupportBan = Combine(_pendingMoveSupportBan, amount, stackable);
                    break;
                case LastingEffectKind.MoveCostIncrease:
                    _pendingMoveCostIncrease = Combine(_pendingMoveCostIncrease, amount, stackable);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "次の手番から効く分を持てない種類");
            }
        }

        /// <summary>次の手番から効く分を効かせ始める 持ち主の手番の始めに処理が呼ぶ 効いている分に合わせ、次の手番から効く分は 0 に戻す</summary>
        internal void ActivatePending()
        {
            if (_pendingMoveSupportBan > 0)
            {
                MoveSupportBan = Combine(MoveSupportBan, _pendingMoveSupportBan, IsStackable(LastingEffectKind.MoveSupportBan));
                _pendingMoveSupportBan = 0;
            }
            if (_pendingMoveCostIncrease > 0)
            {
                MoveCostIncreasePerSquare = Combine(MoveCostIncreasePerSquare, _pendingMoveCostIncrease, IsStackable(LastingEffectKind.MoveCostIncrease));
                _pendingMoveCostIncrease = 0;
            }
        }

        /// <summary>
        /// 期限が来た効果の、効いている分だけを 0 に戻す 持ち主の手番の終わりに処理が呼ぶ
        /// 罠に止まった手番の終わりにも呼ばれるので、次の手番から効く分は残す (<see cref="Clear"/> は両方を戻す)
        /// </summary>
        /// <param name="kind">種類 <see cref="LastingEffectKind.MoveSupportBan"/> か <see cref="LastingEffectKind.MoveCostIncrease"/></param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が次の手番から効く分を持てない種類のとき</exception>
        internal void ExpireActive(LastingEffectKind kind)
        {
            switch (kind)
            {
                case LastingEffectKind.MoveSupportBan:
                    MoveSupportBan = 0;
                    break;
                case LastingEffectKind.MoveCostIncrease:
                    MoveCostIncreasePerSquare = 0;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "次の手番から効く分を持てない種類");
            }
        }

        /// <summary>
        /// 手番の始めに回復する量を取り出して、次の次の分を次の分へ進める (薬草の干し場) 持ち主の手番の始めに処理が呼ぶ
        /// </summary>
        /// <returns>この手番の始めに回復する量 なければ 0</returns>
        internal int TakeHealAtTurnStart()
        {
            var amount = _healAtNextTurnStart;
            _healAtNextTurnStart = _healAtSecondTurnStart;
            _healAtSecondTurnStart = 0;
            return amount;
        }

        /// <summary>次の手番に足すコストを取り出して 0 に戻す 持ち主の手番の始めに処理が呼ぶ</summary>
        /// <returns>足す量</returns>
        internal int TakeNextTurnCostBonus()
        {
            var bonus = NextTurnCostBonus;
            NextTurnCostBonus = 0;
            return bonus;
        }

        /// <summary>次の手番に引くコストを取り出して 0 に戻す 持ち主の手番の始めに処理が呼ぶ</summary>
        /// <returns>引く量</returns>
        internal int TakeNextTurnCostPenalty()
        {
            var penalty = NextTurnCostPenalty;
            NextTurnCostPenalty = 0;
            return penalty;
        }

        /// <summary>次の手番の始めに引く枚数を取り出して 0 に戻す 持ち主の手番の始めに処理が呼ぶ</summary>
        /// <returns>引く枚数</returns>
        internal int TakeNextTurnDraw()
        {
            var count = NextTurnDraw;
            NextTurnDraw = 0;
            return count;
        }

        /// <summary>
        /// 不利な効果 (デバフ) をすべて消す (清めの香炉) だれがかけたかは見ない 有利な効果は残す (ユーザーの判断、#110)
        /// </summary>
        internal void ClearDebuffs()
        {
            // 種類を足しても直さなくて済むよう、不利な種類かどうかで回す
            foreach (var kind in AllKinds)
            {
                if (IsDebuff(kind))
                {
                    Clear(kind);
                }
            }
        }

        /// <summary>その種類の今の量 (鍛冶場の蹄鉄は効いている量、落とし穴・毒の薔薇は次の手番から効く分も足した量)</summary>
        /// <param name="kind">種類</param>
        /// <returns>量 かかっていなければ 0</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき</exception>
        private int GetAmount(LastingEffectKind kind)
        {
            switch (kind)
            {
                case LastingEffectKind.AttackDamageBonus: return AttackDamageBonus;
                case LastingEffectKind.MoveSupportCostDiscount: return MoveSupportCostDiscount;
                case LastingEffectKind.DamageReduction: return DamageReduction;
                case LastingEffectKind.NextTurnCostBonus: return NextTurnCostBonus;
                case LastingEffectKind.DrawCostIncrease: return DrawCostIncrease;
                case LastingEffectKind.LeadShackle: return LeadShackleCostPerSquare;
                case LastingEffectKind.MoveLock: return MoveLock;
                case LastingEffectKind.MoveSupportBan: return MoveSupportBan + _pendingMoveSupportBan;
                case LastingEffectKind.MoveCostIncrease: return MoveCostIncreasePerSquare + _pendingMoveCostIncrease;
                case LastingEffectKind.AttackDamageReduction: return AttackDamageReduction;
                case LastingEffectKind.HealAtTurnStart: return _healAtNextTurnStart + _healAtSecondTurnStart;
                case LastingEffectKind.NextTurnCostPenalty: return NextTurnCostPenalty;
                case LastingEffectKind.NextTurnDraw: return NextTurnDraw;
                case LastingEffectKind.MatchAttackDamageBonus: return MatchAttackDamageBonus;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
        }

        /// <summary>今の量に新しくかけた量を合わせる 重ねがけできれば足し、できなければ大きいほうにする</summary>
        /// <param name="current">今の量</param>
        /// <param name="amount">新しくかけた量</param>
        /// <param name="stackable">重ねがけできるか</param>
        /// <returns>合わせた量</returns>
        private static int Combine(int current, int amount, bool stackable)
        {
            return stackable ? current + amount : Math.Max(current, amount);
        }

        /// <summary>量が 1 以上なら一覧に足す</summary>
        /// <param name="results">足す先</param>
        /// <param name="kind">種類</param>
        /// <param name="amount">量</param>
        /// <param name="expiry">消えるとき</param>
        private static void AddIfActive(List<LastingEffect> results, LastingEffectKind kind, int amount, LastingEffectExpiry expiry)
        {
            if (amount > 0)
            {
                results.Add(new LastingEffect(kind, amount, expiry));
            }
        }
    }
}
