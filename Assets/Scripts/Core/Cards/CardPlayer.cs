using System;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの効果の部品 (<see cref="CardEffect"/>) から触れる、1 人のプレイヤーの状態 (docs/decisions/0024)
    /// 試合のプレイヤーの状態 (Matches.PlayerState) がこれを継承する 手札の型 (TCard) によらずに部品から触れられるよう、型引数のない基底にしている
    /// 読むものは公開し、状態を変える操作は Core の中 (部品) からだけ呼べる (変更は試合を通す約束、docs/decisions/0019)
    /// しばらく続く効果 (#110) の欄は <see cref="LastingEffects"/> にまとめて持つ (docs/decisions/0030)
    /// 欄を読んで効果を実際に働かせる処理は、タイミングの処理 (Timings.TimingRule) に書く (docs/decisions/0025)
    /// </summary>
    public abstract class CardPlayer
    {
        /// <summary>Core の中でだけ継承できるようにする 状態を変える操作を外から差し替えさせないため</summary>
        internal CardPlayer()
        {
        }

        /// <summary>
        /// このプレイヤーにかかっている、しばらく続く効果 (#110) HUD などは <see cref="Cards.LastingEffects.GetActive"/> で今かかっている効果を読む
        /// 書くのはカードの部品、読んで働かせて期限で戻すのはタイミングの既定の処理 (docs/decisions/0025、0030)
        /// </summary>
        public LastingEffects LastingEffects { get; } = new LastingEffects();

        /// <summary>
        /// この試合で自分の駒が回復した回数 (祈りの数珠のため、#115) 体力が実際に増えたときだけ数える
        /// 数えるのは回復したときの既定の処理 (Timings.HealCountRule、docs/decisions/0025)
        /// </summary>
        public int HealCount { get; private set; }

        /// <summary>回復した回数を 1 増やす 回復したときの処理が呼ぶ</summary>
        internal void CountHeal()
        {
            HealCount++;
        }

        /// <summary>
        /// この手番に自分の駒が移動した回数 (風車への突撃の「この手番に自分の駒が移動していれば」、#108)
        /// 通常の移動もカードによる移動も数える (ユーザーの判断) 移動終了時の既定の処理 (Timings.MoveCountRule) が数え、自分のターン開始時に 0 に戻す (docs/decisions/0026)
        /// 相手の手番のあいだは、前の自分の手番の回数のまま (相手の効果で動かされた分は足される) 読むのは自分の手番だけにする
        /// </summary>
        public int MovesThisTurn { get; private set; }

        /// <summary>この手番に移動した回数を 1 増やす 移動終了時の処理が呼ぶ</summary>
        internal void CountMove()
        {
            MovesThisTurn++;
        }

        /// <summary>この手番に移動した回数を 0 に戻す 自分のターン開始時の処理が呼ぶ</summary>
        internal void ResetMoves()
        {
            MovesThisTurn = 0;
        }

        /// <summary>どちらのプレイヤーか</summary>
        public abstract PlayerSide Side { get; }

        /// <summary>このプレイヤーの駒 体力もここから読み、ダメージと回復は駒の体力に与える</summary>
        public abstract Piece Piece { get; }

        /// <summary>手札の枚数</summary>
        public abstract int HandCount { get; }

        /// <summary>手札の上限枚数 (GameConfig.HandLimit)</summary>
        public abstract int HandLimit { get; }

        /// <summary>山札の残り枚数</summary>
        public abstract int DeckCount { get; }

        /// <summary>捨て札の枚数</summary>
        public abstract int DiscardCount { get; }

        /// <summary>今のコストの残り 手番でないあいだは、最後の手番の残りのまま</summary>
        public abstract int RemainingCost { get; }

        /// <summary>
        /// このカードを今の手番で既に使ったかを返す 「1回の手番に1枚だけ使える」の確かめに使う
        /// 同じカードは同じインスタンスで表すので、参照で比べる (docs/decisions/0018)
        /// </summary>
        /// <param name="card">調べるカード</param>
        /// <returns>今の手番で使っていれば true 手番が変わると false に戻る</returns>
        public abstract bool HasUsedThisTurn(Card card);

        /// <summary>
        /// カードの効果で最大 count 枚引く ドローのコストを払わず、手番のドローの回数にも数えない (#107 で決定)
        /// 手札の上限か、山札と捨て札が尽きたら止める 山札が空なら捨て札を切り直す (ふつうのドローと同じ)
        /// </summary>
        /// <param name="count">引きたい枚数 0 以上</param>
        /// <returns>実際に引いた枚数</returns>
        internal abstract int DrawByEffect(int count);

        /// <summary>この手番に使えるコストを足す 1 ターンの量 (Q-03) を超えてよい 使い残した分は、ほかの残りと同じく手番の終わりの決まりに従う</summary>
        /// <param name="amount">足す量 0 以上</param>
        internal abstract void AddCost(int amount);

        /// <summary>
        /// 手札から乱数で選んだ 1 枚を、コストを払わずに捨て札に置く (鴉の密書、#110) 手札が空なら何もしない
        /// </summary>
        /// <param name="random">選ぶのに使う乱数 試合が注入したもの</param>
        /// <returns>捨てたら true、手札が空なら false</returns>
        internal abstract bool DiscardRandomFromHand(Random random);
    }
}
