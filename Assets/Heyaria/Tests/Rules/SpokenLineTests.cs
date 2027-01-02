using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>セリフを話し手ごとに分けることと、場面で言うひと言のデータを確かめる。</summary>
    public class SpokenLineTests
    {
        // 場面では 2 秒半ほどで次の言葉に変わるので、長い文は読み終わらない
        private const int MostLetters = 25;
        private static readonly Regex Speech = new Regex("\"(?:say|greeting|greetingForAll|happyGreeting|closing|invite|unmet)\": \"([^\"]+)\"");

        [TestCase("カホ「おはよう。」リク「おやすみ。」", "カホ:おはよう。|リク:おやすみ。")]
        [TestCase("カホ「おはよう。」", "カホ:おはよう。")]
        [TestCase("わあ、いい部屋。", ":わあ、いい部屋。")]
        [TestCase("本屋「ゲン」の看板が似合う。", ":本屋「ゲン」の看板が似合う。")]
        [TestCase("カホ「」", ":カホ「」")]
        [TestCase("", ":")]
        public void 会話の形だけを話し手ごとに分ける(string speech, string expected)
        {
            Assert.That(string.Join("|", SpokenLine.Split(speech).Select(line => $"{line.Who}:{line.Words}")), Is.EqualTo(expected));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 二人の依頼は言葉のすべてが話し手ごとに分かれる(string id)
        {
            var request = Load(id);
            var names = request.Residents.Count == 0 ? new string[] { null } : request.Residents.Select(resident => resident.Name).ToArray();
            // 過ごすときのひと言とお礼は、1 人が言うので名前を書かない
            var speech = ReadRequest(id).Split('\n').Where(line => !line.Contains("\"do\"") && !line.Contains("\"gift\""))
                .SelectMany(line => Speech.Matches(line).Cast<Match>())
                .Select(match => match.Groups[1].Value)
                .ToList();

            Assert.That(speech, Has.Count.GreaterThan(10));
            Assert.That(speech.SelectMany(SpokenLine.Split).Select(line => line.Who).Distinct(), Is.SubsetOf(names));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 場面で言う言葉は短く読み終わる(string id)
        {
            var request = Load(id);
            var words = SpokenLine.Split(request.Greeting).Select(line => line.Words).Concat(request.Stays.Select(stay => stay.Say)).ToList();

            Assert.That(words, Is.Unique);
            Assert.That(words.Where(text => text.Length > MostLetters), Is.Empty);
        }
    }
}
