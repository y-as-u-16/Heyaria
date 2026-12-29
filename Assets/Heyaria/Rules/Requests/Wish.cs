using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>住む人の希望 1 つ。</summary>
    public sealed class Wish
    {
        private readonly IReadOnlyList<Condition> conditions;

        /// <param name="id">依頼の中で重ならない ID。</param>
        /// <param name="text">一覧に出す文。</param>
        /// <param name="hint">どうすればかなうか。</param>
        /// <param name="isRequired">かなわないと引き渡せないか。</param>
        /// <param name="conditions">すべて満たすとかなう条件。</param>
        /// <param name="thanks">かなえて引き渡したときのセリフ。置き方に合う、最初の 1 つを使う。</param>
        public Wish(string id, string text, string hint, bool isRequired, IEnumerable<Condition> conditions, SpeechLines thanks)
        {
            Id = id;
            Text = text;
            Hint = hint;
            IsRequired = isRequired;
            this.conditions = conditions.ToList();
            if (this.conditions.Count == 0) throw new RoomDataException($"希望 \"{id}\" の conditions を 1 つ以上書いてください", "conditions");
            if (!thanks.IsAlwaysFound) throw new RoomDataException($"希望 \"{id}\" の thanks の最後に、when の無いセリフを書いてください", "thanks");
            Thanks = thanks;
        }

        public string Id { get; }

        public string Text { get; }

        public string Hint { get; }

        public bool IsRequired { get; }

        internal SpeechLines Thanks { get; }

        public bool IsGranted(RoomLayout layout) => conditions.All(condition => condition.IsMet(layout));

        /// <summary>まだ満たしていない条件の目印。すべて満たしていれば、最後の条件の目印。</summary>
        public HintMarks MarksIn(RoomLayout layout)
        {
            return (conditions.FirstOrDefault(condition => !condition.IsMet(layout)) ?? conditions[conditions.Count - 1]).MarksIn(layout);
        }
    }
}
