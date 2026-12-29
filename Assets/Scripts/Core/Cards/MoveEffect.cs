using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「使った駒を、カードが出す候補のマスから選んだ行き先へ動かす」(仕様書「カード一覧」の移動補助、#109)
    /// docs/decisions/0024 の 3-A により、候補のマスは形 (<see cref="MoveShape"/>) が出し、行き先は場面 (<see cref="CardContext.Destination"/>) で受け取る
    /// <para>
    /// 移動のコストは払わない (カードのコストだけ) 試合の中では、移動の種類をカード (Timings.MoveKind.Card) にして移動のタイミングを通る (docs/decisions/0025)
    /// 移動開始時の処理が断る行き先は候補に入れない 動いた駒は盤が「一度でも動いた駒」として記録するので、ポーンの最初の移動にも数える (docs/decisions/0021)
    /// 動く前にいたマスを場面に記録し、後ろの部品 (陽動の蹄のダメージ) が読む (docs/decisions/0026 の 1-A)
    /// </para>
    /// </summary>
    public sealed class MoveEffect : CardEffect
    {
        /// <summary>行き先の候補の形</summary>
        public MoveShape Shape { get; }

        /// <summary>行き先を場面で受け取る</summary>
        public override bool UsesDestination => true;

        /// <summary>候補の形を決めて作る</summary>
        /// <param name="shape">行き先の候補の形</param>
        /// <exception cref="ArgumentNullException"><paramref name="shape"/> が null のとき</exception>
        public MoveEffect(MoveShape shape)
        {
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        }

        /// <summary>
        /// 使った駒が行ける候補のマスを、呼び出し側のバッファに書く 試合の中の場面では、移動開始時の処理が断る行き先を除く
        /// 並びは形の並び (<see cref="MoveShape.GetDestinations"/>) から断られたものを飛ばしたもの
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public override void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            Shape.GetDestinations(context.Board, context.User, results);
            // 断られたものを前から詰めて取り除く RemoveAll は条件の委譲を作るので、画面が問い合わせるたびに生成しないよう手で詰める
            var kept = 0;
            for (var i = 0; i < results.Count; i++)
            {
                if (context.CanMoveByCard(context.User, results[i]))
                {
                    results[kept++] = results[i];
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }

        /// <summary>
        /// 行き先を選んだ場面では、その行き先が候補にあれば true 行き先を選ぶ前の場面 (画面が使えるカードを見分けるとき) では、候補が 1 つでもあれば true
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <returns>実行できるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (context.Destination.HasValue)
            {
                // 一覧を作らずに 1 マスだけ確かめる
                var destination = context.Destination.Value;
                return Shape.Contains(context.Board, context.User, destination) && context.CanMoveByCard(context.User, destination);
            }
            var buffer = context.ScratchPositions;
            GetDestinations(context, buffer);
            var any = buffer.Count > 0;
            buffer.Clear();
            return any;
        }

        /// <summary>動く前のマスを記録してから、使った駒を行き先へ動かす 行けることは使う前に確かめてある (<see cref="CanApply"/>)</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">行き先のない場面のとき (使う入り口が確かめるので、ふつうは起きない)</exception>
        protected internal override void Apply(CardContext context)
        {
            var destination = context.Destination ?? throw new InvalidOperationException("移動の部品は行き先を選んだ場面でだけ実行できる");
            context.Board.TryGetPosition(context.User, out var origin);
            context.RecordMoveOrigin(origin);
            context.MoveByCard(context.User, destination, Shape.Jump);
        }
    }
}
