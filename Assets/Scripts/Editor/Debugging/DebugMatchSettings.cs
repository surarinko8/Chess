using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using UnityEditor;
using UnityEngine;

namespace Chess.Editor.Debugging
{
    /// <summary>デバッグの設定で指定するカードの並びの種類</summary>
    internal enum DebugCardListKind
    {
        /// <summary>最初の手札に入れるカード</summary>
        Hand,

        /// <summary>シャッフルの直後の山札の上に置くカード (先頭が一番上 初期手札を補う分にも先頭から使われる)</summary>
        DeckTop,
    }

    /// <summary>
    /// デバッグのウィンドウ (#146) で指定する、試合の始めの手札と山札の上の並び 1P・2P それぞれにカードの ID の並びを持つ
    /// アセットのファイル (UserSettings/ChessDebugMatchSettings.asset) に保存し、エディタを閉じても次の Play でも使う (ユーザーの判断、docs/decisions/0039)
    /// UserSettings はリポジトリに入れないフォルダ (.gitignore) なので、各自の指定がコミットに混ざらない
    /// Editor の asmdef にあるので、ビルドには入らない
    /// </summary>
    [FilePath("UserSettings/ChessDebugMatchSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class DebugMatchSettings : ScriptableSingleton<DebugMatchSettings>
    {
        /// <summary>1P の最初の手札のカードの ID</summary>
        [SerializeField]
        private List<string> player1Hand = new List<string>();

        /// <summary>1P の山札の上のカードの ID (先頭が一番上)</summary>
        [SerializeField]
        private List<string> player1DeckTop = new List<string>();

        /// <summary>2P の最初の手札のカードの ID</summary>
        [SerializeField]
        private List<string> player2Hand = new List<string>();

        /// <summary>2P の山札の上のカードの ID (先頭が一番上)</summary>
        [SerializeField]
        private List<string> player2DeckTop = new List<string>();

        /// <summary>最初の手札に指定できる枚数 手札の上限 (GameConfig.HandLimit) まで</summary>
        public static int HandCapacity => GameConfig.Standard.HandLimit;

        /// <summary>何も指定していないか</summary>
        public bool IsEmpty => player1Hand.Count == 0 && player1DeckTop.Count == 0 && player2Hand.Count == 0 && player2DeckTop.Count == 0;

        /// <summary>指定したカードの ID の並びを返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <returns>ID の並び 書き換えは <see cref="Add"/> などを通す</returns>
        public IReadOnlyList<string> Get(PlayerSide side, DebugCardListKind kind)
        {
            return List(side, kind);
        }

        /// <summary>並びの最後にカードを足して保存する 手札は上限の枚数まで</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <param name="id">カードの ID</param>
        public void Add(PlayerSide side, DebugCardListKind kind, string id)
        {
            List<string> list = List(side, kind);
            if (kind == DebugCardListKind.Hand && list.Count >= HandCapacity) return;
            list.Add(id);
            Save(true);
        }

        /// <summary>並びの 1 枚を別のカードに替えて保存する</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <param name="index">替える位置</param>
        /// <param name="id">新しいカードの ID</param>
        public void Set(PlayerSide side, DebugCardListKind kind, int index, string id)
        {
            List<string> list = List(side, kind);
            if (index < 0 || index >= list.Count) return;
            list[index] = id;
            Save(true);
        }

        /// <summary>並びの 1 枚を取り除いて保存する</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <param name="index">取り除く位置</param>
        public void RemoveAt(PlayerSide side, DebugCardListKind kind, int index)
        {
            List<string> list = List(side, kind);
            if (index < 0 || index >= list.Count) return;
            list.RemoveAt(index);
            Save(true);
        }

        /// <summary>すべての指定を消して保存する (通常の試合と同じに戻す)</summary>
        public void ClearAll()
        {
            player1Hand.Clear();
            player1DeckTop.Clear();
            player2Hand.Clear();
            player2DeckTop.Clear();
            Save(true);
        }

        /// <summary>
        /// 指定を試合の始めの手札と山札の上の並びにする 何も指定していなければ null (通常どおりに始める)
        /// カタログにない ID (カードの削除や名前の変更で残ったもの) は飛ばし、警告を出す
        /// </summary>
        /// <returns>試合の始めの指定 なければ null</returns>
        public MatchOpening<Card> CreateOpening()
        {
            if (IsEmpty) return null;
            return new MatchOpening<Card>(
                ToCards(player1Hand, HandCapacity), ToCards(player1DeckTop, int.MaxValue),
                ToCards(player2Hand, HandCapacity), ToCards(player2DeckTop, int.MaxValue));
        }

        /// <summary>ID の並びをカードの並びにする カタログにない ID は飛ばす</summary>
        /// <param name="ids">ID の並び</param>
        /// <param name="limit">多くともこの枚数まで (設定のファイルを手で書き換えて手札の上限を超えたときに、試合を始められなくならないよう切る)</param>
        /// <returns>カードの並び</returns>
        private static List<Card> ToCards(List<string> ids, int limit)
        {
            var cards = new List<Card>(ids.Count);
            foreach (string id in ids)
            {
                if (cards.Count >= limit) break;
                if (CardCatalog.TryGet(id, out Card card)) cards.Add(card);
                else Debug.LogWarning($"デバッグの設定にカタログにないカードの ID があるため飛ばしました: {id}");
            }
            return cards;
        }

        /// <summary>プレイヤーと種類に合う並びを返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <returns>並び (書き換えられる)</returns>
        private List<string> List(PlayerSide side, DebugCardListKind kind)
        {
            if (side == PlayerSide.Player1) return kind == DebugCardListKind.Hand ? player1Hand : player1DeckTop;
            return kind == DebugCardListKind.Hand ? player2Hand : player2DeckTop;
        }
    }
}
