using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>アプリに入っている「おまかせ」の希望が、飾るとかない、飾らなければかなわず、どちらでも引き渡せることを確かめる。</summary>
    public class MoodDataTests
    {
        private static IEnumerable<object[]> RequestsInStyles() => All.SelectMany(id => Styles.Select(style => new object[] { id, style.Id }));

        private static RoomStyle StyleOf(string id) => Styles.Single(style => style.Id == id);

        [TestCaseSource(nameof(RequestsInStyles))]
        public void 希望の家具を足して雰囲気を選んだだけではかなわない(string id, string styleId)
        {
            var request = Load(id);
            var start = request.Continues == null ? InitialOf(request) : InitialOf(Load(request.Continues.RequestId));
            var plain = WithAccessories(start, NearCenter, NeededFor(request).Where(kind => kind != "plant").ToArray()).WithStyle(StyleOf(styleId));

            Assert.That(request.GrantedIn(plain), Has.No.Member(request.Mood));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(FollowUps))]
        public void 前の部屋のおまかせがかなっていてもつづきは飾り足すまでかなわない(string id)
        {
            var request = Load(id);
            var start = FindGrantingAll(Load(request.Continues.RequestId));

            foreach (var style in Styles) Assert.That(request.GrantedIn(start.WithStyle(style)), Has.No.Member(request.Mood), style.Id);
        }

        [TestCaseSource(typeof(RequestSamples), nameof(Openings))]
        public void 始まりの雰囲気のまま小物を1つ足しただけではかなわない(string id)
        {
            var request = Load(id);
            var start = InitialOf(request).WithStyle(StyleOf(request.StyleId));

            foreach (var kind in new[] { "rug", "plant", "lamp", "cushion" })
            {
                Assert.That(request.GrantedIn(WithAccessories(start, NearCenter, kind)), Has.No.Member(request.Mood), kind);
            }
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void どの雰囲気でもちがう小物の組み合わせでかなう(string id)
        {
            var request = Load(id);
            var kinds = new[] { "rug", "plant", "lamp", "cushion" };

            foreach (var style in Styles)
            {
                // どれか 1 種類を置かないことにした 4 通りのうち、2 通り以上でかなう
                var ways = kinds.Where(left => request.GrantedIn(WithMany(InitialOf(request).WithStyle(style), kinds.Where(kind => kind != left))).Contains(request.Mood)).ToList();
                Assert.That(ways.Count, Is.GreaterThanOrEqualTo(2), style.Id);
            }
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 飾らなくても引き渡せて飾った部屋とはっきり違うことを話す(string id)
        {
            var request = Load(id);
            var decorated = FindGrantingAll(request);
            var plain = new RoomLayout(decorated.Room, decorated.Placements.Where(item => !item.Furniture.IsAccessory || NeededFor(request).Except(new[] { "plant" }).Contains(item.Furniture.Id)));

            Assert.That(request.HandOverStateOf(plain), Is.EqualTo(HandOverState.Ready));
            Assert.That(request.SpeechFor(plain), Does.Contain(request.Mood.Mood.Unmet));
            Assert.That(request.SpeechFor(decorated), Does.Not.Contain(request.Mood.Mood.Unmet));
            Assert.That(request.SpeechFor(decorated).Except(request.SpeechFor(plain)).Count(), Is.GreaterThanOrEqualTo(3), "最初のひと言と、おまかせのお礼 2 つ");
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 雰囲気を変えると話すことも変わる(string id)
        {
            var request = Load(id);
            var layout = WithAccessoriesFor(request);

            var speeches = Styles.Select(style => string.Join("\n", request.SpeechFor(layout.WithStyle(style)))).ToList();

            Assert.That(speeches.Distinct().Count(), Is.EqualTo(Styles.Count));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void おまかせの条件はかなえ方を選べる一つだけ(string id)
        {
            var mood = ReadRequest(id).Split(new[] { "mood\"," }, System.StringSplitOptions.None)[1];

            Assert.That(mood, Does.Match("^[^\\[]*\"conditions\": \\[\\{ \"kind\": \"any\", [^\\]]*\\] \\}\\],"));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 書いてある雰囲気はどれも実際にある(string id)
        {
            var known = Styles.Select(style => style.Id).ToList();
            var written = System.Text.RegularExpressions.Regex.Matches(ReadRequest(id), "\"style\"\\s*:\\s*\"([^\"]*)\"").Select(match => match.Groups[1].Value).Distinct().ToList();

            Assert.That(written, Is.Not.Empty);
            Assert.That(written, Is.SubsetOf(known));
        }

        [Test]
        public void はじめの三人のうちに北欧風でない雰囲気の部屋がある()
        {
            Assert.That(FirstLetters.Take(3).Select(id => Load(id).StyleId), Has.Some.Not.EqualTo(Styles[0].Id));
            Assert.That(Openings.Select(id => Load(id).StyleId), Is.All.Not.Null);
        }

        private static RoomLayout WithMany(RoomLayout start, IEnumerable<string> kinds)
        {
            return WithAccessories(start, NearCenter, kinds.SelectMany(kind => Enumerable.Repeat(kind, kind == "rug" ? 1 : 3)).ToArray());
        }
    }
}
