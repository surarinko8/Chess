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
    /// 移動のコストは扱わない (試合の移動では Match が払う、docs/decisions/0008、0019)。初期配置は TryPlaceInitial で、持ち主の手前の列 (PlayerSideExtensions) にだけ置ける (#39)。
    /// 駒の種類ごとの動ける範囲も扱わない (駒の種類ごとの移動の規則 IMoveRule が決める、#89)。盤は、空いたマスへ動かすことと、一度でも動いた駒の記録 (ポーンの最初の移動に使う) だけを持つ (docs/decisions/0021)。
    /// </summary>
    public sealed class GameBoard
    {
        /// <summary>駒から現在位置への対応。Piece は Equals を上書きしないので、参照で引く。</summary>
        private readonly Dictionary<Piece, BoardPosition> _positions = new Dictionary<Piece, BoardPosition>();

        /// <summary>
        /// 駒のいるマスから駒への対応。マスの駒を素早く引くために持つ。
        /// _positions と同じ情報の逆引きなので、書き換えは Place・TryMoveTo・Swap の中で両方同時に行う
        /// </summary>
        private readonly Dictionary<BoardPosition, Piece> _occupants = new Dictionary<BoardPosition, Piece>();

        /// <summary>
        /// 一度でも盤の上で動いた駒。ポーンの「最初の移動」(docs/design/game-design.md「動ける範囲と移動のコスト」) の判定に使う。
        /// docs/decisions/0021 により盤が持ち、移動 (TryMoveTo) のたびに足す。置くこと (Place・TryPlaceInitial) では足さない。
        /// カードの効果で動かしても、盤を通すので記録が漏れない。
        /// </summary>
        private readonly HashSet<Piece> _moved = new HashSet<Piece>();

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
        /// 駒が一度でも盤の上で動いたか (docs/decisions/0021)。置いただけ (Place・TryPlaceInitial) の駒は動いていない。
        /// ポーンの規則が「最初の移動」かを決めるのに使う。
        /// </summary>
        /// <param name="piece">調べる駒。盤上にない駒は false。</param>
        /// <returns>一度でも動いていれば true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        public bool HasMoved(Piece piece)
        {
            RequirePiece(piece);
            return _moved.Contains(piece);
        }

        /// <summary>
        /// 駒を指定のマスへ動かす。盤の中の空いたマスなら、どこへでも動かす (駒の種類ごとの動ける範囲は見ない。規則は IMoveRule、コストは Match が扱う)。
        /// ゲームの移動は Match.TryMoveTo を通す (移動開始時・移動中・移動終了時のタイミングを通すため、docs/decisions/0025)
        /// カードの効果で駒を動かすときも試合のタイミング (EffectTimings.MovePiece) を通し、そこからここを呼んで記録を残す
        /// 盤の外や駒のいるマス (自分のいるマスも含む) への移動はゲーム中に普通に試されるので、例外ではなく戻り値で失敗を返し、失敗時は駒の位置を変えない。
        /// 別の駒 (敵の駒) がいるマスへの移動は、入れない (#11 で決定済み) ため失敗として扱う。
        /// 動かせたら、その駒を「一度でも動いた駒」として記録する (<see cref="HasMoved"/>)。
        /// </summary>
        /// <param name="piece">動かす駒。</param>
        /// <param name="destination">行き先のマス。</param>
        /// <returns>動かせたら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき (呼び出し側の誤り)。</exception>
        public bool TryMoveTo(Piece piece, BoardPosition destination)
        {
            RequirePiece(piece);
            if (!_positions.TryGetValue(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            if (!Contains(destination) || _occupants.ContainsKey(destination))
            {
                return false;
            }
            _occupants.Remove(from);
            _occupants[destination] = piece;
            _positions[piece] = destination;
            _moved.Add(piece);
            return true;
        }

        /// <summary>
        /// 2 つの駒の位置を入れ替える (入れ替えの仮面、#109、docs/decisions/0028)
        /// 駒のいるマスへは <see cref="TryMoveTo"/> で動かせないので、別の操作にしている
        /// 入れ替えは移動として扱わない (ユーザーの判断) ので、「一度でも動いた駒」には記録しない ゲームの入れ替えは Match を通す
        /// 呼び出し側の誤りだけで失敗するので、戻り値ではなく例外にする
        /// </summary>
        /// <param name="first">入れ替える駒</param>
        /// <param name="second">入れ替える相手の駒</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        /// <exception cref="ArgumentException">どちらかの駒が盤上にないとき、2 つが同じ駒のとき</exception>
        public void Swap(Piece first, Piece second)
        {
            RequirePiece(first);
            RequirePiece(second);
            if (ReferenceEquals(first, second))
            {
                throw new ArgumentException("同じ駒どうしは入れ替えられない", nameof(second));
            }
            if (!_positions.TryGetValue(first, out var firstPosition))
            {
                throw new ArgumentException("その駒は盤上にない", nameof(first));
            }
            if (!_positions.TryGetValue(second, out var secondPosition))
            {
                throw new ArgumentException("その駒は盤上にない", nameof(second));
            }
            // 逆引きの辞書も同時に書き換える (_positions と _occupants は同じ情報の表裏)
            _positions[first] = secondPosition;
            _positions[second] = firstPosition;
            _occupants[secondPosition] = first;
            _occupants[firstPosition] = second;
        }

        /// <summary>
        /// 駒を指定の向きに1マス動かす (<see cref="TryMoveTo"/> で1マス先へ動かすのと同じ)。
        /// 駒の種類ごとの動ける範囲は見ない。盤の組み立てやテストで使う。ゲームの移動は Match を通す (docs/decisions/0025)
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
            return TryMoveTo(piece, from.Step(direction));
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
