using System;
using System.Collections.Generic;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 駒の選択の画面 (Issue #83) に出す、駒 1 種類ぶんの紹介 名前・デッキタイプ・戦い方は
    /// docs/design/game-design.md の「駒とデッキタイプ」の表から取る 文言は仮 (見た目と文言は #99 で決める)
    /// </summary>
    public readonly struct PieceProfile
    {
        /// <summary>駒の種類</summary>
        public PieceKind Kind { get; }

        /// <summary>駒の名前 (「ポーン」など)</summary>
        public string Name { get; }

        /// <summary>デッキタイプ (「コンボ」など)</summary>
        public string DeckType { get; }

        /// <summary>戦い方の説明</summary>
        public string PlayStyle { get; }

        /// <summary>値を指定して作る</summary>
        /// <param name="kind">駒の種類</param>
        /// <param name="name">駒の名前</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="playStyle">戦い方の説明</param>
        public PieceProfile(PieceKind kind, string name, string deckType, string playStyle)
        {
            Kind = kind;
            Name = name;
            DeckType = deckType;
            PlayStyle = playStyle;
        }

        /// <summary>詳細の見出し (「ルーク  アグロ」)</summary>
        /// <returns>文字列</returns>
        public string TitleText() => $"{Name}  {DeckType}";
    }

    /// <summary>
    /// 選べる駒の一覧 仕様の表の順 (ポーン、ナイト、ビショップ、ルーク、クイーン、キング) で並べる
    /// 駒の種類を足すときは、ここと仕様 (「駒とデッキタイプ」) を揃える
    /// </summary>
    public static class PieceCatalog
    {
        /// <summary>選べる駒の一覧 (仕様の表の順)</summary>
        public static readonly IReadOnlyList<PieceProfile> All = new[]
        {
            new PieceProfile(PieceKind.Pawn, "ポーン", "コンボ",
                "前半ターンで準備をして、後半で畳みかける。軸は「その試合で斜め前に1マスだけ動いた回数」。斜め前へは移動補助カードでだけ動けるので、斜め前に動くカードとドローのカードを多くし、回数に応じて強くなるカードで畳みかける。"),
            new PieceProfile(PieceKind.Knight, "ナイト", "ミッドレンジ",
                "コンスタントにバランスの良い行動をとる。動きの複雑さで相手を翻弄する (攻撃と後退を同時にするなど、移動と攻撃が組になったカード)。"),
            new PieceProfile(PieceKind.Bishop, "ビショップ", "コントロール",
                "回復しながら戦う。自分の回復の回数に応じて効くカードや、建造物 (盤に置いて残り、体力があり、相手の攻撃の範囲に入ると削れて壊れる) を置いて戦う。"),
            new PieceProfile(PieceKind.Rook, "ルーク", "アグロ",
                "前半から畳みかける。火力の高いカードで攻める (相手の罠を受けにくいなどの守りは検討中)。"),
            new PieceProfile(PieceKind.Queen, "クイーン", "コントロール (妨害)",
                "相手の移動やドローを邪魔する。回復で戦うビショップと役割を分ける。逃げ回りながら妨害し、相手が使ったコスト (移動やカード) の分だけダメージを与えるなどで削る。"),
            new PieceProfile(PieceKind.King, "キング", "ランプ",
                "高コストのカードを使って大胆に戦う。1手番ではなく1試合のあいだ効く、リスクとリターンの大きいカードが多い (例: その試合のあいだ受けるダメージ -1)。"),
        };

        /// <summary>駒の種類から紹介を引く</summary>
        /// <param name="kind">駒の種類</param>
        /// <returns>紹介</returns>
        /// <exception cref="ArgumentOutOfRangeException">一覧にない種類のとき</exception>
        public static PieceProfile Get(PieceKind kind)
        {
            foreach (PieceProfile profile in All)
            {
                if (profile.Kind == kind) return profile;
            }
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "選べる駒にない種類。");
        }
    }
}
