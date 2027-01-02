using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>決めた種類の家具を、どこかに決めた数以上置いているか。</summary>
    public sealed class HasCondition : Condition
    {
        private readonly Furniture furniture;
        private readonly int count;

        /// <param name="furniture">要る家具。</param>
        /// <param name="count">要る数。</param>
        public HasCondition(Furniture furniture, int count)
        {
            this.furniture = furniture;
            this.count = count;
        }

        public override bool IsMet(RoomLayout layout) => ItemsOf(layout, new[] { furniture }).Count() >= count;

        public override HintMarks MarksIn(RoomLayout layout) => HintMarks.None;
    }

    /// <summary>部屋が、決めた雰囲気か。</summary>
    public sealed class StyleCondition : Condition
    {
        private readonly string styleId;

        /// <param name="styleId">雰囲気の ID。使えない雰囲気があっても依頼は読めるように、あるかどうかは確かめない。</param>
        public StyleCondition(string styleId)
        {
            this.styleId = styleId;
        }

        public override bool IsMet(RoomLayout layout) => layout.Style?.Id == styleId;

        public override HintMarks MarksIn(RoomLayout layout) => HintMarks.None;
    }

    /// <summary>いくつかの条件のうち、決めた数以上を満たしているか。どれを選んでもよい。</summary>
    public sealed class AnyCondition : Condition
    {
        private readonly IReadOnlyList<Condition> choices;
        private readonly int atLeast;

        /// <param name="choices">選べる条件。</param>
        /// <param name="atLeast">満たす数。</param>
        public AnyCondition(IEnumerable<Condition> choices, int atLeast)
        {
            this.choices = choices.ToList();
            this.atLeast = atLeast;
        }

        public override bool IsMet(RoomLayout layout) => choices.Count(choice => choice.IsMet(layout)) >= atLeast;

        /// <summary>どこを使ってもよいので、床では示さない。</summary>
        public override HintMarks MarksIn(RoomLayout layout) => HintMarks.None;
    }
}
