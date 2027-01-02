using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>場面の中で、いつ、だれが、何を言うか。言葉が重ならないように、前の言葉を読む時間を空ける。</summary>
    internal sealed class SceneWords
    {
        public const float LongestSeconds = 3.2f;
        public const float ShortestSeconds = 2.4f;

        private readonly IReadOnlyList<(float Start, SpokenLine Line)> words;

        /// <param name="wanted">言い始めたい時刻と言葉。言う順。</param>
        public SceneWords(IEnumerable<(float Start, SpokenLine Line)> wanted)
        {
            var planned = new List<(float Start, SpokenLine Line)>();
            foreach (var (start, line) in wanted)
            {
                var free = planned.Count == 0 ? 0f : planned.Last().Start + ShortestSeconds;
                planned.Add((Mathf.Max(start, free), line));
            }

            words = planned;
        }

        /// <summary>最後の言葉を言い始める時刻。何も言わなければ 0。</summary>
        public float LastStart => words.Count == 0 ? 0f : words.Last().Start;

        /// <summary>最後に話す人。1 人で暮らす依頼か、何も言わなければ null。</summary>
        public string LastSpeaker => words.Count == 0 ? null : words.Last().Line.Who;

        /// <summary>言い終わる時刻。</summary>
        public float End => words.Count == 0 ? 0f : LastStart + LongestSeconds;

        /// <summary>その時刻の言葉。だれも話していなければ null。</summary>
        public SpokenLine At(float time)
        {
            var (start, line) = words.LastOrDefault(word => word.Start <= time);
            return line != null && time < start + LongestSeconds ? line : null;
        }
    }
}
