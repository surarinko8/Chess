using System;
using System.Collections.Generic;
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

        /// <summary>
        /// この手番に自分の駒が斜め前に 1 マス動いた回数 (槍の隊列の「この手番に斜め前に1マス動いていれば」、#136)
        /// 数え方は <see cref="ForwardDiagonalSteps"/> と同じ (ポーンの駒だけ、持ち主に数える、ユーザーの判断、#136) で、自分のターン開始時に 0 に戻す
        /// 相手の手番のあいだは、前の自分の手番の回数のまま (相手のカードで動かされた分は足される) 読むのは自分の手番だけにする (<see cref="MovesThisTurn"/> と同じ)
        /// </summary>
        public int ForwardDiagonalStepsThisTurn { get; private set; }

        /// <summary>斜め前に 1 マス動いた回数 (試合のあいだと、この手番) を 1 増やす 移動終了時の処理が呼ぶ</summary>
        internal void CountForwardDiagonalStep()
        {
            ForwardDiagonalSteps++;
            ForwardDiagonalStepsThisTurn++;
        }

        /// <summary>この手番に斜め前に 1 マス動いた回数を 0 に戻す 自分のターン開始時の処理が呼ぶ (試合のあいだの回数は戻さない)</summary>
        internal void ResetForwardDiagonalStepsThisTurn()
        {
            ForwardDiagonalStepsThisTurn = 0;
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
        /// カードによる移動は払わないので 0 (移動補助カードのコストはカードの側に入る、ユーザーの判断、#120) 戻し方は <see cref="NormalMovesThisTurn"/> と同じ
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
        /// この試合で使った「1 試合に 1 枚だけ」のカード (王の賭け、#136) 同じカードは同じインスタンスなので参照で比べる (docs/decisions/0018)
        /// 部品 (<see cref="OncePerMatchEffect"/>) を持つカードだけを記録するので、試合のあいだに増えるのはその種類の数まで
        /// </summary>
        private readonly List<Card> _usedOncePerMatch = new List<Card>();

        /// <summary>「1 試合に 1 枚だけ」のカードを、この試合で既に使ったか (王の賭け、#136)</summary>
        /// <param name="card">調べるカード</param>
        /// <returns>使っていれば true 「1 試合に 1 枚だけ」の部品を持たないカードはいつも false</returns>
        public bool HasUsedOncePerMatch(Card card)
        {
            for (var i = 0; i < _usedOncePerMatch.Count; i++)
            {
                if (ReferenceEquals(_usedOncePerMatch[i], card))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>「1 試合に 1 枚だけ」のカードを使ったと記録する 部品 (<see cref="OncePerMatchEffect"/>) が効果を与えるときに呼ぶ</summary>
        /// <param name="card">使ったカード</param>
        internal void RecordOncePerMatchUse(Card card)
        {
            if (!HasUsedOncePerMatch(card))
            {
                _usedOncePerMatch.Add(card);
            }
        }

        /// <summary>山札の上から数えた位置のカードを、取り出さずに見る (古い地図、#136)</summary>
        /// <param name="fromTop">上から何枚目か 0 が一番上 山札の枚数より小さいこと</param>
        /// <returns>そのカード</returns>
        internal abstract Card PeekDeckCard(int fromTop);

        /// <summary>捨て札の位置のカードを見る (拾い物、#136) 捨て札は公開</summary>
        /// <param name="index">捨て札の位置 先頭が一番前に捨てたもの</param>
        /// <returns>そのカード</returns>
        internal abstract Card GetDiscardCard(int index);

        /// <summary>山札の上の count 枚から 1 枚を手札に加え、残りを指定の順で山札の上に戻す (古い地図、#136) コストは払わず、ドローの回数にも数えない</summary>
        /// <param name="count">見た枚数</param>
        /// <param name="pick">手札に加えるカードの、上から何枚目か</param>
        /// <param name="returnOrder">戻す残りのカードの位置を、戻したあとの山札の上から順に並べたもの</param>
        /// <returns>手札に加えたら true、手札が上限なら false</returns>
        internal abstract bool TakeFromDeckTop(int count, int pick, IReadOnlyList<int> returnOrder);

        /// <summary>捨て札の位置のカードを手札に加える (拾い物、#136) コストは払わず、ドローの回数にも数えない</summary>
        /// <param name="index">捨て札の位置</param>
        /// <returns>手札に加えたら true、手札が上限なら false</returns>
        internal abstract bool TakeFromDiscard(int index);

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

        /// <summary>この手番に使えるコストを引く 0 より下にはしない (借り物の時間・王の関所の「次の手番に使えるコスト -」、#136)</summary>
        /// <param name="amount">引く量 0 以上</param>
        internal abstract void ReduceCost(int amount);

        /// <summary>
        /// 手札から乱数で選んだ 1 枚を、コストを払わずに捨て札に置く (鴉の密書、#110) 手札が空なら何もしない
        /// </summary>
        /// <param name="random">選ぶのに使う乱数 試合が注入したもの</param>
        /// <returns>捨てたら true、手札が空なら false</returns>
        internal abstract bool DiscardRandomFromHand(Random random);
    }
}
