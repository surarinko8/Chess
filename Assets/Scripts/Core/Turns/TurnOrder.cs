using System;
using Chess.Core.Pieces;

namespace Chess.Core.Turns
{
    /// <summary>
    /// 手番の順番とターンの数え方 (docs/design/game-design.md「ターンとコスト」「勝敗」、Q-06・Q-07、#8)。
    /// 先攻 (白) と後攻 (黒) が手番を 1 回ずつ行うと 1 ターン。<see cref="TurnLimit"/> ターン目の後攻の手番を終えたら打ち切り
    /// (<see cref="IsFinished"/>) になる。体力 0 での決着や、手番の始めのコストの補充はここでは扱わない。
    /// </summary>
    public sealed class TurnOrder
    {
        /// <summary>先攻のプレイヤー (白)。</summary>
        public PlayerSide FirstPlayer { get; }

        /// <summary>後攻のプレイヤー (黒)。最初に 1 枚多くドローする (配るのは呼び出し側)。</summary>
        public PlayerSide SecondPlayer { get; }

        /// <summary>打ち切りまでのターン数 (GameConfig.DrawTurnLimit。各自この回数ずつ手番を行う)。</summary>
        public int TurnLimit { get; }

        /// <summary>今の手番のプレイヤー。打ち切りのあとは最後に手番を行った後攻のまま。</summary>
        public PlayerSide ActivePlayer { get; private set; }

        /// <summary>今のターン番号 (1 から <see cref="TurnLimit"/> まで)。各自の何回目の手番かと同じ。</summary>
        public int TurnNumber { get; private set; }

        /// <summary>最後のターンの後攻の手番を終え、打ち切りになったか。</summary>
        public bool IsFinished { get; private set; }

        /// <summary>先攻を指定して、1 ターン目の先攻の手番から始める。</summary>
        /// <param name="firstPlayer">先攻 (白) のプレイヤー。</param>
        /// <param name="turnLimit">打ち切りまでのターン数。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="firstPlayer"/> が定義されていない値か、<paramref name="turnLimit"/> が 0 以下のとき。</exception>
        public TurnOrder(PlayerSide firstPlayer, int turnLimit)
        {
            if (!Enum.IsDefined(typeof(PlayerSide), firstPlayer))
            {
                throw new ArgumentOutOfRangeException(nameof(firstPlayer), firstPlayer, "定義されていないプレイヤー。");
            }
            if (turnLimit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(turnLimit), turnLimit, "ターン数は 1 以上。");
            }
            FirstPlayer = firstPlayer;
            SecondPlayer = Opponent(firstPlayer);
            TurnLimit = turnLimit;
            ActivePlayer = firstPlayer;
            TurnNumber = 1;
        }

        /// <summary>
        /// チェスと同じく、白と黒をランダムに割り当てて白を先攻にする (Q-06、#8)。
        /// </summary>
        /// <param name="random">割り当てに使う乱数 (テストではシード固定)。Next(2) が 0 なら 1P、1 なら 2P が白。</param>
        /// <param name="turnLimit">打ち切りまでのターン数。1 以上。</param>
        /// <returns>1 ターン目の先攻の手番から始まる順番。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="random"/> が null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="turnLimit"/> が 0 以下のとき。</exception>
        public static TurnOrder CreateRandom(Random random, int turnLimit)
        {
            return new TurnOrder(ChooseFirstPlayer(random), turnLimit);
        }

        /// <summary>
        /// 乱数で先攻 (白) を決める。初期配置の前に白黒を決めて駒に色を付けるため、順番を作る前に単独で引けるようにしている (#104)
        /// </summary>
        /// <param name="random">割り当てに使う乱数。Next(2) が 0 なら 1P、1 なら 2P が白。</param>
        /// <returns>先攻 (白) のプレイヤー。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="random"/> が null のとき。</exception>
        public static PlayerSide ChooseFirstPlayer(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            return random.Next(2) == 0 ? PlayerSide.Player1 : PlayerSide.Player2;
        }

        /// <summary>
        /// 今の手番を終えて相手の手番にする。後攻の手番を終えたら次のターンに進み、
        /// 最後のターンの後攻の手番を終えたら打ち切りにする (手番は進めない)。
        /// </summary>
        /// <exception cref="InvalidOperationException">既に打ち切りになっているとき。</exception>
        public void EndTurn()
        {
            if (IsFinished)
            {
                throw new InvalidOperationException("打ち切りのあとは手番を進められない。");
            }
            if (ActivePlayer == FirstPlayer)
            {
                ActivePlayer = SecondPlayer;
                return;
            }
            // 後攻の手番の終わりがターンの区切り (Q-07: 両者が 1 回ずつ行うと 1 ターン)。
            if (TurnNumber == TurnLimit)
            {
                IsFinished = true;
                return;
            }
            TurnNumber++;
            ActivePlayer = FirstPlayer;
        }

        /// <summary>相手のプレイヤーを返す。</summary>
        /// <param name="side">プレイヤー。</param>
        /// <returns>もう一方のプレイヤー。</returns>
        private static PlayerSide Opponent(PlayerSide side)
        {
            return side == PlayerSide.Player1 ? PlayerSide.Player2 : PlayerSide.Player1;
        }
    }
}
