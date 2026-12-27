using System;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 対戦中の常時表示 (HUD, Issue #81) に出す値と、その表示用の文字列。
    /// 手番・ターン数・手番の人の残りコスト・両者の体力を、試合から写し取って持つ。
    /// docs/decisions/0013 の方針で、前回の値と比べて変わったときだけ表示を直すため、値として等しいか比べられる (<see cref="IEquatable{T}"/>)。
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる (docs/decisions/0010)。
    /// </summary>
    public readonly struct HudState : IEquatable<HudState>
    {
        /// <summary>今の手番のプレイヤー。</summary>
        public PlayerSide ActivePlayer { get; }

        /// <summary>先攻 (白) のプレイヤー。もう一方が後攻 (黒) (Q-06)。</summary>
        public PlayerSide FirstPlayer { get; }

        /// <summary>今のターン数。</summary>
        public int Turn { get; }

        /// <summary>最終ターン (打ち切りのターン数)。GameConfig から読んだ値で、ここでは決めない。</summary>
        public int TurnLimit { get; }

        /// <summary>手番の人の残りコスト。</summary>
        public int Cost { get; }

        /// <summary>1P の駒の体力。</summary>
        public int Player1Health { get; }

        /// <summary>1P の駒の体力の上限。</summary>
        public int Player1MaxHealth { get; }

        /// <summary>2P の駒の体力。</summary>
        public int Player2Health { get; }

        /// <summary>2P の駒の体力の上限。</summary>
        public int Player2MaxHealth { get; }

        /// <summary>値を指定して作る。</summary>
        /// <param name="activePlayer">手番のプレイヤー。</param>
        /// <param name="firstPlayer">先攻のプレイヤー。</param>
        /// <param name="turn">今のターン数。</param>
        /// <param name="turnLimit">最終ターン。</param>
        /// <param name="cost">手番の人の残りコスト。</param>
        /// <param name="player1Health">1P の体力。</param>
        /// <param name="player1MaxHealth">1P の体力の上限。</param>
        /// <param name="player2Health">2P の体力。</param>
        /// <param name="player2MaxHealth">2P の体力の上限。</param>
        public HudState(PlayerSide activePlayer, PlayerSide firstPlayer, int turn, int turnLimit, int cost,
            int player1Health, int player1MaxHealth, int player2Health, int player2MaxHealth)
        {
            ActivePlayer = activePlayer;
            FirstPlayer = firstPlayer;
            Turn = turn;
            TurnLimit = turnLimit;
            Cost = cost;
            Player1Health = player1Health;
            Player1MaxHealth = player1MaxHealth;
            Player2Health = player2Health;
            Player2MaxHealth = player2MaxHealth;
        }

        /// <summary>試合の今の値を写し取る。値は読むだけで、試合は変えない。</summary>
        /// <param name="match">試合。始まっていること。</param>
        /// <returns>今の値。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき。</exception>
        public static HudState From(Match<Card> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            PlayerState<Card> active = match.GetPlayer(match.ActivePlayer);
            PlayerState<Card> player1 = match.GetPlayer(PlayerSide.Player1);
            PlayerState<Card> player2 = match.GetPlayer(PlayerSide.Player2);
            return new HudState(
                match.ActivePlayer, match.FirstPlayer, match.TurnNumber, match.TurnLimit, active.RemainingCost,
                player1.Piece.Health.Current, player1.Piece.Health.Max,
                player2.Piece.Health.Current, player2.Piece.Health.Max);
        }

        /// <summary>プレイヤーの表示名 (1P / 2P)。</summary>
        /// <param name="side">プレイヤー。</param>
        /// <returns>表示名。</returns>
        public static string SideLabel(PlayerSide side)
        {
            return side == PlayerSide.Player1 ? "1P" : "2P";
        }

        /// <summary>手番の表示 (例: 「手番: 1P (白)」)。先攻が白、後攻が黒 (Q-06)。</summary>
        /// <returns>文字列。</returns>
        public string ActiveText()
        {
            string color = ActivePlayer == FirstPlayer ? "白" : "黒";
            return $"手番: {SideLabel(ActivePlayer)} ({color})";
        }

        /// <summary>ターン数の表示 (例: 「ターン 3 / 15」)。</summary>
        /// <returns>文字列。</returns>
        public string TurnText()
        {
            return $"ターン {Turn} / {TurnLimit}";
        }

        /// <summary>手番の人の残りコストの表示 (例: 「コスト 3」)。</summary>
        /// <returns>文字列。</returns>
        public string CostText()
        {
            return $"コスト {Cost}";
        }

        /// <summary>プレイヤーの駒の体力の表示 (例: 「1P 体力 8 / 10」)。</summary>
        /// <param name="side">プレイヤー。</param>
        /// <returns>文字列。</returns>
        public string HealthText(PlayerSide side)
        {
            return side == PlayerSide.Player1
                ? $"{SideLabel(side)} 体力 {Player1Health} / {Player1MaxHealth}"
                : $"{SideLabel(side)} 体力 {Player2Health} / {Player2MaxHealth}";
        }

        /// <summary>全部の値が等しいか。</summary>
        /// <param name="other">比べる値。</param>
        /// <returns>等しければ true。</returns>
        public bool Equals(HudState other)
        {
            return ActivePlayer == other.ActivePlayer && FirstPlayer == other.FirstPlayer
                && Turn == other.Turn && TurnLimit == other.TurnLimit && Cost == other.Cost
                && Player1Health == other.Player1Health && Player1MaxHealth == other.Player1MaxHealth
                && Player2Health == other.Player2Health && Player2MaxHealth == other.Player2MaxHealth;
        }

        /// <summary>全部の値が等しいか。</summary>
        /// <param name="obj">比べるもの。</param>
        /// <returns>等しければ true。</returns>
        public override bool Equals(object obj) => obj is HudState other && Equals(other);

        /// <summary>ハッシュ値。</summary>
        /// <returns>ハッシュ値。</returns>
        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(ActivePlayer);
            hash.Add(FirstPlayer);
            hash.Add(Turn);
            hash.Add(TurnLimit);
            hash.Add(Cost);
            hash.Add(Player1Health);
            hash.Add(Player1MaxHealth);
            hash.Add(Player2Health);
            hash.Add(Player2MaxHealth);
            return hash.ToHashCode();
        }
    }
}
