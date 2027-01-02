using System;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Matches
{
    /// <summary>
    /// デバッグのために、試合の状態を手番や決まりを通さずに変える窓口 (#146、docs/decisions/0039)
    /// 試合の始めの手札と山札の上の並びを指定して始める口と、試合中に手札にカードを足す・残りのコストを変える・駒の体力を変える口を持つ
    /// <para>
    /// 通常の試合の流れ (画面の操作、CPU、オンライン) からは呼ばない エディタのデバッグのウィンドウ (Assets/Scripts/Editor/Debugging) だけが使う
    /// 状態を変える操作は <see cref="Match{TCard}"/> を通す約束 (docs/decisions/0019) の例外で、ここに分けて置くことで、試合の窓口を通常の操作だけに保つ
    /// </para>
    /// <para>
    /// 書き換えはタイミング (ドロー時・ダメージ時・回復時など、docs/decisions/0025) を通さず、状態を直接変える
    /// 手番でない人の状態も変えられる 試合が終わったあとは変えない (false を返す) 始める前に呼ぶのは呼び出し側の誤りなので例外にする
    /// </para>
    /// </summary>
    public static class MatchDebug
    {
        /// <summary>
        /// 最初の手札と山札の上の並びを指定して試合を始める <see cref="Match{TCard}.Start()"/> の代わりに 1 回だけ呼ぶ
        /// シャッフルの直後に、山札の上の並びを指定の先頭が一番上になるように置く そのあと指定した手札を先に入れ、
        /// 通常の枚数 (先攻は GameConfig.InitialHandSize 枚、後攻は 1 枚多く) に足りない分を山札から引いて補う (補う分にも山札の上の指定が先頭から使われる)
        /// 指定が通常の枚数以上なら山札からは引かず、山札の上の指定はすべて手番で引くカードとして残る
        /// 指定したカードは山札の外から足す (山札からは抜かない) 指定がない (null か空) ときは通常の <see cref="Match{TCard}.Start()"/> と同じになる
        /// </summary>
        /// <typeparam name="TCard">カードの型</typeparam>
        /// <param name="match">始める試合</param>
        /// <param name="opening">最初の手札と山札の上の並び 指定しないときは null</param>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">既に始めているとき</exception>
        /// <exception cref="ArgumentException">指定した手札が手札の上限より多いとき 試合は始めない</exception>
        public static void Start<TCard>(Match<TCard> match, MatchOpening<TCard> opening) where TCard : Card
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            match.StartWithOpening(opening);
        }

        /// <summary>
        /// 手札の最後にカードを足す 山札からは引かず、コストもドローの回数も変えず、ドロー時も知らせない
        /// 手札の上限は通常のドローと同じく超えない (画面の手札は上限の枚数だけ用意しているため、docs/decisions/0031)
        /// </summary>
        /// <typeparam name="TCard">カードの型</typeparam>
        /// <param name="match">始まっている試合</param>
        /// <param name="side">足す人 手番でなくてよい</param>
        /// <param name="card">足すカード</param>
        /// <returns>足したら true 手札が上限のときと、試合が終わったあとは false</returns>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> か <paramref name="card"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合を始める前のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> が定義されていない値のとき</exception>
        public static bool TryAddCardToHand<TCard>(Match<TCard> match, PlayerSide side, TCard card) where TCard : Card
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (card == null) throw new ArgumentNullException(nameof(card));
            RequireStarted(match);
            var player = match.GetPlayer(side);
            if (match.IsOver)
            {
                return false;
            }
            return player.Cards.AddToHand(card);
        }

        /// <summary>
        /// 残りのコストを書き換える 1 ターンの量を超えてよい 払った合計は変えない
        /// 書き換えた残りも、手番の終わりの持ち越し (ナイトの特殊能力、TurnCost.EndTurn) の元になる
        /// 手番でない人の残りは、その人の次の手番の始めの補充で置き換わる
        /// </summary>
        /// <typeparam name="TCard">カードの型</typeparam>
        /// <param name="match">始まっている試合</param>
        /// <param name="side">書き換える人 手番でなくてよい</param>
        /// <param name="value">新しい残り 0 以上</param>
        /// <returns>書き換えたら true 試合が終わったあとは false</returns>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> が負のとき、<paramref name="side"/> が定義されていない値のとき</exception>
        /// <exception cref="InvalidOperationException">試合を始める前のとき</exception>
        public static bool TrySetRemainingCost<TCard>(Match<TCard> match, PlayerSide side, int value) where TCard : Card
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "残りのコストは 0 以上");
            }
            RequireStarted(match);
            var player = match.GetPlayer(side);
            if (match.IsOver)
            {
                return false;
            }
            player.Cost.SetRemaining(value);
            return true;
        }

        /// <summary>
        /// 駒の体力を書き換える 範囲は 0 から最大体力 (GameConfig.MaxHealth、Q-02 で 20) まで ダメージ時・回復時は知らせない
        /// 最低値 (打ち切りの比べに使う) は下げたときだけ下がる 0 にすると戦闘不能で試合が終わり、試合終了時を知らせる
        /// 試合が終わったあとは書き換えないので、戦闘不能の駒を戻すことはない
        /// </summary>
        /// <typeparam name="TCard">カードの型</typeparam>
        /// <param name="match">始まっている試合</param>
        /// <param name="side">駒の持ち主</param>
        /// <param name="value">新しい体力 0 以上、最大体力以下</param>
        /// <returns>書き換えたら true 試合が終わったあとは false</returns>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> が範囲の外のとき、<paramref name="side"/> が定義されていない値のとき</exception>
        /// <exception cref="InvalidOperationException">試合を始める前のとき</exception>
        public static bool TrySetHealth<TCard>(Match<TCard> match, PlayerSide side, int value) where TCard : Card
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            RequireStarted(match);
            var health = match.GetPlayer(side).Piece.Health;
            if (value < 0 || value > health.Max)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "体力は 0 以上、最大体力 (" + health.Max + ") 以下");
            }
            if (match.IsOver)
            {
                return false;
            }
            health.SetCurrent(value);
            // 勝敗は体力から読むので、0 にしたときは通常の操作と同じく試合終了時を 1 回だけ知らせ、試合の終わりの扱いをそろえる
            match.RaiseMatchEndIfOver();
            return true;
        }

        /// <summary>試合が始まっていることを確かめる</summary>
        /// <typeparam name="TCard">カードの型</typeparam>
        /// <param name="match">試合</param>
        /// <exception cref="InvalidOperationException">始める前のとき</exception>
        private static void RequireStarted<TCard>(Match<TCard> match) where TCard : Card
        {
            if (!match.IsStarted)
            {
                throw new InvalidOperationException("試合を始めてから書き換える");
            }
        }
    }
}
