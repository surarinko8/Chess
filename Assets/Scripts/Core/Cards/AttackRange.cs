using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃カードの範囲 (docs/design/game-design.md「カードの種類」の攻撃、#12、docs/decisions/0020)。
    /// 使った場面から、攻撃するマスの一覧を求める。盤の外のマスは必ず除く。駒が遮ることはない (範囲に入ったマスはすべて対象)。
    /// 継承は駒からの相対 (<see cref="RelativeRange"/>) と盤の絶対位置 (<see cref="AbsoluteRange"/>) の 2 つ。
    /// 範囲の盤上表示 (#26) と、範囲を選ぶカード (#70) も同じ計算を使う。
    /// </summary>
    public abstract class AttackRange
    {
        /// <summary>
        /// 攻撃するマスの一覧を、呼び出し側のバッファに書く。盤の外のマスは含めない。
        /// 操作のたびに一覧を作らないよう、書き込み先は呼び出し側が持って使い回す (docs/decisions/0016 と同じ形)。
        /// </summary>
        /// <param name="context">使う場面。</param>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        public void GetPositions(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            Collect(context, results);
            RemoveOutsideBoard(context, results);
        }

        /// <summary>
        /// 使う前の問い合わせ (対象がいるか、盤上の表示) に使う、攻撃されうるマスの一覧を書く。盤の外のマスは含めない
        /// 乱数で選ぶ範囲 (流れ星、#137) は、乱数を使わずに選ばれうるマスすべてを返す (問い合わせで乱数の並びを進めないため) それ以外は <see cref="GetPositions"/> と同じ
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public void GetCandidatePositions(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            CollectCandidates(context, results);
            RemoveOutsideBoard(context, results);
        }

        /// <summary>
        /// 盤の外のマスを一覧から除く。除く処理を全範囲で同じにするため、継承側ではなくここで行う 先頭から詰めて、新しい一覧を作らない
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">除く対象の一覧</param>
        private static void RemoveOutsideBoard(CardContext context, List<BoardPosition> results)
        {
            var kept = 0;
            for (var i = 0; i < results.Count; i++)
            {
                if (context.Board.Contains(results[i]))
                {
                    results[kept++] = results[i];
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }

        /// <summary>
        /// 攻撃されうるマスを盤の外も含めて <paramref name="results"/> に足す。既定では <see cref="Collect"/> と同じ
        /// 乱数で選ぶ範囲だけが上書きして、選ぶ前のマスすべてを足す
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先 空で渡される</param>
        protected virtual void CollectCandidates(CardContext context, List<BoardPosition> results)
        {
            Collect(context, results);
        }

        /// <summary>
        /// 範囲を決めるのに、選んだマス (<see cref="CardContext.Destination"/>) を使うか 既定では使わない
        /// 使う範囲 (鎖の一閃の「1 方向を選ぶ」<see cref="ChosenDirectionRange"/>、#120) を持つ攻撃カードは、移動補助カードの行き先と同じ口で、候補のマスから選んで使う (docs/decisions/0032)
        /// </summary>
        public virtual bool UsesDestination => false;

        /// <summary>選べるマスの候補を、呼び出し側のバッファに書く 状態は変えない 既定では候補がない (空にする)</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public virtual void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
        }

        /// <summary>マスが選べる候補かを返す 状態は変えない 既定では候補がないので false</summary>
        /// <param name="context">使う場面</param>
        /// <param name="position">調べるマス</param>
        /// <returns>候補なら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public virtual bool IsDestination(CardContext context, BoardPosition position)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return false;
        }

        /// <summary>範囲のマスを盤の外も含めて <paramref name="results"/> に足す。盤の外は <see cref="GetPositions"/> が除く。</summary>
        /// <param name="context">使う場面。</param>
        /// <param name="results">足す先。空で渡される。</param>
        protected abstract void Collect(CardContext context, List<BoardPosition> results);
    }
}
