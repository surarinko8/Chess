namespace Chess.Core.Timings
{
    /// <summary>
    /// タイミング (<see cref="EffectTiming"/>) に働く処理の基底 (docs/decisions/0025)
    /// しばらく続く効果・罠・建造物の値はプレイヤーの状態の欄に持ち (docs/decisions/0024)、その欄を読んで効果を実際に働かせる処理を、これを継承したクラスに書く
    /// 処理は試合を作るときに決まった一覧に並べ、タイミングが来ると一覧の順に呼ぶ カードが自分を登録するのではない
    /// <para>
    /// 量を変えるタイミング (移動開始時・ドロー時・カード使用時・ダメージを与える/受けるとき) では、渡されたものの量を書き換える
    /// 一覧の前の処理が変えた値が次の処理に渡り、全部終わってから試合が 0 で切る
    /// 移動開始時・ドロー時・カード使用時は問い合わせや失敗する操作からも呼ぶので、状態を変えず、量を変えるか断るだけにする
    /// </para>
    /// 使うタイミングのメソッドだけを上書きする 既定ではどのタイミングでも何もしない
    /// </summary>
    public abstract class TimingRule
    {
        /// <summary>継承したクラスから作る</summary>
        protected TimingRule()
        {
        }

        /// <summary>試合開始時に呼ばれる</summary>
        /// <param name="args">先攻と後攻のプレイヤー</param>
        public virtual void OnMatchStart(MatchTimingArgs args)
        {
        }

        /// <summary>ターン開始時に呼ばれる コストの補充のあと</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public virtual void OnTurnStart(TurnTimingArgs args)
        {
        }

        /// <summary>移動開始時に呼ばれる 移動のコストを払う前 状態は変えない</summary>
        /// <param name="args">移動 コストを書き換えたり断ったりできる</param>
        public virtual void OnMoveStart(MoveStartArgs args)
        {
        }

        /// <summary>移動中に、入ったマスごとに呼ばれる</summary>
        /// <param name="args">入ったマス</param>
        public virtual void OnMoving(MovingArgs args)
        {
        }

        /// <summary>移動終了時に呼ばれる</summary>
        /// <param name="args">止まったマスと払ったコスト</param>
        public virtual void OnMoveEnd(MoveEndArgs args)
        {
        }

        /// <summary>ドロー時に、1 枚引く前に呼ばれる 状態は変えない</summary>
        /// <param name="args">ドロー 通常のドローならコストを書き換えられる</param>
        public virtual void OnDraw(DrawArgs args)
        {
        }

        /// <summary>カード使用時に呼ばれる カードのコストを払う前 状態は変えない</summary>
        /// <param name="args">使うカード コストを書き換えたり断ったりできる</param>
        public virtual void OnCardUse(CardUseArgs args)
        {
        }

        /// <summary>カード効果適用終了時に呼ばれる</summary>
        /// <param name="args">使ったカード</param>
        public virtual void OnCardEffectEnd(CardEffectEndArgs args)
        {
        }

        /// <summary>ダメージを与えるときに呼ばれる 体力を減らす前</summary>
        /// <param name="args">ダメージ 量を書き換えられる</param>
        public virtual void OnDealDamage(DamageArgs args)
        {
        }

        /// <summary>ダメージを受けるときに呼ばれる 与えるときの処理のあと、体力を減らす前</summary>
        /// <param name="args">ダメージ 量を書き換えられる</param>
        public virtual void OnTakeDamage(DamageArgs args)
        {
        }

        /// <summary>回復したときに呼ばれる 体力が実際に増えたときだけ</summary>
        /// <param name="args">回復した駒と増えた量</param>
        public virtual void OnHealed(HealedArgs args)
        {
        }

        /// <summary>ターン終了時に呼ばれる</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public virtual void OnTurnEnd(TurnTimingArgs args)
        {
        }

        /// <summary>試合終了時に呼ばれる</summary>
        /// <param name="args">決まった勝敗</param>
        public virtual void OnMatchEnd(MatchEndArgs args)
        {
        }
    }
}
