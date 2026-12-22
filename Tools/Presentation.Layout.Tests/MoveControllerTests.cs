using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>移動モードの状態遷移 (<see cref="MoveController"/>) のテスト (Issue #25、#73 で試合 (Match) を通す形にした)。</summary>
    public class MoveControllerTests
    {
        /// <summary>1 ターンのコスト。移動 2 回ぶん。</summary>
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
        /// 1P の駒 (ナイト) と 2P の駒 (クイーン) を置いた盤で、1P が先攻の試合を始め、移動モードの状態を作る。
        /// 山札は、コストを使う手段として回復カード (コスト 2) だけを入れる。
        /// </summary>
        private void Make(BoardPosition minePosition, BoardPosition enemyPosition, int costPerTurn)
        {
            board = new GameBoard(config);
            mine = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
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
            Assert.That(controller.MovablePositions, Is.Empty);
        }

        [Test]
        public void 操作するプレイヤーは試合の手番の人()
        {
            Assert.That(controller.ActivePlayer, Is.EqualTo(PlayerSide.Player1));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(controller.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 自分の駒を選ぶと移動モードに入り移動先は盤の外と敵の駒を含まない()
        {
            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.IsMoveMode, Is.True);
            Assert.That(controller.SelectedPiece, Is.SameAs(mine));
            Assert.That(controller.SelectedPosition, Is.EqualTo(new BoardPosition(3, 0)));
            // (3,-1) は盤の外、(4,0) は敵の駒
            Assert.That(controller.MovablePositions.ToArray(),
                Is.EquivalentTo(new[] { new BoardPosition(3, 1), new BoardPosition(2, 0) }));
        }

        [Test]
        public void 移動先は試合の一覧と同じ()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var expected = new List<BoardPosition>();
            match.GetMovablePositions(expected);
            Assert.That(controller.MovablePositions.ToArray(), Is.EqualTo(expected.ToArray()));
        }

        [Test]
        public void 移動先のマスを選ぶと移動してコストを払い移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn - TurnActions.MoveCost));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MovablePositions, Is.Empty);
        }

        [Test]
        public void 左へも移動できる()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.SelectSquare(new BoardPosition(2, 0));

            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(2, 0)));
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
        public void 移動モード中に駒が外から動かされたら古い移動先を選んでも誤ったマスへ動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            // 別の入力 (CPU、オンラインなど) が試合を通して動かす。(3,0) → (3,1)。選んだときの位置が古くなる
            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.Success));

            // 古い位置 (3,0) から見て左の (2,0) を選ぶ。今の位置 (3,1) から左の (2,1) へ動いてはいけない
            var result = controller.SelectSquare(new BoardPosition(2, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(RemainingCost, Is.EqualTo(CostPerTurn - TurnActions.MoveCost));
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

            var result = controller.SelectSquare(new BoardPosition(3, 1));

            Assert.That(result, Is.Not.EqualTo(SquareSelectionResult.Moved));
            Assert.That(MinePosition, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 試合の駒でなければ自分の持ち主の駒でも選べない()
        {
            // 試合が動かすのは各プレイヤーの駒 1 つだけ (docs/design/game-design.md「盤と配置」)。それ以外の駒を選ぶと、動かす駒を取り違える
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
        public void コストが足りないときは移動モードに入らず理由が返る()
        {
            Make(new BoardPosition(3, 0), new BoardPosition(4, 0), 0);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MovablePositions, Is.Empty);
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
            controller.SelectSquare(new BoardPosition(3, 0));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 2));
            Assert.That(RemainingCost, Is.EqualTo(0));

            var result = controller.SelectSquare(new BoardPosition(3, 2));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
        }

        [Test]
        public void 動ける先がない駒は移動モードに入らない()
        {
            // 左は盤の外、右は敵、上と下も駒で塞ぐ
            Make(new BoardPosition(0, 7), new BoardPosition(1, 7), CostPerTurn);
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(0, 6));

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
            var result = controller.SelectSquare(new BoardPosition(3, 1));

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

            var result = controller.SelectSquare(new BoardPosition(3, 1));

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
    }
}
