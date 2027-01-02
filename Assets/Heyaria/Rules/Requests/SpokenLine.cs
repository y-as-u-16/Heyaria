using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Heyaria.Rules
{
    /// <summary>1 人が言うひと言。</summary>
    public sealed class SpokenLine
    {
        private static readonly Regex Talk = new Regex(@"\A(?:(?<who>[^「」\s]+)「(?<words>[^「」]+)」)+\z");

        public SpokenLine(string who, string words)
        {
            Who = who;
            Words = words;
        }

        /// <summary>話す人の名前。1 人で暮らす依頼なら null。</summary>
        public string Who { get; }

        public string Words { get; }

        /// <summary>「カホ「……」リク「……」」の形の会話を、話し手ごとに分ける。この形でなければ、そのまま 1 つで返す。</summary>
        public static IReadOnlyList<SpokenLine> Split(string speech)
        {
            var match = Talk.Match(speech);
            if (!match.Success) return new[] { new SpokenLine(null, speech) };

            return match.Groups["who"].Captures.Cast<Capture>().Zip(match.Groups["words"].Captures.Cast<Capture>(), (who, words) => new SpokenLine(who.Value, words.Value)).ToList().AsReadOnly();
        }
    }
}
