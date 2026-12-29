namespace Chess.Core.Timings
{
    /// <summary>
    /// カードの効果が働くタイミング (docs/decisions/0025、#115 でユーザーが決めた 13 個)
    /// 試合 (Match) が進行の決まった場所で呼び、<see cref="TimingRule"/> の同じ名前のメソッドが一覧の順に呼ばれる
    /// 並びは、1 回の手番の中でおおよそ起きる順
    /// </summary>
    public enum EffectTiming
    {
        /// <summary>試合開始時 最初の手札を配ったあと、先攻の最初のターン開始時より前</summary>
        MatchStart,

        /// <summary>ターン開始時 コストの補充とドロー回数の数え直しのあと</summary>
        TurnStart,

        /// <summary>移動開始時 移動のコストを払う前 コストを変えたり移動を断ったりできる</summary>
        MoveStart,

        /// <summary>移動中 入ったマスごと (行き先を含む) 飛び越える移動は止まるマスだけ 1 回</summary>
        Moving,

        /// <summary>移動終了時 行き先に止まったあと</summary>
        MoveEnd,

        /// <summary>ドロー時 1 枚引くごと コストを払う通常のドローでは、払う前にコストを変えられる</summary>
        Draw,

        /// <summary>カード使用時 カードのコストを払う前 コストを変えたり使用を断ったりできる</summary>
        CardUse,

        /// <summary>カード効果適用終了時 カードの部品をすべて実行したあと</summary>
        CardEffectEnd,

        /// <summary>ダメージを与えるとき 体力を減らす前 量を変えられる</summary>
        DealDamage,

        /// <summary>ダメージを受けるとき ダメージを与えるときのあと、体力を減らす前 量を変えられる</summary>
        TakeDamage,

        /// <summary>回復したとき 体力が実際に増えたあと (満タンで増えなかったときは呼ばない)</summary>
        Healed,

        /// <summary>ターン終了時 手番を終える操作の始め (ナイトのコストの持ち越しより前)</summary>
        TurnEnd,

        /// <summary>試合終了時 勝敗が決まった操作のあとに 1 回だけ</summary>
        MatchEnd,
    }
}
