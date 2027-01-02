using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>移動モードの状態遷移 (<see cref="MoveController"/>) のテスト (Issue #25、#73 で試合 (Match) を通す形にした)。</summary>
    public class MoveControllerTests
    {
        /// <summary>1 ターンのコスト。ナイトの移動 1 回ぶん (1 回につき 2、#89)。</summary>
        private const int CostPerTurn = 2;

        private GameConfig config;
        private GameBoard board;
        private Piece mine;
        private Piece enemy;
        private Match<Card> match;
        private MoveController controller;

        [SetUp]
        public void SetUp()
        {
            config = GameConfig.Standard;
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), CostPerTurn);
        }

        /// <summary>
        /// 1P の駒 (既定はナイト) と 2P の駒 (クイーン) を置いた盤で、1P が先攻の試合を始め、移動モードの状態を作る。
        /// 山札は、コストを使う手段として回復カード (コスト 2) だけを入れる。
        /// </summary>
        private void Make(BoardPosition minePosition, BoardPosition enemyPosition, int costPerTurn, PieceKind mineKind = PieceKind.Knight)
        {
            board = new GameBoard(config);
            mine = new Piece(mineKind, PlayerSide.Player1, config);
            enemy = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(mine, minePosition);
            board.Place(enemy, enemyPosition);
            match = new Match<Card>(config, board, mine, enemy, Deck(), Deck(), new FixedCostSupply(costPerTurn), PlayerSide.Player1);
            match.Start();
            controller = new MoveController(match);
        }

        /// <summary>回復カードだけの山札。</summary>
        private static DeckPile<Card> Deck()
        {
            var heal = new HealCard("回復", 2, DeckType.Common, 1);
            return new DeckPile<Card>(Enumerable.Repeat<Card>(heal, 10), new Random(1));
        }

        /// <summary>1P のコストの残り。</summary>
        private int RemainingCost => match.GetPlayer(PlayerSide.Player1).RemainingCost;

        /// <summary>1P の駒の今のマス。</summary>
        private BoardPosition MinePosition
        {
            get
            {
                Assert.That(board.TryGetPosition(mine, out var position), Is.True);
                return position;
            }
        }

        [Test]
        public void 最初は移動モードではない()
        {
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.SelectedPiece, Is.Null);
            Assert.That(controller.MoveSquares, Is.Empty);
        }

        [Test]
        public void 操作するプレイヤーは試合の手番の人()
        {
            Assert.That(controller.ActivePlayer, Is.EqualTo(PlayerSide.Player1));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(controller.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 自分の駒を選ぶと移動モードに入り移動先は駒の規則で盤の外と駒のいるマスを含まない()
        {
            // ナイト (3,0) の L 字の行き先のうち、(1,1) は駒で塞ぐ。(5,-1) などは盤の外
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(1, 1));

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.IsMoveMode, Is.True);
            Assert.That(controller.SelectedPiece, Is.SameAs(mine));
            Assert.That(controller.SelectedPosition, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.MoveSquares.Select(square => square.Position).ToArray(),
                Is.EquivalentTo(new[] { new BoardPosition(4, 2), new BoardPosition(2, 2), new BoardPosition(5, 1) }));
        }

        [Test]
        public void 光らせるマスは試合の行き先と同じ並びでコストを持つ()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var expected = new List<MoveOption>();
            match.GetMoveOptions(expected);
            Assert.That(controller.MoveSquares.Select(square => (square.Position, square.Cost)).ToArray(),
                Is.EqualTo(expected.Select(option => (option.Destination, option.Cost)).ToArray()));
        }

        [Test]
        public void 払えないマスも光らせ払えるかを見分ける()
        {
            // ルークは 1 マスにつき 1 コスト 2 なら 2 マス先までが払え、3 マス先からは払えない
            Make(new BoardPosition(0, 0), new BoardPosition(7, 7), CostPerTurn, PieceKind.Rook);

            controller.SelectSquare(new BoardPosition(0, 0));

            MoveSquare[] squares = controller.MoveSquares.ToArray();
            Assert.That(squares.Where(square => square.IsAffordable).Select(square => square.Position).ToArray(), Is.EquivalentTo(new[]
            {
                new BoardPosition(0, 1), new BoardPosition(0, 2), new BoardPosition(1, 0), new BoardPosition(2, 0),
            }));
            MoveSquare far = squares.Single(square => square.Position == new BoardPosition(0, 5));
            Assert.That(far.IsAffordable, Is.False);
            Assert.That(far.Cost, Is.EqualTo(5));
        }

        [Test]
        public void 払えないマスを選ぶとコスト不足を返し動かず移動モードも続く()
        {
            Make(new BoardPosition(0, 0), new BoardPosition(7, 7), CostPerTurn, PieceKind.Rook);
            controller.SelectSquare(new BoardPosition(0, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn));
            Assert.That(controller.IsMoveMode, Is.True);
        }

        [Test]
        public void 払えないマスを選んだあと払えるマスを選べば動ける()
        {
            Make(new BoardPosition(0, 0), new BoardPosition(7, 7), CostPerTurn, PieceKind.Rook);
            controller.SelectSquare(new BoardPosition(0, 0));
            controller.SelectSquare(new BoardPosition(0, 5));

            var result = controller.SelectSquare(new BoardPosition(0, 2));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(0, 2)));
        }

        [Test]
        public void 移動先のマスを選ぶと移動してコストを払い移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(4, 2));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(4, 2)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn - KnightMoveRule.CostPerMove));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MoveSquares, Is.Empty);
        }

        [Test]
        public void ほかの移動先へも移動できる()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.SelectSquare(new BoardPosition(1, 1));

            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(1, 1)));
        }

        [Test]
        public void 離れたマスへは進んだマスの数だけコストを払う()
        {
            Make(new BoardPosition(0, 0), new BoardPosition(7, 7), 3, PieceKind.Rook);
            controller.SelectSquare(new BoardPosition(0, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 3));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(0, 3)));
            Assert.That(RemainingCost, Is.EqualTo(0));
        }

        [Test]
        public void 同じ駒をもう一度選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn));
        }

        [Test]
        public void 移動先でも駒でもないマスを選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(6, 6));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 敵の駒のマスを選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void Cancelを呼ぶと移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.Cancel();

            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に駒が外から動かされたら古い移動先を選んでも動かない()
        {
            // キングは (3,0) から (2,1) へも (3,1) から (2,1) へも動けるので、古い一覧のまま動かしてしまわないかを確かめられる
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), CostPerTurn, PieceKind.King);
            controller.SelectSquare(new BoardPosition(3, 0));
            // 別の入力 (CPU、オンラインなど) が試合を通して動かす。(3,0) → (3,1)。選んだときの位置が古くなる
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1)), Is.EqualTo(MatchActionResult.Success));

            // 古い位置 (3,0) のときの移動先 (2,1) を選ぶ。一覧は古い位置から求めたものなので、動かさずに取り消す
            var result = controller.SelectSquare(new BoardPosition(2, 1));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn - 1));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中にコストを使い切ったら移動先を選んでも移動しない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            // 別の操作 (カードの使用) でコストを使い切る
            var card = match.GetPlayer(PlayerSide.Player1).Hand[0];
            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
            Assert.That(RemainingCost, Is.EqualTo(0));

            var result = controller.SelectSquare(new BoardPosition(4, 2));

            Assert.That(result, Is.Not.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 試合の駒でなければ自分の持ち主の駒でも選べない()
        {
            // 試合が動かすのは各プレイヤーの駒 1 つだけ (docs/design/game-design.md「概要」)。それ以外の駒を選ぶと、動かす駒を取り違える
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player1, config), new BoardPosition(0, 5));

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に試合の駒でない自分の持ち主の駒を選ぶと移動モードを抜ける()
        {
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player1, config), new BoardPosition(0, 5));
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モードでないとき敵の駒を選んでも何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モードでないとき空のマスを選んでも何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(6, 6));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void 盤の外の座標を渡しても何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(-1, 20));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void 払える行き先が1つもなければ移動モードに入らずコスト不足を返す()
        {
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), 0);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MoveSquares, Is.Empty);
        }

        [Test]
        public void コストが足りないときでも敵の駒を選んだだけなら理由は出さない()
        {
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), 0);

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void 移動してコストが尽きたら次の駒は選べない()
        {
            // コスト 2 の手番で、1 マス 1 のキングが 2 回動く
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), CostPerTurn, PieceKind.King);
            controller.SelectSquare(new BoardPosition(3, 0));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 2));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 2)));
            Assert.That(RemainingCost, Is.EqualTo(0));

            var result = controller.SelectSquare(new BoardPosition(3, 2));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 払えない行き先を選ぶとコスト不足を返す()
        {
            // ルークは 1 マス 1。コスト 2 では 5 マス先は払えないが、近いマスが払えるので移動モードに入る
            Make(new BoardPosition(0, 0), new BoardPosition(7, 7), CostPerTurn, PieceKind.Rook);
            controller.SelectSquare(new BoardPosition(0, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(0, 0)));
        }

        [Test]
        public void 動ける先がない駒は移動モードに入らない()
        {
            // ナイト (0,7) の L 字の行き先 (1,5) と (2,6) を駒で塞ぐ。ほかは盤の外
            Make(new BoardPosition(0, 7), new BoardPosition(1, 5), CostPerTurn);
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(2, 6));

            var result = controller.SelectSquare(new BoardPosition(0, 7));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.NoDestination));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 手番が替わると相手の駒を選べる()
        {
            match.EndTurn(PlayerSide.Player1);

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.SelectedPiece, Is.SameAs(enemy));
        }

        [Test]
        public void 手番が替わると前の手番の人の駒は選べない()
        {
            match.EndTurn(PlayerSide.Player1);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に手番が替わったら移動先を選んでも動かず移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            match.EndTurn(PlayerSide.Player1);
            var result = controller.SelectSquare(new BoardPosition(4, 2));

            Assert.That(result, Is.Not.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に手番が替わったら新しい手番の人の駒をすぐ選べる()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            match.EndTurn(PlayerSide.Player1);
            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.SelectedPiece, Is.SameAs(enemy));
        }

        [Test]
        public void 試合が始まる前は駒を選んでも何も起きない()
        {
            board = new GameBoard(config);
            mine = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
            enemy = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(mine, new BoardPosition(3, 0));
            board.Place(enemy, new BoardPosition(4, 0));
            match = new Match<Card>(config, board, mine, enemy, Deck(), Deck(), new FixedCostSupply(CostPerTurn), PlayerSide.Player1);
            controller = new MoveController(match);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 試合が終わったあとは駒を選んでも何も起きない()
        {
            enemy.Health.Damage(config.MaxHealth);
            Assert.That(match.IsOver, Is.True);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に試合が終わったら移動先を選んでも動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            enemy.Health.Damage(config.MaxHealth);

            var result = controller.SelectSquare(new BoardPosition(4, 2));

            Assert.That(result, Is.Not.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void コンストラクターはnullを拒否する()
        {
            Assert.Throws<ArgumentNullException>(() => new MoveController(null));
        }

        [Test]
        public void 追い風を使うと共用のコストが0でも移動モードに入れ_行き先は追い風の分で払える範囲が払える()
        {
            // 通常の移動は追い風の「移動にだけ使える残り」も合わせて払える (#135、docs/decisions/0037) ルークは 1 マスにつき 1
            var tailwind = CardCatalog.Get(CardCatalog.CommonTailwind);
            board = new GameBoard(config);
            mine = new Piece(PieceKind.Rook, PlayerSide.Player1, config);
            enemy = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(mine, new BoardPosition(0, 0));
            board.Place(enemy, new BoardPosition(7, 7));
            var deck = new DeckPile<Card>(Enumerable.Repeat(tailwind, 10), new Random(1));
            match = new Match<Card>(config, board, mine, enemy, deck, Deck(), new FixedCostSupply(1), PlayerSide.Player1);
            match.Start();
            controller = new MoveController(match);
            Assert.That(match.TryUseCard(PlayerSide.Player1, tailwind), Is.EqualTo(MatchActionResult.Success));
            Assert.That(RemainingCost, Is.EqualTo(0));

            var result = controller.SelectSquare(new BoardPosition(0, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            var affordable = controller.MoveSquares.Where(square => square.IsAffordable).Select(square => square.Position).ToArray();
            Assert.That(affordable, Is.EquivalentTo(new[]
            {
                new BoardPosition(0, 1), new BoardPosition(0, 2), new BoardPosition(1, 0), new BoardPosition(2, 0),
            }));
        }
    }
}
