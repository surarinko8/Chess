using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「相手の駒を、カードが出す候補のマスから選んだ行き先へ動かす」(女王の扇、#134、docs/decisions/0033)
    /// 候補のマスは形 (<see cref="MoveShape"/>) が相手の駒から見て出し、行き先は場面 (<see cref="CardContext.Destination"/>) で受け取る (docs/decisions/0024 の 3-A)
    /// <para>
    /// 相手の駒のカードによる移動として、移動開始時・移動中・移動終了時を通る (docs/decisions/0025) 動かした先が罠のマスなら、移動終了時に罠が発動する
    /// 動いた回数などは動いた駒の持ち主に数える (相手のカードで動かされても持ち主に数える、ユーザーの判断、#120)
    /// くくり罠は自分で動かす移動だけを止めるので、くくり罠で止まった駒も動かせる (ユーザーの判断、#134)
    /// </para>
    /// </summary>
    public sealed class PushOpponentEffect : CardEffect
    {
        /// <summary>行き先の候補の形 相手の駒から見たマス</summary>
        public MoveShape Shape { get; }

        /// <summary>行き先を場面で受け取る</summary>
        public override bool UsesDestination => true;

        /// <summary>候補の形を決めて作る</summary>
        /// <param name="shape">行き先の候補の形</param>
        /// <exception cref="ArgumentNullException"><paramref name="shape"/> が null のとき</exception>
        public PushOpponentEffect(MoveShape shape)
        {
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        }

        /// <summary>相手の駒を動かせる候補のマスを、呼び出し側のバッファに書く 移動開始時の処理が断る行き先は除く</summary>
        /// <param name="context">使う場面 試合の中の場面であること</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            var target = RequireTarget(context);
            Shape.GetDestinations(context.Board, target, results);
            // 断られたものを前から詰めて取り除く RemoveAll は条件の委譲を作るので、画面が問い合わせるたびに生成しないよう手で詰める
            var kept = 0;
            for (var i = 0; i < results.Count; i++)
            {
                if (context.CanMoveByCard(target, results[i]))
                {
                    results[kept++] = results[i];
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }

        /// <summary>行き先を選んだ場面では、その行き先が候補にあれば true それ以外では、候補が 1 つでもあれば true</summary>
        /// <param name="context">使う場面 試合の中の場面であること</param>
        /// <returns>実行できるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var target = RequireTarget(context);
            if (context.Destination.HasValue)
            {
                var destination = context.Destination.Value;
                return Shape.Contains(context.Board, target, destination) && context.CanMoveByCard(target, destination);
            }
            var buffer = context.ScratchPositions;
            GetDestinations(context, buffer);
            var any = buffer.Count > 0;
            buffer.Clear();
            return any;
        }

        /// <summary>相手の駒をカードの移動として行き先へ動かす 行けることは使う前に確かめてある (<see cref="CanApply"/>)</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">行き先のない場面のとき (使う入り口が確かめるので、ふつうは起きない)</exception>
        protected internal override void Apply(CardContext context)
        {
            var destination = context.Destination ?? throw new InvalidOperationException("相手の駒を動かす部品は行き先を選んだ場面でだけ実行できる");
            context.MoveByCard(RequireTarget(context), destination, Shape.Jump);
        }

        /// <summary>動かす相手の駒を返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>相手の駒</returns>
        /// <exception cref="InvalidOperationException">相手を持たない場面 (試合の外) のとき</exception>
        private static Piece RequireTarget(CardContext context)
        {
            var opponent = context.Opponent ?? throw new InvalidOperationException("相手の駒を動かす部品は試合の中の場面でだけ使える");
            return opponent.Piece;
        }
    }
}
