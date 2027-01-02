using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// 試合の状態がまだないとき (シーンを開いただけのとき、Play しただけのとき) に表示する、見た目の確認用の盤面。
    /// レビューのスクリーンショットをシーンを開いた状態で撮れるようにするためのもの (docs/architecture.md の「Unity 側のルール」)。
    /// </summary>
    /// <remarks>
    /// 仕様の初期配置 (各自が自分から見て一番手前の1列に駒を1つ置く。docs/design/game-design.md の「盤と配置」) に沿った一例。
    /// どの駒をどの列に置くかは見た目の確認用に選んだだけで、仕様ではない。
    /// 1P を行 0 の側に置くのは <see cref="Chess.Presentation.Layout.BoardLayout.GetFacingYaw"/> の表示の取り決めに合わせている。
    /// </remarks>
    public static class SampleBoard
    {
        /// <summary>
        /// サンプルの盤面を作る。1P のナイトを行 0、2P のクイーンを最後の行に、中央付近の列に1つずつ置く。
        /// 種類を変えているのは、駒の種類とモデルの対応を目で確かめるため。
        /// ナイトにしているのは、頭の向きで駒の向き (2P は 180 度回る) がわかるため。
        /// </summary>
        /// <param name="config">盤の広さと駒の体力を持つ設定。</param>
        /// <returns>駒を2つ置いた盤。</returns>
        public static GameBoard Create(GameConfig config)
        {
            return Create(config, out _, out _);
        }

        /// <summary>
        /// サンプルの盤面を作り、置いた駒も返す。試合 (Match) を作るときに、各プレイヤーの駒として渡すため。
        /// 盤面は <see cref="Create(GameConfig)"/> と同じ。
        /// </summary>
        /// <param name="config">盤の広さと駒の体力を持つ設定。</param>
        /// <param name="player1Piece">1P の駒 (ナイト)。</param>
        /// <param name="player2Piece">2P の駒 (クイーン)。</param>
        /// <returns>駒を2つ置いた盤。</returns>
        public static GameBoard Create(GameConfig config, out Piece player1Piece, out Piece player2Piece)
        {
            return Create(config, PieceKind.Knight, PieceKind.Queen, out player1Piece, out player2Piece);
        }

        /// <summary>
        /// 駒の種類を指定して、サンプルの盤面を作る。置く場所は <see cref="Create(GameConfig, out Piece, out Piece)"/> と同じ
        /// 撮影で、ポーンの手札 (千鳥足の行軍) を出すために使う
        /// </summary>
        /// <param name="config">盤の広さと駒の体力を持つ設定。</param>
        /// <param name="player1Kind">1P の駒の種類。</param>
        /// <param name="player2Kind">2P の駒の種類。</param>
        /// <param name="player1Piece">1P の駒。</param>
        /// <param name="player2Piece">2P の駒。</param>
        /// <returns>駒を2つ置いた盤。</returns>
        public static GameBoard Create(GameConfig config, PieceKind player1Kind, PieceKind player2Kind, out Piece player1Piece, out Piece player2Piece)
        {
            var board = new GameBoard(config);

            // 2つの駒を隣り合う列に置くと、斜めの視点でも重ならずに両方見える
            int middle = config.BoardWidth / 2;
            player1Piece = new Piece(player1Kind, PlayerSide.Player1, config);
            player2Piece = new Piece(player2Kind, PlayerSide.Player2, config);
            board.Place(player1Piece, new BoardPosition(middle - 1, 0));
            board.Place(player2Piece, new BoardPosition(middle, config.BoardHeight - 1));
            return board;
        }
    }
}
