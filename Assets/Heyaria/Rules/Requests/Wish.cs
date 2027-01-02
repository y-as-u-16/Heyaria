using System;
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
        /// <param name="conditions">すべて満たすとかなう条件。2 つ以上なら、同じ家具についての条件にする。</param>
        /// <param name="thanks">かなえて引き渡したときのセリフ。置き方に合う、最初の 1 つ（「おまかせ」は 2 つまで）を使う。</param>
        /// <param name="from">だれの希望か。1 人で暮らすか、みんなの希望なら null。</param>
        /// <param name="mood">「おまかせ」の希望なら、添える言葉。ふつうの希望なら null。</param>
        public Wish(string id, string text, string hint, bool isRequired, IEnumerable<Condition> conditions, SpeechLines thanks, string from = null, Mood mood = null)
        {
            Id = id;
            Text = text;
            Hint = hint;
            IsRequired = isRequired;
            From = from;
            Mood = mood;
            this.conditions = conditions.ToList();
            if (this.conditions.Count == 0) throw new RoomDataException($"希望 \"{id}\" の conditions を 1 つ以上書いてください", "conditions");
            if (isRequired && mood != null) throw new RoomDataException($"「おまかせ」の希望 \"{id}\" は、必ずかなえる希望にできません", "required");
            if (!thanks.IsAlwaysFound) throw new RoomDataException($"希望 \"{id}\" の thanks の最後に、when の無いセリフを書いてください", "thanks");
            Thanks = thanks;
        }

        public string Id { get; }

        public string Text { get; }

        public string Hint { get; }

        public bool IsRequired { get; }

        /// <summary>希望した人の名前。1 人で暮らすか、みんなの希望なら null。</summary>
        public string From { get; }

        /// <summary>「おまかせ」の希望に添える言葉。ふつうの希望なら null。</summary>
        public Mood Mood { get; }

        internal SpeechLines Thanks { get; }

        public bool IsGranted(RoomLayout layout) => conditions.All(condition => condition.IsMet(layout));

        /// <summary>すべての条件に合う床。無ければ、まだ満たしていない条件の床。</summary>
        public HintMarks MarksIn(RoomLayout layout)
        {
            var marks = conditions.Select(condition => condition.MarksIn(layout)).ToList();
            if (marks.Count == 1) return marks[0];

            var shared = marks.Skip(1).Aggregate<HintMarks, IEnumerable<GridPoint>>(marks[0].Cells, (cells, mark) => cells.Intersect(mark.Cells)).ToList();
            if (marks.All(mark => !mark.IsToAvoid) && shared.Count > 0) return new HintMarks(shared);

            return marks[Math.Max(0, conditions.ToList().FindIndex(condition => !condition.IsMet(layout)))];
        }
    }
}
