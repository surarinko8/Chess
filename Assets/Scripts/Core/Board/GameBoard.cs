using System;
using System.Collections.Generic;
using Chess.Core.Config;
using Chess.Core.Pieces;

namespace Chess.Core.Board
{
    /// <summary>
    /// 盤の範囲と、盤上の駒の位置を管理する。広さは GameConfig から取る (Q-01 で 8×8 に決定済み。標準値は GameConfig.Standard)。
    /// docs/decisions/0007 により、駒の位置は盤だけが持ち (駒は位置を持たない)、駒は参照そのもので区別する。
    /// 別の駒がいるマスへの配置・移動は、敵の駒がいるマスには入れない (#11 で決定済み) ため、失敗とする。
    /// 移動のコストは扱わない (TurnActions が払う、docs/decisions/0008)。初期配置は TryPlaceInitial で、持ち主の手前の列 (PlayerSideExtensions) にだけ置ける (#39)。
    /// </summary>
    public sealed class GameBoard
    {
        /// <summary>駒から現在位置への対応。Piece は Equals を上書きしないので、参照で引く。</summary>
        private readonly Dictionary<Piece, BoardPosition> _positions = new Dictionary<Piece, BoardPosition>();

        /// <summary>
        /// 駒のいるマスから駒への対応。マスの駒を素早く引くために持つ。
        /// _positions と同じ情報の逆引きなので、書き換えは Place と TryMove の中で両方同時に行う。
        /// </summary>
        private readonly Dictionary<BoardPosition, Piece> _occupants = new Dictionary<BoardPosition, Piece>();

        /// <summary>
        /// 盤上の駒と位置の読み取り専用の一覧 (#57)。_positions を読み取り専用の包みで包んだもので、コンストラクターで 1 回だけ作る。
        /// 呼ぶたびにコピーや包みを作らないので、表示の差分更新 (docs/decisions/0013) が盤の変化のたびに呼んでも重くならない。
        /// 包んだ元は盤の変化にそのまま追従する。
        /// </summary>
        public IReadOnlyDictionary<Piece, BoardPosition> Pieces { get; }

        /// <summary>盤の幅 (マス数)。</summary>
        public int Width { get; }

        /// <summary>盤の高さ (マス数)。</summary>
        public int Height { get; }

        /// <summary>設定の幅・高さで空の盤を作る。</summary>
        /// <param name="config">盤の広さを持つ設定。</param>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき。</exception>
        public GameBoard(GameConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            Width = config.BoardWidth;
            Height = config.BoardHeight;
            // Dictionary は IReadOnlyDictionary を実装するが、そのまま返すと呼び出し側が Dictionary へキャストして書き換えられるため包む。
            Pieces = new ReadOnlyPieceView(_positions);
        }

        /// <summary>
        /// 駒→位置の辞書を、読み取りだけの形で見せる包み。値のコピーは持たず、読み取りは元の辞書へ素通しする。
        /// </summary>
        private sealed class ReadOnlyPieceView : IReadOnlyDictionary<Piece, BoardPosition>
        {
            /// <summary>包んでいる元の辞書。</summary>
            private readonly Dictionary<Piece, BoardPosition> source;

            /// <summary>元の辞書を包む。</summary>
            /// <param name="source">包む辞書。</param>
            public ReadOnlyPieceView(Dictionary<Piece, BoardPosition> source)
            {
                this.source = source;
            }

            /// <summary>駒の数。</summary>
            public int Count => source.Count;

            /// <summary>盤上の駒の並び。</summary>
            public IEnumerable<Piece> Keys => source.Keys;

            /// <summary>駒の位置の並び。</summary>
            public IEnumerable<BoardPosition> Values => source.Values;

            /// <summary>駒から位置を引く。盤上にない駒は KeyNotFoundException。</summary>
            /// <param name="key">駒。</param>
            public BoardPosition this[Piece key] => source[key];

            /// <summary>駒が盤上にあるか。</summary>
            /// <param name="key">駒。</param>
            public bool ContainsKey(Piece key) => source.ContainsKey(key);

            /// <summary>駒の位置を取得する。</summary>
            /// <param name="key">駒。</param>
            /// <param name="value">見つかった位置。</param>
            public bool TryGetValue(Piece key, out BoardPosition value) => source.TryGetValue(key, out value);

            /// <summary>駒と位置の組を列挙する。Dictionary の構造体の列挙子を、型を変えずにそのまま返す (箱詰めはインターフェース経由で列挙したときだけ)。</summary>
            public IEnumerator<KeyValuePair<Piece, BoardPosition>> GetEnumerator() => source.GetEnumerator();

            /// <summary>非ジェネリックの列挙子。</summary>
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => source.GetEnumerator();
        }

        /// <summary>座標が盤の範囲内か。左下 (0, 0) から (Width-1, Height-1) まで。</summary>
        /// <param name="position">調べる座標。</param>
        public bool Contains(BoardPosition position)
        {
            return position.X >= 0 && position.X < Width && position.Y >= 0 && position.Y < Height;
        }

        /// <summary>
        /// 駒を盤上の任意のマスに置く。手前の列の制限は持たない (テストや盤の組み立て用)。
        /// ゲームの初期配置は、制限つきの TryPlaceInitial を使う。
        /// 置く場所の誤りは呼び出し側の誤りなので、戻り値ではなく例外にする。
        /// </summary>
        /// <param name="piece">置く駒。</param>
        /// <param name="position">置くマス。</param>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException">盤の外のとき。</exception>
        /// <exception cref="ArgumentException">その駒が既に盤上にある、またはそのマスに別の駒がいるとき。</exception>
        public void Place(Piece piece, BoardPosition position)
        {
            RequirePiece(piece);
            if (!Contains(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "盤の外には置けない。");
            }
            if (_positions.ContainsKey(piece))
            {
                throw new ArgumentException("その駒は既に盤上にある。", nameof(piece));
            }
            if (_occupants.ContainsKey(position))
            {
                throw new ArgumentException("そのマスには別の駒がいる。", nameof(position));
            }
            _positions[piece] = position;
            _occupants[position] = piece;
        }

        /// <summary>
        /// 初期配置 (#11, #39)。駒を、持ち主の手前の列 (PlayerSideExtensions.GetHomeRow) の指定の X に置く。
        /// プレイヤーが選んだマスの失敗はゲーム中に普通に起きるので、Place と違い例外ではなく戻り値で失敗を返し、失敗時は盤を変えない。
        /// 手前の列の外 (X が盤の外)、駒がいるマス、既に盤上にある駒は失敗。置く順番や相手の配置の見え方はここでは扱わない。
        /// </summary>
        /// <param name="piece">置く駒。</param>
        /// <param name="x">置くマスの X 座標。Y は持ち主の手前の列に決まる。</param>
        /// <returns>置けたら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        public bool TryPlaceInitial(Piece piece, int x)
        {
            RequirePiece(piece);
            var position = new BoardPosition(x, piece.Owner.GetHomeRow(Height));
            // Place は例外で失敗を伝えるので、先に同じ条件を戻り値で確かめる。
            if (!Contains(position) || _positions.ContainsKey(piece) || _occupants.ContainsKey(position))
            {
                return false;
            }
            Place(piece, position);
            return true;
        }

        /// <summary>駒の現在位置を取得する。</summary>
        /// <param name="piece">位置を調べる駒。</param>
        /// <param name="position">見つかった位置。盤上にないときは既定値。</param>
        /// <returns>駒が盤上にあれば true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        public bool TryGetPosition(Piece piece, out BoardPosition position)
        {
            RequirePiece(piece);
            return _positions.TryGetValue(piece, out position);
        }

        /// <summary>マスにいる駒を取得する。攻撃の対象 (#21) や表示 (#24) で使う。</summary>
        /// <param name="position">調べるマス。盤の外でもよい (駒はいないので false)。</param>
        /// <param name="piece">見つかった駒。いないときは null。</param>
        /// <returns>そのマスに駒がいれば true。</returns>
        public bool TryGetPieceAt(BoardPosition position, out Piece piece)
        {
            return _occupants.TryGetValue(position, out piece);
        }

        /// <summary>
        /// 駒を指定の向きに1マス動かせるかを調べる。盤は変えない。
        /// コストを払う前の判定 (#18) に使う。条件は TryMove と同じ。
        /// </summary>
        /// <param name="piece">動かす駒。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>動かせるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public bool CanMove(Piece piece, Direction direction)
        {
            RequirePiece(piece);
            if (!_positions.TryGetValue(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            var to = from.Step(direction);
            return Contains(to) && !_occupants.ContainsKey(to);
        }

        /// <summary>
        /// 向きの一覧。呼ぶたびに <see cref="Enum.GetValues(Type)"/> で配列を作らないよう、1つだけ持って使い回す (#58、docs/decisions/0016)。
        /// 並びは Direction の宣言順 (上・下・左・右)。
        /// </summary>
        private static readonly Direction[] AllDirections = (Direction[])Enum.GetValues(typeof(Direction));

        /// <summary>
        /// 駒が今の位置から1マスで動けるマスの一覧を、呼び出し側のバッファに書く。盤の外と、駒 (敵味方とも) のいるマスは含めない (#11)。
        /// コストは見ない (盤はコストを知らない、docs/decisions/0008)。コストも含めた一覧は TurnActions.GetMovablePositions を使う。
        /// 並びは Direction の宣言順 (上・下・左・右) で、動けない向きは飛ばす。
        /// クリックのたびに一覧を作らないよう、書き込み先は呼び出し側が持って使い回す (docs/decisions/0016)。
        /// </summary>
        /// <param name="piece">調べる駒。</param>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。動けるマスがなければ空のまま。</param>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> か <paramref name="results"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public void GetMovablePositions(Piece piece, List<BoardPosition> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            RequirePiece(piece);
            if (!_positions.TryGetValue(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            results.Clear();
            foreach (var direction in AllDirections)
            {
                // CanMove と同じ条件を使い、移動の可否と一覧がずれないようにする。
                if (CanMove(piece, direction))
                {
                    results.Add(from.Step(direction));
                }
            }
        }

        /// <summary>
        /// 駒を指定の向きに1マス動かす。
        /// 盤の外や駒のいるマスへの移動はゲーム中に普通に試されるので、例外ではなく戻り値で失敗を返す。
        /// 呼び出し側 (コストの支払い、Unity の操作) は、成功したときだけ先へ進めばよい。失敗時は駒の位置を変えない。
        /// 別の駒 (敵の駒) がいるマスへの移動は、入れない (#11 で決定済み) ため失敗として扱う。
        /// </summary>
        /// <param name="piece">動かす駒。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>動かせたら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき (呼び出し側の誤り)。</exception>
        public bool TryMove(Piece piece, Direction direction)
        {
            RequirePiece(piece);
            if (!_positions.TryGetValue(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            var to = from.Step(direction);
            if (!Contains(to) || _occupants.ContainsKey(to))
            {
                return false;
            }
            _occupants.Remove(from);
            _occupants[to] = piece;
            _positions[piece] = to;
            return true;
        }

        /// <summary>駒が null でないことを確かめる。</summary>
        /// <param name="piece">確かめる駒。</param>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        private static void RequirePiece(Piece piece)
        {
            if (piece == null)
            {
                throw new ArgumentNullException(nameof(piece));
            }
        }
    }
}
