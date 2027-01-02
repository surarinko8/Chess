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
        /// この試合で自分の駒が斜め前に 1 マス動いた回数 (ポーンの軸、行軍の刻み目のため、#120) 手番をまたいで試合のあいだ数え続ける
        /// 通常の移動もカードによる移動も数え、千鳥足の行軍は 2 回とも数える (ユーザーの判断、仕様書「カード一覧」)
        /// 数えるのはポーンの駒だけで、だれが動かしても (相手のカードで動かされても) その駒の持ち主に数える (ユーザーの判断、#120)
        /// 数えるのは移動終了時の既定の処理 (Timings.ForwardDiagonalStepCountRule、docs/decisions/0025) 入れ替えは移動ではないので数えない (docs/decisions/0028)
        /// </summary>
        public int ForwardDiagonalSteps { get; private set; }

        /// <summary>斜め前に 1 マス動いた回数を 1 増やす 移動終了時の処理が呼ぶ</summary>
        internal void CountForwardDiagonalStep()
        {
            ForwardDiagonalSteps++;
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

        /// <summary>
        /// この人の手番に通常の移動をした回数 (鎖の一閃の「相手の駒が直前の手番に通常の移動をしていなければ」、#120)
        /// 下の 2 つとあわせて「その人の手番の値」で、自分のターン開始時に 0 に戻す 相手の手番のあいだは直前の自分の手番の値のまま残るので、
        /// 自分の手番に相手の欄を読むと直前の相手の手番の値になる 試合の最初の手番では 0 (「何もしなかった」とみなす、ユーザーの判断、#120)
        /// 数えるのは手番の人の操作だけで、移動終了時とターン開始時の既定の処理 (Timings.TurnSpendingCountRule、docs/decisions/0032) が数えて戻す
        /// </summary>
        public int NormalMovesThisTurn { get; private set; }

        /// <summary>
        /// この人の手番に通常の移動で払ったコストの合計 (足音の代償、#120) 移動開始時の処理 (鉛の足枷など) で変わったあとの、実際に払った量
        /// カードによる移動は払わないので 0 (移動補助カードのコストはカードの側に入る、ユーザーの判断、#120) 追い風の分で払った量も入れない (#135、docs/decisions/0037) 戻し方は <see cref="NormalMovesThisTurn"/> と同じ
        /// </summary>
        public int MoveCostThisTurn { get; private set; }

        /// <summary>
        /// この人の手番に払ったコストの合計 (移動・ドロー・カードの使用のすべて) 自分のターン開始時に 0 に戻り、相手の手番のあいだは直前の自分の手番の値のまま
        /// 足りずに失敗した操作と、効果で引いたドロー (コストを払わない) は入らない
        /// </summary>
        public abstract int CostPaidThisTurn { get; }

        /// <summary>
        /// この人の手番にカードとドローで払ったコストの合計 (浪費の報い、#120) 実際に払った量 (鍛冶場の蹄鉄・霧の帳などで変わったあと) で、効果で引いたドローは 0
        /// コストを使うのは移動・ドロー・カードの 3 つだけ (仕様書「ターンとコスト」) なので、払った合計から移動の分を引いて出す (docs/decisions/0032)
        /// </summary>
        public int CardAndDrawCostThisTurn => CostPaidThisTurn - MoveCostThisTurn;

        /// <summary>
        /// この手番の、通常の移動にだけ使える残り (追い風、#135、docs/decisions/0037) 共用の残り (<see cref="RemainingCost"/>) とは別で、ドローとカードには使えない
        /// 通常の移動は先にこちらから払い、この分で払った移動は <see cref="MoveCostThisTurn"/> と <see cref="CostPaidThisTurn"/> に数えない 手番の終わりに 0 に戻り、持ち越さない
        /// </summary>
        public abstract int MoveOnlyCost { get; }

        /// <summary>
        /// 通常の移動に払える量 (共用の残り <see cref="RemainingCost"/> + 移動にだけ使える残り <see cref="MoveOnlyCost"/>、#135、docs/decisions/0037)
        /// 画面が移動の行き先を払えるか見分けるときに読む ドローとカードの使用に払えるのは共用の残りだけ
        /// </summary>
        public int AvailableMoveCost => RemainingCost + MoveOnlyCost;

        /// <summary>
        /// この人の手番に最後に終えた自分の駒の移動が、相手の駒の左右の隣のマスで終わったか (通りがけの一突き、#135、docs/decisions/0037)
        /// 通常の移動もカードの移動も、移動のたびに書き換える 入れ替え (入れ替えの仮面) は移動ではないので書き換えない (docs/decisions/0028)
        /// 「その人の手番の値」で、自分のターン開始時に false に戻す 相手の手番のあいだは残るので、自分の手番に相手の欄を読むと直前の相手の手番の値になる (docs/decisions/0032 の形)
        /// 書くのは移動終了時とターン開始時の既定の処理 (Timings.BesideOpponentMoveRule)
        /// </summary>
        public bool LastMoveEndedBesideOpponent { get; private set; }

        /// <summary>最後に終えた移動が相手の駒の左右の隣で終わったかを書く 移動終了時の処理が呼ぶ</summary>
        /// <param name="beside">左右の隣で終わったなら true</param>
        internal void RecordLastMoveBesideOpponent(bool beside)
        {
            LastMoveEndedBesideOpponent = beside;
        }

        /// <summary>通常の移動を 1 回と、その移動で払ったコストを数える 移動終了時の処理が呼ぶ</summary>
        /// <param name="paidCost">その移動で払ったコスト</param>
        internal void CountNormalMove(int paidCost)
        {
            NormalMovesThisTurn++;
            MoveCostThisTurn += paidCost;
        }

        /// <summary>通常の移動の回数とコストを 0 に戻す 自分のターン開始時の処理が呼ぶ (払った合計は手番のコストが自分で戻す)</summary>
        internal void ResetNormalMoves()
        {
            NormalMovesThisTurn = 0;
            MoveCostThisTurn = 0;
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

        /// <summary>この手番の、通常の移動にだけ使える残りを足す (追い風、#135) 手番の終わりに 0 に戻る</summary>
        /// <param name="amount">足す量 0 以上</param>
        internal abstract void AddMoveOnlyCost(int amount);

        /// <summary>
        /// 手札から乱数で選んだ 1 枚を、コストを払わずに捨て札に置く (鴉の密書、#110) 手札が空なら何もしない
        /// </summary>
        /// <param name="random">選ぶのに使う乱数 試合が注入したもの</param>
        /// <returns>捨てたら true、手札が空なら false</returns>
        internal abstract bool DiscardRandomFromHand(Random random);
    }
}
