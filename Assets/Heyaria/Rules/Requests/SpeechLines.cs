using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>置き方によって変わるセリフの候補。</summary>
    public sealed class SpeechLines
    {
        private readonly IReadOnlyList<Line> lines;

        /// <param name="lines">先に書いたものを優先する。条件が空なら、いつでも合う。</param>
        public SpeechLines(IEnumerable<(IReadOnlyList<Condition> When, string Say)> lines)
        {
            this.lines = lines.Select(line => new Line(line.When, line.Say)).ToList();
        }

        /// <summary>どんな置き方でも、合うセリフがあるか。</summary>
        internal bool IsAlwaysFound => lines.Count > 0 && lines[lines.Count - 1].When.Count == 0;

        /// <summary>置き方に合うセリフを、書いた順に返す。</summary>
        internal IEnumerable<string> Matching(RoomLayout layout)
        {
            return lines.Where(line => line.When.All(condition => condition.IsMet(layout))).Select(line => line.Say);
        }

        private sealed class Line
        {
            public Line(IReadOnlyList<Condition> when, string say)
            {
                When = when;
                Say = say;
            }

            public IReadOnlyList<Condition> When { get; }

            public string Say { get; }
        }
    }
}
