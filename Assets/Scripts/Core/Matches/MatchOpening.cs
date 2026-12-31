using System;
using System.Collections.Generic;
using Chess.Core.Pieces;

namespace Chess.Core.Matches
{
    /// <summary>
    /// デバッグ用に指定する、試合の始めの手札と山札の上の並び (#146、docs/decisions/0039)
    /// 1P・2P それぞれについて、最初の手札に入れるカードと、シャッフルの直後の山札の上に置くカード (先頭が一番上 初期手札を補う分にも先頭から使われる) を持つ
    /// 指定したカードは山札の外から足し、山札からは抜かない <see cref="MatchDebug.Start{TCard}"/> に渡して使う
    /// 作ったあとは変わらない (渡した一覧をあとで変えても影響しない)
    /// </summary>
    /// <typeparam name="TCard">カードの型</typeparam>
    public sealed class MatchOpening<TCard>
    {
        /// <summary>1P の最初の手札に入れるカード</summary>
        private readonly TCard[] _player1Hand;

        /// <summary>1P の山札の上に置くカード 先頭が一番上</summary>
        private readonly TCard[] _player1DeckTop;

        /// <summary>2P の最初の手札に入れるカード</summary>
        private readonly TCard[] _player2Hand;

        /// <summary>2P の山札の上に置くカード 先頭が一番上</summary>
        private readonly TCard[] _player2DeckTop;

        /// <summary>どちらのプレイヤーにも何も指定していないか 指定がなければ通常の試合と同じに始まる</summary>
        public bool IsEmpty =>
            _player1Hand.Length == 0 && _player1DeckTop.Length == 0 && _player2Hand.Length == 0 && _player2DeckTop.Length == 0;

        /// <summary>作る 指定しないものは null か空でよい</summary>
        /// <param name="player1Hand">1P の最初の手札に入れるカード</param>
        /// <param name="player1DeckTop">1P の山札の上に置くカード 先頭が一番上</param>
        /// <param name="player2Hand">2P の最初の手札に入れるカード</param>
        /// <param name="player2DeckTop">2P の山札の上に置くカード 先頭が一番上</param>
        /// <exception cref="ArgumentException">一覧が null のカードを含むとき</exception>
        public MatchOpening(IEnumerable<TCard> player1Hand, IEnumerable<TCard> player1DeckTop,
            IEnumerable<TCard> player2Hand, IEnumerable<TCard> player2DeckTop)
        {
            _player1Hand = Copy(player1Hand, nameof(player1Hand));
            _player1DeckTop = Copy(player1DeckTop, nameof(player1DeckTop));
            _player2Hand = Copy(player2Hand, nameof(player2Hand));
            _player2DeckTop = Copy(player2DeckTop, nameof(player2DeckTop));
        }

        /// <summary>最初の手札に入れるカードを返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <returns>入れるカード 指定がなければ空</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> が定義されていない値のとき</exception>
        public IReadOnlyList<TCard> GetHand(PlayerSide side)
        {
            return Pick(side, _player1Hand, _player2Hand);
        }

        /// <summary>シャッフルの直後の山札の上に置くカードを返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <returns>置くカード 先頭が一番上 指定がなければ空</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> が定義されていない値のとき</exception>
        public IReadOnlyList<TCard> GetDeckTop(PlayerSide side)
        {
            return Pick(side, _player1DeckTop, _player2DeckTop);
        }

        /// <summary>プレイヤーに合う方を返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="player1">1P の一覧</param>
        /// <param name="player2">2P の一覧</param>
        /// <returns>選んだ一覧</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> が定義されていない値のとき</exception>
        private static IReadOnlyList<TCard> Pick(PlayerSide side, TCard[] player1, TCard[] player2)
        {
            switch (side)
            {
                case PlayerSide.Player1: return player1;
                case PlayerSide.Player2: return player2;
                default: throw new ArgumentOutOfRangeException(nameof(side), side, "定義されていないプレイヤー");
            }
        }

        /// <summary>一覧を写し取る null は空にする</summary>
        /// <param name="cards">写す一覧</param>
        /// <param name="name">例外に載せる引数名</param>
        /// <returns>写した配列</returns>
        /// <exception cref="ArgumentException">null のカードを含むとき</exception>
        private static TCard[] Copy(IEnumerable<TCard> cards, string name)
        {
            if (cards == null)
            {
                return Array.Empty<TCard>();
            }
            var copy = new List<TCard>(cards);
            for (var i = 0; i < copy.Count; i++)
            {
                if (copy[i] == null)
                {
                    throw new ArgumentException(name + " が null のカードを含む", name);
                }
            }
            return copy.ToArray();
        }
    }
}
