using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;

namespace Chess.Core.Tests.Cards
{
    /// <summary>しばらく続く効果のテスト (#110) で使う試合の作り方</summary>
    internal static class LastingEffectMatches
    {
        /// <summary>8×8 の標準の設定</summary>
        internal static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1 ターンに使えるコスト</summary>
        internal const int TurnCost = 10;

        /// <summary>いつも決まった値を返す乱数 鴉の密書が捨てるカードを決めるのに使う</summary>
        internal sealed class FixedRandom : Random
        {
            /// <summary>返す値</summary>
            private readonly int _value;

            /// <summary>返す値を決めて作る</summary>
            public FixedRandom(int value)
            {
                _value = value;
            }

            /// <summary>決まった値を返す</summary>
            public override int Next(int maxValue) => _value;
        }

        /// <summary>
        /// 1P の駒を p1、2P の駒を p2 に置き、1P が先攻の試合を始める コストは毎手番 <see cref="TurnCost"/>
        /// 山札はシャッフルせず、仮の札 fillers 枚の上に deck を積む (末尾が一番上) 先攻の 1P は上から 3 枚、後攻の 2P は 4 枚を最初に引く
        /// rules は既定の処理のあとに並べるタイミングの処理 (記録用など)
        /// </summary>
        internal static Match<Card> Start(PieceKind kind1, (int X, int Y) p1, PieceKind kind2, (int X, int Y) p2,
            IEnumerable<Card> deck1, IEnumerable<Card> deck2, Random effectRandom = null, int fillers = 10, IEnumerable<TimingRule> rules = null)
        {
            var board = new GameBoard(Config);
            var piece1 = new Piece(kind1, PlayerSide.Player1, Config);
            var piece2 = new Piece(kind2, PlayerSide.Player2, Config);
            board.Place(piece1, new BoardPosition(p1.X, p1.Y));
            board.Place(piece2, new BoardPosition(p2.X, p2.Y));
            var match = new Match<Card>(Config, board, piece1, piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, fillers).Concat(deck1), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, fillers).Concat(deck2), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(TurnCost), PlayerSide.Player1, rules, effectRandom);
            match.Start();
            return match;
        }

        /// <summary>手番の人が手番を終え、相手も何もせずに手番を終える (手番の人の次の手番が始まる)</summary>
        internal static void SkipRound(Match<Card> match)
        {
            match.EndTurn(match.ActivePlayer);
            match.EndTurn(match.ActivePlayer);
        }

        /// <summary>今かかっている続く効果の一覧</summary>
        internal static List<LastingEffect> Active(CardPlayer player)
        {
            var results = new List<LastingEffect>();
            player.LastingEffects.GetActive(results);
            return results;
        }
    }
}
