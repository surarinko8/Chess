using System;

namespace Chess.Core.Turns
{
    /// <summary>
    /// ターンのコストの残り。ドロー・カードの使用・移動で共用する (docs/design/game-design.md「ターンとコスト」)。
    /// ターン開始で決め方 (ICostSupply) の量が補充され、支払いで減る。
    /// </summary>
    public sealed class TurnCost
    {
        /// <summary>1ターンの量の決め方。</summary>
        private readonly ICostSupply _supply;

        /// <summary>次のターンの始めに加わる持ち越し分。<see cref="EndTurn"/> で決まり、<see cref="StartTurn"/> で使い切る。</summary>
        private int _carried;

        /// <summary>今のコストの残り。</summary>
        public int Remaining { get; private set; }

        /// <summary>
        /// この手番に払った量の合計 (移動・ドロー・カードの使用のすべて) <see cref="StartTurn"/> で 0 に戻し、それまでは終えた手番の合計が読める
        /// 足りずに失敗した支払いと、<see cref="Add"/> で足した分・持ち越しは数えない
        /// 「直前の相手の手番に相手がカードとドローで使ったコスト」(浪費の報い) を、合計から移動の分を引いて出すのに使う (#120、docs/decisions/0032)
        /// </summary>
        public int PaidThisTurn { get; private set; }

        /// <summary>
        /// 通常の移動にだけ使える残り (追い風、#135、docs/decisions/0037) 共用の残り (<see cref="Remaining"/>) とは別に持ち、ドローとカードの使用には使えない
        /// 通常の移動は先にこちらから払う (<see cref="TryPayMove"/>) 手番の終わり (<see cref="EndTurn"/>) に 0 に戻り、持ち越さない
        /// </summary>
        public int MoveOnlyRemaining { get; private set; }

        /// <summary>量の決め方を指定して作る。ターンを始めるまで残りは 0。</summary>
        /// <param name="supply">1ターンの量の決め方。</param>
        /// <exception cref="ArgumentNullException"><paramref name="supply"/> が null のとき。</exception>
        public TurnCost(ICostSupply supply)
        {
            _supply = supply ?? throw new ArgumentNullException(nameof(supply));
        }

        /// <summary>
        /// ターンを始め、そのターンの量に残りを置き換える。
        /// <see cref="EndTurn"/> で持ち越した分があれば、量に足す (1 ターンの量を超えてよい。ナイトの特殊能力、#90)。
        /// 持ち越しがなければ、前のターンの残りは捨てる (docs/decisions/0008)。
        /// </summary>
        /// <param name="turn">ターン番号 (1 から始まる)。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="turn"/> が 1 未満のとき。</exception>
        /// <exception cref="InvalidOperationException">決め方が負の量を返したとき。</exception>
        public void StartTurn(int turn)
        {
            if (turn < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(turn), turn, "ターン番号は 1 以上。");
            }
            var amount = _supply.AmountForTurn(turn);
            if (amount < 0)
            {
                throw new InvalidOperationException("コストの量の決め方が負の値を返した。");
            }
            Remaining = amount + _carried;
            PaidThisTurn = 0;
            MoveOnlyRemaining = 0;
            // 持ち越しは1度だけ使う。続けて始め直したときに二重に加わらないようにする。
            _carried = 0;
        }

        /// <summary>
        /// ターンを終える。残りのうち上限までを、次の <see cref="StartTurn"/> に持ち越す。
        /// 残り自体は変えない (次の <see cref="StartTurn"/> までは、終えた時点の残りが読める)。
        /// 持ち越した分を使わずに終えた場合も残りに含まれるので、さらに次へは上限までしか残らない (たまらない)。
        /// 通常の移動にだけ使える残り (<see cref="MoveOnlyRemaining"/>) は 0 に戻す (#135)
        /// </summary>
        /// <param name="carryLimit">持ち越せる量の上限 (0 なら持ち越さない)。駒の特殊能力で決まる (<see cref="Chess.Core.Pieces.PieceAbilities"/>)。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="carryLimit"/> が負のとき。</exception>
        public void EndTurn(int carryLimit)
        {
            if (carryLimit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(carryLimit), carryLimit, "持ち越せる量の上限は 0 以上。");
            }
            _carried = Math.Min(Remaining, carryLimit);
            // 通常の移動にだけ使える残りは「この手番」の分なので、手番の終わりに消し、持ち越しにも入れない (ユーザーの判断、docs/decisions/0037)
            MoveOnlyRemaining = 0;
        }

        /// <summary>
        /// この手番の残りに足す カードの効果 (「この手番に使えるコスト +2」など、#107) が使う
        /// 1 ターンの量を超えてよい 次の <see cref="StartTurn"/> で残りは置き換わるので、足した分は持ち越しの決まり (<see cref="EndTurn"/>) の分しか残らない
        /// </summary>
        /// <param name="amount">足す量 0 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき</exception>
        public void Add(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "足す量は 0 以上");
            }
            Remaining += amount;
        }

        /// <summary>残りで払えるかを調べる。残りは変えない。</summary>
        /// <param name="amount">払う量。</param>
        /// <returns>払えれば true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき。</exception>
        public bool CanPay(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "支払う量は 0 以上。");
            }
            return amount <= Remaining;
        }

        /// <summary>払えるなら払って残りを減らす。足りなければ何も変えない。</summary>
        /// <param name="amount">払う量。</param>
        /// <returns>払えたら true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき。</exception>
        public bool TryPay(int amount)
        {
            if (!CanPay(amount))
            {
                return false;
            }
            Remaining -= amount;
            PaidThisTurn += amount;
            return true;
        }

        /// <summary>
        /// この手番の、通常の移動にだけ使える残りを足す (追い風、#135) 共用の残りは変えない
        /// </summary>
        /// <param name="amount">足す量 0 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき</exception>
        public void AddMoveOnly(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "足す量は 0 以上");
            }
            MoveOnlyRemaining += amount;
        }

        /// <summary>通常の移動のコストを、移動にだけ使える残りと共用の残りを合わせて払えるかを調べる 残りは変えない</summary>
        /// <param name="amount">払う量</param>
        /// <returns>払えれば true</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき</exception>
        public bool CanPayMove(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "支払う量は 0 以上");
            }
            return amount <= Remaining + MoveOnlyRemaining;
        }

        /// <summary>
        /// 通常の移動のコストを払う 先に移動にだけ使える残りから払い、足りない分を共用の残りから払う (ユーザーの判断、docs/decisions/0037)
        /// 足りなければ何も変えない 払った合計 (<see cref="PaidThisTurn"/>) には、共用の残りから払った分だけを数える
        /// </summary>
        /// <param name="amount">払う量</param>
        /// <param name="paidFromShared">共用の残りから払った量 払えなかったときは 0</param>
        /// <returns>払えたら true</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき</exception>
        public bool TryPayMove(int amount, out int paidFromShared)
        {
            paidFromShared = 0;
            if (!CanPayMove(amount))
            {
                return false;
            }
            var fromMoveOnly = Math.Min(amount, MoveOnlyRemaining);
            MoveOnlyRemaining -= fromMoveOnly;
            paidFromShared = amount - fromMoveOnly;
            // 追い風の分で払った移動は「使ったコスト」に数えない (足音の代償・浪費の報い、ユーザーの判断) ので、共用から払った分だけを合計に足す
            Remaining -= paidFromShared;
            PaidThisTurn += paidFromShared;
            return true;
        }
    }
}
