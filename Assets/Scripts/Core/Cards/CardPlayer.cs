using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの効果の部品 (<see cref="CardEffect"/>) から触れる、1 人のプレイヤーの状態 (docs/decisions/0024)
    /// 試合のプレイヤーの状態 (Matches.PlayerState) がこれを継承する 手札の型 (TCard) によらずに部品から触れられるよう、型引数のない基底にしている
    /// 読むものは公開し、状態を変える操作は Core の中 (部品) からだけ呼べる (変更は試合を通す約束、docs/decisions/0019)
    /// しばらく続く効果 (#110) は、ここか PlayerState に欄を足して持つ
    /// 欄を読んで効果を実際に働かせる処理は、タイミングの処理 (Timings.TimingRule) に書く (docs/decisions/0025)
    /// </summary>
    public abstract class CardPlayer
    {
        /// <summary>Core の中でだけ継承できるようにする 状態を変える操作を外から差し替えさせないため</summary>
        internal CardPlayer()
        {
        }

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
    }
}
