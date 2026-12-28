using System;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードを使う場面。効果を与えるときに必要なもの (使った駒と盤) をまとめて渡す (docs/decisions/0018)。
    /// 試合の中では、使ったカード・使ったプレイヤーと相手の状態 (<see cref="CardPlayer"/>)・選んだ行き先も持つ
    /// (効果の部品が手札・山札・コストに触れるため、docs/decisions/0024) 試合の状態を持つのは試合 (Match) で、ここは使う間だけ指す
    /// 駒と盤だけの場面は、攻撃と回復の範囲や問い合わせを試合なしで確かめるために残している
    /// </summary>
    public sealed class CardContext
    {
        /// <summary>カードを使った駒 (使ったプレイヤーの駒)。回復カードはこの駒を回復する。</summary>
        public Piece User { get; }

        /// <summary>盤。駒の位置はここから引く (docs/decisions/0007)。</summary>
        public GameBoard Board { get; }

        /// <summary>使うカード 「1回の手番に1枚だけ」の確かめに使う 駒と盤だけの場面では null</summary>
        public Card Card { get; }

        /// <summary>カードを使ったプレイヤーの状態 駒と盤だけの場面では null</summary>
        public CardPlayer Player { get; }

        /// <summary>相手のプレイヤーの状態 駒と盤だけの場面では null</summary>
        public CardPlayer Opponent { get; }

        /// <summary>
        /// 選んだ行き先のマス 移動補助カード (#109) が、カードの出す候補のマスから選ばれた行き先を受け取る (docs/decisions/0024)
        /// 行き先を選ばないカードでは null
        /// </summary>
        public BoardPosition? Destination { get; }

        /// <summary>使った駒と盤を指定して作る。</summary>
        /// <param name="user">カードを使った駒。</param>
        /// <param name="board">盤。</param>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public CardContext(Piece user, GameBoard board)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
            Board = board ?? throw new ArgumentNullException(nameof(board));
        }

        /// <summary>試合の中の場面を作る 使った駒は使ったプレイヤーの駒になる</summary>
        /// <param name="card">使うカード</param>
        /// <param name="player">カードを使ったプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="board">盤</param>
        /// <param name="destination">選んだ行き先のマス 選ばないカードでは null</param>
        /// <exception cref="ArgumentNullException"><paramref name="destination"/> 以外の引数が null のとき</exception>
        /// <exception cref="ArgumentException">使ったプレイヤーと相手が同じ側のとき</exception>
        public CardContext(Card card, CardPlayer player, CardPlayer opponent, GameBoard board, BoardPosition? destination = null)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Opponent = opponent ?? throw new ArgumentNullException(nameof(opponent));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (player.Side == opponent.Side)
            {
                throw new ArgumentException("相手は使ったプレイヤーと違う側でなければならない", nameof(opponent));
            }
            User = player.Piece;
            Destination = destination;
        }
    }
}
