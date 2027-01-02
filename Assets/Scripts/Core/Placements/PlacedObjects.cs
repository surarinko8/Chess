using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Placements
{
    /// <summary>
    /// 1 試合の、盤のマスに置かれたもの (今は罠だけ) の置き場 (仕様書「罠」、#134、docs/decisions/0033)
    /// 相手に見えない罠を公開のメンバーから読めないよう、盤 (GameBoard) ではなく Core の中だけのここに持つ (ユーザーの判断)
    /// 外からは、見る人を付けた問い合わせ (Match.GetPlacedObjects) で、その人に見えるものだけを読む
    /// <para>
    /// 1 つのマスには、持ち主ごとに 1 つまで置ける 相手の見えない罠があるマスにも置けるので、両者の罠が同じマスに重なることがある (ユーザーの判断)
    /// 一覧は置いた順に並べ、置ける数を超えたときは前から (一番古いものから) 消す
    /// 建造物 (#138) も、種類と項目を足してここに置く
    /// </para>
    /// </summary>
    internal sealed class PlacedObjects
    {
        /// <summary>置かれたもの 置いた順 (一番古いものが先頭)</summary>
        private readonly List<PlacedObject> _objects = new List<PlacedObject>();

        /// <summary>
        /// 置く人がそのマスに置けないか 自分のものがあるマスと、自分から見える相手のもの (相手から見える罠、角灯で見えた罠) があるマスには置けない
        /// 相手の見えない罠は見ないので、候補から相手の見えない罠の場所はわからない (ユーザーの判断、#134)
        /// 駒がいるかは見ない (呼び出し側が確かめる)
        /// </summary>
        /// <param name="placer">置く人</param>
        /// <param name="position">マス</param>
        /// <returns>置けないなら true</returns>
        internal bool IsTakenFor(PlayerSide placer, BoardPosition position)
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                var placed = _objects[i];
                if (placed.Position == position && placed.IsVisibleTo(placer))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 罠を置く 置ける数 (<see cref="TrapDefinition.Limit"/>) に達していれば、持ち主の同じ種類のうち一番古いものを消してから置く (ユーザーの判断、#134)
        /// 置けるマスかは呼び出し側が確かめる
        /// </summary>
        /// <param name="trap">罠の決まり</param>
        /// <param name="owner">置く人</param>
        /// <param name="position">置くマス</param>
        /// <param name="card">もとになったカード</param>
        internal void Place(TrapDefinition trap, PlayerSide owner, BoardPosition position, Card card)
        {
            if (trap.Limit > 0)
            {
                // 一覧は置いた順なので、前から消せば古いものから消える
                while (Count(owner, trap.Kind) >= trap.Limit)
                {
                    _objects.RemoveAt(IndexOfOldest(owner, trap.Kind));
                }
            }
            _objects.Add(new PlacedObject(trap, owner, position, card));
        }

        /// <summary>置いたものを取り除く (発動して消える罠)</summary>
        /// <param name="placed">取り除くもの</param>
        internal void Remove(PlacedObject placed)
        {
            _objects.Remove(placed);
        }

        /// <summary>
        /// 駒がマスに止まったときに発動する罠を、置いた順に呼び出し側のバッファに書く 駒の持ち主の相手が置いた罠だけ (自分の罠は発動しない)
        /// </summary>
        /// <param name="mover">止まった駒の持ち主</param>
        /// <param name="position">止まったマス</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        internal void CollectTriggered(PlayerSide mover, BoardPosition position, List<PlacedObject> results)
        {
            results.Clear();
            for (var i = 0; i < _objects.Count; i++)
            {
                var placed = _objects[i];
                if (placed.Position == position && placed.Owner != mover)
                {
                    results.Add(placed);
                }
            }
        }

        /// <summary>見る人に見えるものを、置いた順に呼び出し側のバッファに書く</summary>
        /// <param name="viewer">見る人</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        internal void GetVisible(PlayerSide viewer, List<PlacedObjectView> results)
        {
            results.Clear();
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i].IsVisibleTo(viewer))
                {
                    results.Add(_objects[i].ToView());
                }
            }
        }

        /// <summary>今盤にある、見る人の相手の罠をすべて見る人から見えるようにする (角灯) あとから置かれた罠は見えないまま</summary>
        /// <param name="viewer">見えるようにする人</param>
        internal void RevealTo(PlayerSide viewer)
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i].Owner != viewer)
                {
                    _objects[i].Reveal();
                }
            }
        }

        /// <summary>
        /// 手番が終わったときに、期限が来たものを取り除く 「置いた人の相手の次の手番の終わりまで」の罠 (四方の鉄菱) は、置いた人の相手の手番が終わると消える
        /// 罠は置いた人の手番に置くので、置いたあと最初の相手の手番の終わりが期限になる
        /// </summary>
        /// <param name="ending">手番を終える人</param>
        internal void RemoveExpired(PlayerSide ending)
        {
            // 後ろから消すと、消したあとの添字がずれない
            for (var i = _objects.Count - 1; i >= 0; i--)
            {
                var placed = _objects[i];
                if (placed.Trap.Lifetime == TrapLifetime.UntilOpponentTurnEnd && placed.Owner != ending)
                {
                    _objects.RemoveAt(i);
                }
            }
        }

        /// <summary>持ち主が置いている、その種類のものの数</summary>
        /// <param name="owner">持ち主</param>
        /// <param name="kind">種類</param>
        /// <returns>数</returns>
        private int Count(PlayerSide owner, PlacedObjectKind kind)
        {
            var count = 0;
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i].Owner == owner && _objects[i].Trap.Kind == kind)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>持ち主が置いている、その種類のもののうち一番古いものの添字</summary>
        /// <param name="owner">持ち主</param>
        /// <param name="kind">種類</param>
        /// <returns>添字</returns>
        /// <exception cref="InvalidOperationException">1 つもないとき (数えてから呼ぶので、ふつうは起きない)</exception>
        private int IndexOfOldest(PlayerSide owner, PlacedObjectKind kind)
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i].Owner == owner && _objects[i].Trap.Kind == kind)
                {
                    return i;
                }
            }
            throw new InvalidOperationException("消すものがない");
        }
    }
}
