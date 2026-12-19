using System;
using Chess.Core.Config;
using Chess.Core.Health;

namespace Chess.Core.Pieces
{
    /// <summary>
    /// 盤上で戦う駒 (docs/design/game-design.md の「駒とデッキタイプ」)。種類・持ち主・体力を持つ。
    /// docs/decisions/0007 により、位置は駒ではなく盤 (GameBoard) だけが持ち、駒は参照そのもので区別する
    /// (Equals は上書きしない。種類と持ち主が同じでも別の駒)。
    /// 種類ごとに違うのはデッキタイプだけで、移動や体力は共通。デッキは #20 で扱う。
    /// </summary>
    public sealed class Piece
    {
        /// <summary>駒の種類。</summary>
        public PieceKind Kind { get; }

        /// <summary>駒の持ち主。</summary>
        public PlayerSide Owner { get; }

        /// <summary>駒の体力。最大体力は GameConfig から取る (Q-02 で 20 に決定済み)。</summary>
        public PieceHealth Health { get; }

        /// <summary>最大体力で始まる駒を作る。</summary>
        /// <param name="kind">駒の種類。</param>
        /// <param name="owner">駒の持ち主。</param>
        /// <param name="config">最大体力と回復の上限を持つ設定。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> か <paramref name="owner"/> が定義されていない値のとき。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき。</exception>
        public Piece(PieceKind kind, PlayerSide owner, GameConfig config)
        {
            if (!Enum.IsDefined(typeof(PieceKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない駒の種類。");
            }
            if (!Enum.IsDefined(typeof(PlayerSide), owner))
            {
                throw new ArgumentOutOfRangeException(nameof(owner), owner, "定義されていない持ち主。");
            }
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            Kind = kind;
            Owner = owner;
            Health = new PieceHealth(config);
        }

        /// <summary>ログやテストの失敗表示用に "Pawn (Player1)" の形にする。</summary>
        public override string ToString() => $"{Kind} ({Owner})";
    }
}
