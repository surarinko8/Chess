namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「盤にある罠をすべて、自分から見えるようにする (相手の見えない罠も)」(角灯、#134、docs/decisions/0033)
    /// 見えるようになるのは使ったときに盤にある罠だけで、その罠が盤から消えるまで見える あとから置かれた罠は見えない
    /// 罠がなくても実行できる (効果が何も起きないとわかっているカードも使える、docs/decisions/0024)
    /// </summary>
    public sealed class RevealTrapsEffect : CardEffect
    {
        /// <summary>今盤にある相手の罠を、使った人から見えるようにする</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="System.InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            context.RequirePlacements().RevealTo(RequirePlayer(context).Side);
        }
    }
}
