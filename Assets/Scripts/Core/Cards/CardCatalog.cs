using System;
using System.Collections.Generic;
using Chess.Core.Placements;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの ID (docs/design/game-design.md「カード一覧」の ID) からカードを引く一覧 (#107)
    /// カードの定義はここ 1 か所で作り、同じ ID には同じインスタンスを返す (docs/decisions/0018 の 3-A、デッキの検査は参照で数える)
    /// カードは作った後に変わらないので、試合やデッキをまたいで共有してよい コスト・ダメージ・回復量は仕様書の一覧の値 (目安、Q-03 が決まってから調整)
    /// 入れたカードは、効果の部品 (docs/decisions/0024) が揃っているものだけ 攻撃カードは #108 で 16 枚、移動補助カードは #109 で入れた
    /// しばらく続く効果のカード 8 枚と、相手の手札を捨てさせるカード 1 枚は #110 で入れた (docs/decisions/0030) 試合の中の数でダメージが決まる攻撃カードは #120 で入れた
    /// 罠のカード 5 枚と、相手の駒を動かす女王の扇は #134 で入れた (docs/decisions/0033)
    /// 攻撃・回復などの採用カード 5 枚 (四隅のつむじ・流れ星・朝霧・野営の鍋・薬草の干し場) は #137 で入れた
    /// ドロー・手札・コストに関わるカードは #136 で入れた
    /// </summary>
    public static class CardCatalog
    {
        /// <summary>村の井戸 (共通・回復・コスト 1) 自分の駒の体力を 2 回復 (上限 20)</summary>
        public const string CommonVillageWell = "common-village-well";

        /// <summary>王の祝宴 (キング・特殊・コスト 6) 手札が上限の 5 枚になるまで引く</summary>
        public const string KingPavilion = "king-pavilion";

        /// <summary>狼煙台 (ルーク・特殊・コスト 0) この手番に使えるコスト +2、自分の駒に 2 ダメージ、1 回の手番に 1 枚だけ</summary>
        public const string RookBeacon = "rook-beacon";

        /// <summary>公平の天秤 (共通・特殊・コスト 2) 手札が相手より少なければ同じ枚数まで引く (最大 2 枚、上限 5 枚)</summary>
        public const string CommonBalanceScale = "common-balance-scale";

        /// <summary>分かれ道の蹄 (ナイト・攻撃・コスト 2) L 字のうち前寄りの 4 マスにダメージ 4</summary>
        public const string KnightForkRoad = "knight-fork-road";

        /// <summary>跳躍の突撃 (ナイト・攻撃・コスト 3) L 字の 8 マスにダメージ 3</summary>
        public const string KnightLeapingCharge = "knight-leaping-charge";

        /// <summary>一騎討ちの槍 (ナイト・攻撃・コスト 3) 前方へ 2 マス先の 1 マスにダメージ 5</summary>
        public const string KnightJoust = "knight-joust";

        /// <summary>風車への突撃 (ナイト・攻撃・コスト 4) 卍の形の 12 マスにダメージ 2、この手番に自分の駒が移動していれば +2</summary>
        public const string KnightWindmill = "knight-windmill";

        /// <summary>斜光の裁き (ビショップ・攻撃・コスト 3) 斜め 4 方向の盤の端までにダメージ 2</summary>
        public const string BishopDiagonalLight = "bishop-diagonal-light";

        /// <summary>祈りの灯火 (ビショップ・攻撃・コスト 3) 斜め隣の 4 マスにダメージ 2、敵の駒に当たったら自分の駒の体力を 2 回復 (上限 20)</summary>
        public const string BishopCandleVigil = "bishop-candle-vigil";

        /// <summary>矢狭間の斉射 (ルーク・攻撃・コスト 1) 左右へ 2 マスずつ (4 マス) にダメージ 2</summary>
        public const string RookArrowSlits = "rook-arrow-slits";

        /// <summary>破城槌 (ルーク・攻撃・コスト 2) 前方の縦一列の盤の端までにダメージ 3</summary>
        public const string RookBatteringRam = "rook-battering-ram";

        /// <summary>投石機 (ルーク・攻撃・コスト 3) 盤の中央の縦 2 列にダメージ 3、自分の駒がいれば自分にも当たる</summary>
        public const string RookTrebuchet = "rook-trebuchet";

        /// <summary>火矢の雨 (ルーク・攻撃・コスト 4) 上下左右の盤の端までにダメージ 4</summary>
        public const string RookFireVolley = "rook-fire-volley";

        /// <summary>鏡の閃光 (クイーン・攻撃・コスト 4) 縦・横・斜めの 8 方向に 2 マスずつ (16 マス) にダメージ 2</summary>
        public const string QueenMirrorFlash = "queen-mirror-flash";

        /// <summary>黄金の日蝕 (キング・攻撃・コスト 5) 自分の駒を中心とする 5×5 (自分のマスを除く 24 マス) にダメージ 5</summary>
        public const string KingEclipse = "king-eclipse";

        /// <summary>大軍の号令 (キング・攻撃・コスト 7) 自分から見て奥の半分 (32 マス) にダメージ 4、自分の駒がいれば自分にも当たる</summary>
        public const string KingGrandArmy = "king-grand-army";

        /// <summary>祝祭の花火 (キング・攻撃・コスト 7) 盤のすべてのマスにダメージ 5、自分の駒にも当たる</summary>
        public const string KingFireworks = "king-fireworks";

        /// <summary>転がる丸太 (共通・攻撃・コスト 2) 前方 2 マス目の横一列 (8 マス) にダメージ 2</summary>
        public const string CommonLogs = "common-logs";

        /// <summary>つむじ風 (共通・攻撃・コスト 2) 2 マス離れた輪 (5×5 の外側の 16 マス) にダメージ 2</summary>
        public const string CommonWhirlwind = "common-whirlwind";

        /// <summary>行軍の太鼓 (ポーン・移動補助・コスト 2) 斜め前の左か右へ 1 マス進む (行き先が空いていること)、そのあと 1 枚引く</summary>
        public const string PawnWarDrum = "pawn-war-drum";

        /// <summary>
        /// 千鳥足の行軍 (ポーン・移動補助・コスト 3) 斜め前の左か右へ 1 マス進み、続けてもう一度斜め前の左か右へ 1 マス進んでよい (それぞれ行き先が空き、2 回とも数える)
        /// 2 回目は 2 段階で選び、選ぶか止めるまでほかの操作はできない (ユーザーの判断、docs/decisions/0028)
        /// </summary>
        public const string PawnZigzagMarch = "pawn-zigzag-march";

        /// <summary>峠越え (ナイト・移動補助・コスト 1) L 字で 1 回移動する (間の駒は飛び越える、敵の駒がいるマスは選べない)</summary>
        public const string KnightMountainPass = "knight-mountain-pass";

        /// <summary>退き駆け (ナイト・移動補助・コスト 2) L 字のうち後ろの 4 マスへ移動する (飛び越える、止まるマスは空き)、移動したら 1 枚引く</summary>
        public const string KnightRetreat = "knight-retreat";

        /// <summary>陽動の蹄 (ナイト・移動補助・コスト 2) L 字で移動する (止まるマスは空き)、移動する前にいたマスのまわり 8 マスの相手の駒に 2 ダメージ</summary>
        public const string KnightFeint = "knight-feint";

        /// <summary>回廊の曲がり角 (ビショップ・移動補助・コスト 1) 上下左右のどれか 1 方向へ 1 マス進む (行き先が空いていること)</summary>
        public const string BishopCloisterTurn = "bishop-cloister-turn";

        /// <summary>祈りの一歩 (ビショップ・移動補助・コスト 2) 上下左右のどれか 1 方向へ 1 マス進む (行き先が空いていること)、そのあと 1 枚引く</summary>
        public const string BishopPrayerStep = "bishop-prayer-step";

        /// <summary>鉄の轍 (ルーク・移動補助・コスト 1) 上下左右のどれか 1 方向へまっすぐ 3 マスまで進む (途中に駒があればその手前まで)</summary>
        public const string RookIronRuts = "rook-iron-ruts";

        /// <summary>攻城塔 (ルーク・移動補助・コスト 3) 上下左右のどれか 1 方向へまっすぐ 2 マスまで進む (手前まで)、進んだ先の上下左右の隣の相手の駒にダメージ 3</summary>
        public const string RookSiegeTower = "rook-siege-tower";

        /// <summary>
        /// 入れ替えの仮面 (クイーン・移動補助・コスト 4) 自分の駒と相手の駒の位置を入れ替える、1 回の手番に 1 枚だけ
        /// 対象は選ばせず、入れ替えは移動として扱わない (ユーザーの判断、docs/decisions/0028)
        /// </summary>
        public const string QueenMasks = "queen-masks";

        /// <summary>王の抜け道 (キング・移動補助・コスト 5) 盤の空いているマスのどこへでも移動する、1 回の手番に 1 枚だけ</summary>
        public const string KingSecretPassage = "king-secret-passage";

        /// <summary>斜めの抜け道 (共通・移動補助・コスト 1) 斜めに 1 マス移動する</summary>
        public const string CommonHiddenPath = "common-hidden-path";

        /// <summary>渡し舟 (共通・移動補助・コスト 1) 上下左右のどれか 1 方向へ 2 マス先へ移動する (間の駒は飛び越える、止まるマスは空き)</summary>
        public const string CommonFerry = "common-ferry";

        /// <summary>大弩の巻き上げ (ルーク・特殊・コスト 1) この手番に次に使う攻撃カードのダメージ +2</summary>
        public const string RookBallista = "rook-ballista";

        /// <summary>騎士の挑戦状 (ナイト・特殊・コスト 1) 1 枚引く、相手の駒が L 字の位置にいれば、この手番に次に使う攻撃カードのダメージ +2</summary>
        public const string KnightGauntlet = "knight-gauntlet";

        /// <summary>鍛冶場の蹄鉄 (ナイト・特殊・コスト 2) 1 枚引く、次の自分の手番の終わりまで移動補助カードのコスト -1 (0 より下がらない)</summary>
        public const string KnightSmithy = "knight-smithy";

        /// <summary>祝福の鐘 (ビショップ・回復・コスト 4) 自分の駒の体力を 3 回復 (上限 20)、次の相手の手番の終わりまで自分の駒が受けるダメージを 1 回ごとに -1</summary>
        public const string BishopBellTower = "bishop-bell-tower";

        /// <summary>宝物庫の扉 (キング・特殊・コスト 1) 次の自分の手番に使えるコスト +2、1 回の手番に 1 枚だけ</summary>
        public const string KingTreasury = "king-treasury";

        /// <summary>霧の帳 (クイーン・特殊・コスト 2) 相手の次の手番、ドローのコストが 1 枚ごとに +1</summary>
        public const string QueenFogVeil = "queen-fog-veil";

        /// <summary>鉛の足枷 (クイーン・特殊・コスト 2) 相手の次の手番、相手の駒の通常の移動のコストが 1 マスにつき 2 (ナイトは 1 回につき 3、移動補助カードの移動には効かない)</summary>
        public const string QueenLeadShackle = "queen-lead-shackle";

        /// <summary>清めの香炉 (ビショップ・特殊・コスト 2) 自分にかかっている不利な効果 (デバフ) を、だれがかけたかに関係なくすべて消す、そのあと 1 枚引く</summary>
        public const string BishopCenser = "bishop-censer";

        /// <summary>鴉の密書 (クイーン・特殊・コスト 3) 相手の手札からランダムに 1 枚を捨て札にする</summary>
        public const string QueenRavenLetter = "queen-raven-letter";

        /// <summary>女王の錠前 (クイーン・特殊・コスト 4) 相手の次の手番、相手は移動補助カードを使えない (#141、続く効果 MoveSupportBan の欄を使う)</summary>
        public const string QueenPadlock = "queen-padlock";

        /// <summary>行軍の刻み目 (ポーン・攻撃・コスト 3) 前方 1 マスの横 3 マスにダメージ、ダメージはこの試合で斜め前に 1 マス動いた回数と同じ (最大 8)</summary>
        public const string PawnMarchTally = "pawn-march-tally";

        /// <summary>祈りの数珠 (ビショップ・攻撃・コスト 3) 斜め 4 方向へ 2 マスずつ (8 マス) にダメージ、ダメージはこの試合で自分の駒が回復した回数と同じ (最大 6)</summary>
        public const string BishopLitany = "bishop-litany";

        /// <summary>
        /// 鎖の一閃 (クイーン・攻撃・コスト 3) 縦・横・斜めのどれか 1 方向を選び、盤の端までにダメージ 3、相手の駒が直前の手番に通常の移動をしていなければ +3
        /// 方向は向きごとの隣のマスから選び、移動補助カードの行き先と同じ口で渡す (ユーザーの判断、docs/decisions/0032)
        /// </summary>
        public const string QueenChainLash = "queen-chain-lash";

        /// <summary>霧の刃 (クイーン・攻撃・コスト 3) 8 方向の 2 マス目の 8 マスにダメージ 2、相手の手札が 3 枚以下なら +2</summary>
        public const string QueenFogBlade = "queen-fog-blade";

        /// <summary>浪費の報い (クイーン・攻撃・コスト 3) 8 方向の盤の端までにダメージ、ダメージは直前の相手の手番に相手がカードとドローで使ったコストと同じ (最大 5)</summary>
        public const string QueenSpentGold = "queen-spent-gold";

        /// <summary>足音の代償 (クイーン・攻撃・コスト 4) 8 方向の盤の端までにダメージ、ダメージは直前の相手の手番に相手が移動で使ったコストと同じ (最大 5)</summary>
        public const string QueenTollOfSteps = "queen-toll-of-steps";
        /// <summary>
        /// くくり罠 (共通・特殊・コスト 1) 罠: 盤の空きマス 1 つに置く (相手には見えない) 相手の駒が止まると、その手番その駒はそれ以上移動できない
        /// 発動するまで残る、1 つまで
        /// </summary>
        public const string CommonSnare = "common-snare";

        /// <summary>
        /// 落とし穴 (ナイト・特殊・コスト 2) 罠: 自分の駒から L 字の位置の空きマス 1 つに置く (相手には見えない)
        /// 相手の駒が止まると 3 ダメージ、止まった人のその次の手番は移動補助カードを使えない 発動するまで残る、1 つまで
        /// </summary>
        public const string KnightPitfall = "knight-pitfall";

        /// <summary>
        /// 毒の薔薇 (クイーン・特殊・コスト 2) 罠: 自分の駒から 8 方向で 3 マス以内の空きマス 1 つに置く (相手には見えない)
        /// 相手の駒が止まると 3 ダメージ、止まった人のその次の手番は通常の移動のコストが 1 マスにつき +1 (ナイトは 1 回につき +1) 発動するまで残る、2 つまで
        /// </summary>
        public const string QueenPoisonRose = "queen-poison-rose";

        /// <summary>
        /// 四方の鉄菱 (共通・特殊・コスト 2) 罠: 自分の駒の上下左右の隣の空きマスに撒き菱を置く (相手から見える)
        /// 相手の駒が止まるたびに 2 ダメージ 発動しても消えず、相手の次の手番の終わりまで残る
        /// </summary>
        public const string CommonCaltrops = "common-caltrops";

        /// <summary>角灯 (共通・特殊・コスト 1) 盤にある罠をすべて自分から見えるようにする (相手の見えない罠も)、そのあと 1 枚引く</summary>
        public const string CommonLantern = "common-lantern";

        /// <summary>
        /// 女王の扇 (クイーン・特殊・コスト 2) 相手の駒を縦・横・斜めのどれか 1 方向へ 1 マス動かす (動かす先が空いているときだけ)
        /// 動かした先が罠のマスなら罠が発動する
        /// </summary>
        public const string QueenFan = "queen-fan";

        /// <summary>四隅のつむじ (共通・攻撃・コスト 3) 盤の四隅の 2×2 (16 マス) にダメージ 3、自分の駒がその範囲にいれば自分にも当たる</summary>
        public const string CommonFourWinds = "common-four-winds";

        /// <summary>流れ星 (共通・攻撃・コスト 4) 相手の駒を中心とする 3×3 から無作為に 3 マスにダメージ 4、自分の駒がそのマスにいれば自分にも当たる</summary>
        public const string CommonFallingStar = "common-falling-star";

        /// <summary>朝霧 (共通・特殊・コスト 2) 相手の次の手番、相手の攻撃カードのダメージ -1 (0 まで)</summary>
        public const string CommonMorningFog = "common-morning-fog";

        /// <summary>野営の鍋 (共通・回復・コスト 3) 自分の駒の体力を、自分の手札の枚数と同じだけ回復 (このカードは数えない、上限 20)</summary>
        public const string CommonFieldKitchen = "common-field-kitchen";

        /// <summary>薬草の干し場 (共通・回復・コスト 2) 自分の駒の体力を 1 回復、次と、その次の自分の手番の始めにそれぞれ 2 回復 (上限 20)</summary>
        public const string CommonHerbDrying = "common-herb-drying";

        /// <summary>流れ着いた瓶 (共通・特殊・コスト 2) 2 枚引く (手札の上限 5 枚まで)</summary>
        public const string CommonBottles = "common-bottles";

        /// <summary>狼煙 (共通・特殊・コスト 2) 次の自分の手番の始めに 2 枚引く (手札の上限 5 枚まで)</summary>
        public const string CommonSignalFire = "common-signal-fire";

        /// <summary>槍の隊列 (ポーン・特殊・コスト 1) 1 枚引く、この手番に斜め前に 1 マス動いていればもう 1 枚引く (手札の上限 5 枚まで)</summary>
        public const string PawnSpearWall = "pawn-spear-wall";

        /// <summary>借り物の時間 (共通・特殊・コスト 0) この手番に使えるコスト +2、次の自分の手番に使えるコスト -3</summary>
        public const string CommonBorrowedTime = "common-borrowed-time";

        /// <summary>王の関所 (キング・特殊・コスト 5) 相手の次の手番に使えるコスト -2、自分の次の手番に使えるコスト +2、1 回の手番に 1 枚だけ</summary>
        public const string KingTollGate = "king-toll-gate";

        /// <summary>
        /// 古い地図 (共通・特殊・コスト 1) デッキの上から 3 枚を見て 1 枚を手札に加え、残りを好きな順でデッキの上に戻す (手札の上限 5 枚まで)
        /// 使ってから選ぶ段階に入る デッキが 3 枚より少なければあるだけ見て、0 枚なら効果はないが使える (ユーザーの判断、docs/decisions/0036)
        /// </summary>
        public const string CommonOldMap = "common-old-map";

        /// <summary>
        /// 拾い物 (共通・特殊・コスト 2) 自分の捨て札から 1 枚を選んで手札に加える (手札の上限 5 枚まで)
        /// 使ってから選ぶ段階に入る 使った拾い物自身は選べず、ほかに捨て札がなければ使えない (ユーザーの判断、docs/decisions/0036)
        /// </summary>
        public const string CommonScavenger = "common-scavenger";

        /// <summary>
        /// 王の賭け (キング・特殊・コスト 5) 自分の駒の体力を半分 (切り捨て) にし、この試合のあいだ自分の攻撃カードのダメージ +2、各プレイヤーが 1 試合に 1 枚だけ
        /// 体力はダメージではなく直接半分にし、1 より下にしない (ユーザーの判断、docs/decisions/0036)
        /// </summary>
        public const string KingAllIn = "king-all-in";

        /// <summary>ID からカードへの対応 型の初期化で 1 度だけ作り、以後は変えない</summary>
        private static readonly Dictionary<string, Card> CardsById = CreateCards();

        /// <summary>入っているカードの ID の一覧</summary>
        public static IReadOnlyCollection<string> Ids => CardsById.Keys;

        /// <summary>ID のカードを引く</summary>
        /// <param name="id">カードの ID</param>
        /// <param name="card">見つかったカード 見つからなければ null</param>
        /// <returns>見つかれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> が null のとき</exception>
        public static bool TryGet(string id, out Card card)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            return CardsById.TryGetValue(id, out card);
        }

        /// <summary>ID のカードを返す</summary>
        /// <param name="id">カードの ID</param>
        /// <returns>カード 同じ ID なら同じインスタンス</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> が null のとき</exception>
        /// <exception cref="KeyNotFoundException">知らない ID のとき</exception>
        public static Card Get(string id)
        {
            if (!TryGet(id, out var card))
            {
                throw new KeyNotFoundException("カタログにないカードの ID: " + id);
            }
            return card;
        }

        /// <summary>仕様書の「カード一覧」の値でカードを作る</summary>
        /// <returns>ID からカードへの対応</returns>
        private static Dictionary<string, Card> CreateCards()
        {
            return new Dictionary<string, Card>
            {
                [CommonVillageWell] = new HealCard("村の井戸", 1, DeckType.Common, 2),
                [KingPavilion] = new SpecialCard("王の祝宴", 6, DeckType.King, new CardEffect[] { new FillHandEffect() }),
                // 1 回の手番に 1 枚だけの条件を先頭に置き、使えないときにほかの部品の確かめをしなくて済むようにする
                [RookBeacon] = new SpecialCard("狼煙台", 0, DeckType.Rook, new CardEffect[]
                {
                    new OncePerTurnEffect(), new AddTurnCostEffect(2), new SelfDamageEffect(2),
                }),
                [CommonBalanceScale] = new SpecialCard("公平の天秤", 2, DeckType.Common, new CardEffect[] { new CatchUpHandEffect(2) }),

                // 攻撃カード (#108) 自分にも当たる (friendlyFire が true) のは、投石機・大軍の号令・祝祭の花火だけ
                [KnightForkRoad] = new AttackCard("分かれ道の蹄", 2, DeckType.Knight, RangeShapes.KnightForward(), 4, false),
                [KnightLeapingCharge] = new AttackCard("跳躍の突撃", 3, DeckType.Knight, RangeShapes.KnightMoves(), 3, false),
                [KnightJoust] = new AttackCard("一騎討ちの槍", 3, DeckType.Knight, RangeShapes.ForwardSquare(2), 5, false),
                [KnightWindmill] = new AttackCard("風車への突撃", 4, DeckType.Knight, RangeShapes.Pinwheel(),
                    new BonusDamage(new FixedDamage(2), new MovedThisTurnCondition(), 2), false),
                [BishopDiagonalLight] = new AttackCard("斜光の裁き", 3, DeckType.Bishop, RangeShapes.DiagonalLines(), 2, false),
                // 回復は攻撃のあとに並べ、攻撃の部品が書いた「敵に当たったか」を読む (docs/decisions/0026)
                [BishopCandleVigil] = new AttackCard("祈りの灯火", 3, DeckType.Bishop, RangeShapes.DiagonalNeighbors(), new FixedDamage(2), false,
                    new CardEffect[] { new ConditionalEffect(new HitEnemyCondition(), new HealEffect(2)) }),
                [RookArrowSlits] = new AttackCard("矢狭間の斉射", 1, DeckType.Rook, RangeShapes.Sideways(2), 2, false),
                [RookBatteringRam] = new AttackCard("破城槌", 2, DeckType.Rook, RangeShapes.ForwardLine(), 3, false),
                [RookTrebuchet] = new AttackCard("投石機", 3, DeckType.Rook, RangeShapes.CenterColumns(), 3, true),
                [RookFireVolley] = new AttackCard("火矢の雨", 4, DeckType.Rook, RangeShapes.OrthogonalLines(), 4, false),
                [QueenMirrorFlash] = new AttackCard("鏡の閃光", 4, DeckType.Queen, RangeShapes.EightDirections(2), 2, false),
                [KingEclipse] = new AttackCard("黄金の日蝕", 5, DeckType.King, RangeShapes.SquareAround(2), 5, false),
                [KingGrandArmy] = new AttackCard("大軍の号令", 7, DeckType.King, RangeShapes.FarHalf(), 4, true),
                [KingFireworks] = new AttackCard("祝祭の花火", 7, DeckType.King, RangeShapes.WholeBoard(), 5, true),
                [CommonLogs] = new AttackCard("転がる丸太", 2, DeckType.Common, RangeShapes.ForwardRow(2), 2, false),
                [CommonWhirlwind] = new AttackCard("つむじ風", 2, DeckType.Common, RangeShapes.Ring(2), 2, false),

                // 試合の中の数でダメージが決まる攻撃カード (#120) 数える値はプレイヤーの状態の欄にあり、既定のタイミングの処理が数える (docs/decisions/0025)
                [PawnMarchTally] = new AttackCard("行軍の刻み目", 3, DeckType.Pawn, RangeShapes.ForwardThree(),
                    new CountDamage(CountKind.ForwardDiagonalSteps, 8), false),
                [BishopLitany] = new AttackCard("祈りの数珠", 3, DeckType.Bishop, RangeShapes.DiagonalSquares(2),
                    new CountDamage(CountKind.HealCount, 6), false),
                [QueenChainLash] = new AttackCard("鎖の一閃", 3, DeckType.Queen, RangeShapes.ChosenEightDirectionLine(),
                    new BonusDamage(new FixedDamage(3), new OpponentNoNormalMoveCondition(), 3), false),
                [QueenFogBlade] = new AttackCard("霧の刃", 3, DeckType.Queen, RangeShapes.EightDirectionsAt(2),
                    new BonusDamage(new FixedDamage(2), new OpponentHandAtMostCondition(3), 2), false),
                // 直前の相手の手番の値は、相手の「その人の手番の値」の欄を読む (docs/decisions/0032)
                [QueenSpentGold] = new AttackCard("浪費の報い", 3, DeckType.Queen, RangeShapes.EightDirectionLines(),
                    new CountDamage(CountKind.OpponentCardAndDrawCost, 5), false),
                [QueenTollOfSteps] = new AttackCard("足音の代償", 4, DeckType.Queen, RangeShapes.EightDirectionLines(),
                    new CountDamage(CountKind.OpponentMoveCost, 5), false),

                // 移動補助カード (#109) 行き先はカードが出す候補のマスから選ぶ (docs/decisions/0024 の 3-A) 入れ替えの仮面だけは選ばない
                // 移動のあとに起きる効果 (引く・ダメージ) は移動の部品の後ろに並べ、動いたあとの位置や記録を読む (docs/decisions/0026 の 1-A)
                [PawnWarDrum] = new MoveSupportCard("行軍の太鼓", 2, DeckType.Pawn, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.ForwardDiagonalStep()), new DrawEffect(1),
                }),
                // 2 回目は続きの移動として記録し、試合が 2 回目を選ぶ途中の状態にする (docs/decisions/0028)
                [PawnZigzagMarch] = new MoveSupportCard("千鳥足の行軍", 3, DeckType.Pawn, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.ForwardDiagonalStep()), new FollowUpMoveEffect(new MoveEffect(MoveShapes.ForwardDiagonalStep())),
                }),
                [KnightMountainPass] = new MoveSupportCard("峠越え", 1, DeckType.Knight, new CardEffect[] { new MoveEffect(MoveShapes.KnightMoves()) }),
                [KnightRetreat] = new MoveSupportCard("退き駆け", 2, DeckType.Knight, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.KnightBackward()), new DrawEffect(1),
                }),
                // ダメージの範囲は移動の部品が書いた「移動する前にいたマス」を中心にする
                [KnightFeint] = new MoveSupportCard("陽動の蹄", 2, DeckType.Knight, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.KnightMoves()), new AttackEffect(RangeShapes.AroundMoveOrigin(), 2, false),
                }),
                [BishopCloisterTurn] = new MoveSupportCard("回廊の曲がり角", 1, DeckType.Bishop, new CardEffect[] { new MoveEffect(MoveShapes.Orthogonal(1)) }),
                [BishopPrayerStep] = new MoveSupportCard("祈りの一歩", 2, DeckType.Bishop, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.Orthogonal(1)), new DrawEffect(1),
                }),
                [RookIronRuts] = new MoveSupportCard("鉄の轍", 1, DeckType.Rook, new CardEffect[] { new MoveEffect(MoveShapes.OrthogonalLine(3)) }),
                // ダメージの範囲は使った駒からの相対なので、移動のあとに並べると進んだ先の隣になる
                [RookSiegeTower] = new MoveSupportCard("攻城塔", 3, DeckType.Rook, new CardEffect[]
                {
                    new MoveEffect(MoveShapes.OrthogonalLine(2)), new AttackEffect(RangeShapes.OrthogonalNeighbors(), 3, false),
                }),
                // 対象は相手の駒に決まっているので行き先を選ばない 移動ではなく位置の入れ替え (docs/decisions/0028)
                [QueenMasks] = new MoveSupportCard("入れ替えの仮面", 4, DeckType.Queen, new CardEffect[]
                {
                    new OncePerTurnEffect(), new SwapWithOpponentEffect(),
                }),
                // 1 回の手番に 1 枚だけの条件を先頭に置き、使えないときに盤のすべてのマスを確かめなくて済むようにする
                [KingSecretPassage] = new MoveSupportCard("王の抜け道", 5, DeckType.King, new CardEffect[]
                {
                    new OncePerTurnEffect(), new MoveEffect(MoveShapes.AnyFreeSquare()),
                }),
                [CommonHiddenPath] = new MoveSupportCard("斜めの抜け道", 1, DeckType.Common, new CardEffect[] { new MoveEffect(MoveShapes.DiagonalStep()) }),
                [CommonFerry] = new MoveSupportCard("渡し舟", 1, DeckType.Common, new CardEffect[] { new MoveEffect(MoveShapes.Orthogonal(2)) }),

                // しばらく続く効果のカード (#110) 部品は欄 (LastingEffects) に書くだけで、働かせて期限で戻すのはタイミングの既定の処理 (docs/decisions/0025、0030)
                [RookBallista] = new SpecialCard("大弩の巻き上げ", 1, DeckType.Rook, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.AttackDamageBonus, 2, LastingEffectTarget.User),
                }),
                // L 字の位置にいるかは攻撃の範囲と同じ形で調べる 引いても駒は動かないので、条件は引く前でも後でも同じ
                [KnightGauntlet] = new SpecialCard("騎士の挑戦状", 1, DeckType.Knight, new CardEffect[]
                {
                    new DrawEffect(1),
                    new ConditionalEffect(new OpponentInRangeCondition(RangeShapes.KnightMoves()), new AddLastingEffect(LastingEffectKind.AttackDamageBonus, 2, LastingEffectTarget.User)),
                }),
                [KnightSmithy] = new SpecialCard("鍛冶場の蹄鉄", 2, DeckType.Knight, new CardEffect[]
                {
                    new DrawEffect(1), new AddLastingEffect(LastingEffectKind.MoveSupportCostDiscount, 1, LastingEffectTarget.User),
                }),
                [BishopBellTower] = new HealCard("祝福の鐘", 4, DeckType.Bishop, 3, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.DamageReduction, 1, LastingEffectTarget.User),
                }),
                // 1 回の手番に 1 枚だけの条件を先頭に置く (狼煙台と同じ)
                [KingTreasury] = new SpecialCard("宝物庫の扉", 1, DeckType.King, new CardEffect[]
                {
                    new OncePerTurnEffect(), new AddLastingEffect(LastingEffectKind.NextTurnCostBonus, 2, LastingEffectTarget.User),
                }),
                [QueenFogVeil] = new SpecialCard("霧の帳", 2, DeckType.Queen, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.DrawCostIncrease, 1, LastingEffectTarget.Opponent),
                }),
                // 量は 1 マスあたりのコスト ナイトの 1 回あたりのコスト 3 はタイミングの処理 (LeadShackleRule) が持つ
                [QueenLeadShackle] = new SpecialCard("鉛の足枷", 2, DeckType.Queen, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.LeadShackle, 2, LastingEffectTarget.Opponent),
                }),
                // 仕様の文の順に、消してから引く
                [BishopCenser] = new SpecialCard("清めの香炉", 2, DeckType.Bishop, new CardEffect[]
                {
                    new CleanseEffect(), new DrawEffect(1),
                }),
                [QueenRavenLetter] = new SpecialCard("鴉の密書", 3, DeckType.Queen, new CardEffect[] { new DiscardRandomEffect() }),
                // 相手の欄に書く 「次の手番まで」は使ったときから (docs/decisions/0030) 効かせて戻すのは MoveSupportBanRule
                [QueenPadlock] = new SpecialCard("女王の錠前", 4, DeckType.Queen, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.MoveSupportBan, 1, LastingEffectTarget.Opponent),
                }),

                // 罠のカード (#134) 部品は置き場に置くだけで、発動させて期限で取り除くのはタイミングの既定の処理 (TrapRule、docs/decisions/0033)
                // 止まった人にかける効果は続く効果の欄に書く くくり罠はすぐ効き、落とし穴と毒の薔薇は止まった人のその次の手番に効く (ユーザーの判断)
                [CommonSnare] = new SpecialCard("くくり罠", 1, DeckType.Common, new CardEffect[]
                {
                    new PlaceTrapEffect(new TrapDefinition(PlacedObjectKind.Snare, false, 1, TrapLifetime.UntilTriggered, 0,
                        LastingEffectKind.MoveLock, 1), MoveShapes.AnyFreeSquare()),
                }),
                [KnightPitfall] = new SpecialCard("落とし穴", 2, DeckType.Knight, new CardEffect[]
                {
                    new PlaceTrapEffect(new TrapDefinition(PlacedObjectKind.Pitfall, false, 1, TrapLifetime.UntilTriggered, 3,
                        LastingEffectKind.MoveSupportBan, 1, true), MoveShapes.KnightMoves()),
                }),
                [QueenPoisonRose] = new SpecialCard("毒の薔薇", 2, DeckType.Queen, new CardEffect[]
                {
                    new PlaceTrapEffect(new TrapDefinition(PlacedObjectKind.PoisonRose, false, 2, TrapLifetime.UntilTriggered, 3,
                        LastingEffectKind.MoveCostIncrease, 1, true), MoveShapes.EightDirectionsWithin(3)),
                }),
                // 上限は書かれていないので 0 (上限なし、ユーザーの判断) 空いた隣のすべてに置く
                [CommonCaltrops] = new SpecialCard("四方の鉄菱", 2, DeckType.Common, new CardEffect[]
                {
                    new PlaceTrapEffect(new TrapDefinition(PlacedObjectKind.Caltrops, true, 0, TrapLifetime.UntilOpponentTurnEnd, 2),
                        MoveShapes.Orthogonal(1), true),
                }),
                // 仕様の文の順に、見えるようにしてから引く
                [CommonLantern] = new SpecialCard("角灯", 1, DeckType.Common, new CardEffect[]
                {
                    new RevealTrapsEffect(), new DrawEffect(1),
                }),
                [QueenFan] = new SpecialCard("女王の扇", 2, DeckType.Queen, new CardEffect[] { new PushOpponentEffect(MoveShapes.Neighbors()) }),
                // 攻撃・回復などの採用カード (#137) 自分にも当たる攻撃 (四隅のつむじ・流れ星) は friendlyFire が true
                [CommonFourWinds] = new AttackCard("四隅のつむじ", 3, DeckType.Common, RangeShapes.Corners(2), 3, true),
                // 3 マスは試合の乱数で選ぶ (docs/decisions/0030 の 7-A)
                [CommonFallingStar] = new AttackCard("流れ星", 4, DeckType.Common, RangeShapes.RandomAroundOpponent(1, 3), 4, true),
                [CommonMorningFog] = new SpecialCard("朝霧", 2, DeckType.Common, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.AttackDamageReduction, 1, LastingEffectTarget.Opponent),
                }),
                [CommonFieldKitchen] = new HealCard("野営の鍋", 3, DeckType.Common, new HandCountHeal()),
                // 使ったときの 1 回復のあと、次と次の次の自分の手番の始めの 2 回復を欄に書く
                [CommonHerbDrying] = new HealCard("薬草の干し場", 2, DeckType.Common, 1, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.HealAtTurnStart, 2, LastingEffectTarget.User),
                }),

                // ドロー・手札・コストに関わるカード (#136) 効果で引くときはドローのコストを払わず、回数にも数えない (docs/decisions/0024)
                [CommonBottles] = new SpecialCard("流れ着いた瓶", 2, DeckType.Common, new CardEffect[] { new DrawEffect(2) }),
                // 次の手番の始めに引くのはタイミングの処理 (Timings.NextTurnDrawRule) 部品は欄に書くだけ (docs/decisions/0030)
                [CommonSignalFire] = new SpecialCard("狼煙", 2, DeckType.Common, new CardEffect[]
                {
                    new AddLastingEffect(LastingEffectKind.NextTurnDraw, 2, LastingEffectTarget.User),
                }),
                // 斜め前に動いたかは、引く前でも後でも同じ (引いても駒は動かない)
                [PawnSpearWall] = new SpecialCard("槍の隊列", 1, DeckType.Pawn, new CardEffect[]
                {
                    new DrawEffect(1), new ConditionalEffect(new ForwardDiagonalStepThisTurnCondition(), new DrawEffect(1)),
                }),
                // 次の手番の -3 は自分にかける不利な効果 (清めの香炉で消える、docs/decisions/0030)
                [CommonBorrowedTime] = new SpecialCard("借り物の時間", 0, DeckType.Common, new CardEffect[]
                {
                    new AddTurnCostEffect(2), new AddLastingEffect(LastingEffectKind.NextTurnCostPenalty, 3, LastingEffectTarget.User),
                }),
                // 1 回の手番に 1 枚だけの条件を先頭に置く (狼煙台と同じ) 自分の +2 は宝物庫の扉と同じ欄に書く
                [KingTollGate] = new SpecialCard("王の関所", 5, DeckType.King, new CardEffect[]
                {
                    new OncePerTurnEffect(),
                    new AddLastingEffect(LastingEffectKind.NextTurnCostPenalty, 2, LastingEffectTarget.Opponent),
                    new AddLastingEffect(LastingEffectKind.NextTurnCostBonus, 2, LastingEffectTarget.User),
                }),
                // 選ぶのは使ったあとの段階 部品は候補を数えて記録するだけで、試合が選ぶ途中にする (docs/decisions/0036)
                [CommonOldMap] = new SpecialCard("古い地図", 1, DeckType.Common, new CardEffect[] { new LookAtDeckTopEffect(3) }),
                [CommonScavenger] = new SpecialCard("拾い物", 2, DeckType.Common, new CardEffect[] { new PickFromDiscardEffect() }),
                // 1 試合に 1 枚だけの条件を先頭に置き、2 枚目では体力を半分にしない
                [KingAllIn] = new SpecialCard("王の賭け", 5, DeckType.King, new CardEffect[]
                {
                    new OncePerMatchEffect(), new HalveHealthEffect(),
                    new AddLastingEffect(LastingEffectKind.MatchAttackDamageBonus, 2, LastingEffectTarget.User),
                }),
            };
        }
    }
}
