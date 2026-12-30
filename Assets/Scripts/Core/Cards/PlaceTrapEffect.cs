using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Placements;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「盤のマスに罠を置く」(仕様書「罠」と、くくり罠・落とし穴・毒の薔薇・四方の鉄菱、#134、docs/decisions/0033)
    /// 置けるマスの候補は形 (<see cref="MoveShape"/>) が出す、使った駒から見た空きマス (駒のいないマス) から、置き場が置けないとするマスを除いたもの
    /// 置き場が除くのは、自分のものがあるマスと、自分から見える相手のものがあるマス 相手の見えない罠のマスは除かない (ユーザーの判断)
    /// <para>
    /// 1 マスを選んで置く罠は、移動補助カードと同じく候補のマスから行き先を選ぶ (docs/decisions/0024 の 3-A)
    /// 候補のすべてに置く罠 (四方の鉄菱) は行き先を選ばず、候補が 1 つもなければ使えない (効果を与えられないカードは使えない、仕様書「カードの種類」)
    /// </para>
    /// </summary>
    public sealed class PlaceTrapEffect : CardEffect
    {
        /// <summary>置く罠の決まり</summary>
        public TrapDefinition Trap { get; }

        /// <summary>置けるマスの形 使った駒から見たマスで、駒のいないマスだけを出す 罠は駒を動かさないので、形の飛び越えるかは見ない</summary>
        public MoveShape Squares { get; }

        /// <summary>true なら、候補のマスすべてに置く (四方の鉄菱) false なら、選んだ 1 マスに置く</summary>
        public bool PlacesOnAll { get; }

        /// <summary>1 マスを選んで置くときだけ、行き先を場面で受け取る</summary>
        public override bool UsesDestination => !PlacesOnAll;

        /// <summary>罠の決まりと置けるマスの形を決めて作る</summary>
        /// <param name="trap">置く罠の決まり</param>
        /// <param name="squares">置けるマスの形</param>
        /// <param name="placesOnAll">候補のマスすべてに置くか</param>
        /// <exception cref="ArgumentNullException"><paramref name="trap"/> か <paramref name="squares"/> が null のとき</exception>
        public PlaceTrapEffect(TrapDefinition trap, MoveShape squares, bool placesOnAll = false)
        {
            Trap = trap ?? throw new ArgumentNullException(nameof(trap));
            Squares = squares ?? throw new ArgumentNullException(nameof(squares));
            PlacesOnAll = placesOnAll;
        }

        /// <summary>
        /// 1 マスを選んで置く罠の、置けるマスの候補を呼び出し側のバッファに書く 候補のすべてに置く罠では空にする (行き先を選ばないため)
        /// </summary>
        /// <param name="context">使う場面 試合の中の場面であること</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (PlacesOnAll)
            {
                results.Clear();
                return;
            }
            CollectSquares(context, results);
        }

        /// <summary>
        /// 行き先を選んだ場面では、その行き先が候補にあれば true それ以外では、候補が 1 つでもあれば true
        /// </summary>
        /// <param name="context">使う場面 試合の中の場面であること</param>
        /// <returns>実行できるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!PlacesOnAll && context.Destination.HasValue)
            {
                // 一覧を作らずに 1 マスだけ確かめる
                var destination = context.Destination.Value;
                return Squares.Contains(context.Board, context.User, destination)
                    && !context.RequirePlacements().IsTakenFor(RequirePlayer(context).Side, destination);
            }
            var buffer = context.ScratchPositions;
            CollectSquares(context, buffer);
            var any = buffer.Count > 0;
            buffer.Clear();
            return any;
        }

        /// <summary>選んだマス (候補のすべてに置く罠では候補のすべて) に罠を置く 置けることは使う前に確かめてある (<see cref="CanApply"/>)</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">1 マスを選んで置く罠を、行き先のない場面で実行したとき (使う入り口が確かめるので、ふつうは起きない)</exception>
        protected internal override void Apply(CardContext context)
        {
            var placements = context.RequirePlacements();
            var owner = RequirePlayer(context).Side;
            if (!PlacesOnAll)
            {
                var destination = context.Destination ?? throw new InvalidOperationException("1 マスを選んで置く罠は、行き先を選んだ場面でだけ実行できる");
                placements.Place(Trap, owner, destination, context.Card);
                return;
            }
            var squares = context.ScratchPositions;
            CollectSquares(context, squares);
            for (var i = 0; i < squares.Count; i++)
            {
                placements.Place(Trap, owner, squares[i], context.Card);
            }
            squares.Clear();
        }

        /// <summary>置けるマスを、形の並びの順に呼び出し側のバッファに書く</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        private void CollectSquares(CardContext context, List<BoardPosition> results)
        {
            var placements = context.RequirePlacements();
            var placer = RequirePlayer(context).Side;
            Squares.GetDestinations(context.Board, context.User, results);
            // 置けないマスを前から詰めて取り除く RemoveAll は条件の委譲を作るので、画面が問い合わせるたびに生成しないよう手で詰める
            var kept = 0;
            for (var i = 0; i < results.Count; i++)
            {
                if (!placements.IsTakenFor(placer, results[i]))
                {
                    results[kept++] = results[i];
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }
    }
}
