using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>置いた数・雰囲気・いずれかの条件と、「おまかせ」の希望の読み方を確かめる。</summary>
    public class DecorConditionTests
    {
        private const string TwoOfThree = "{ 'kind': 'any', 'atLeast': 2, 'of': [{ 'kind': 'has', 'what': 'plant', 'count': 2 }, { 'kind': 'has', 'what': 'lamp' }, { 'kind': 'style', 'style': 'hotel' }] }";

        private static ResidentRequest Read(string condition, string wishExtra = "", string extra = "")
        {
            var json = "{ 'id': 'test', 'name': 'テスト', 'title': '題', 'letter': '手紙', 'greeting': 'やあ', 'greetingForAll': 'ぜんぶ', 'closing': 'では'" + extra
                + ", 'wishes': [{ 'id': 'must', 'text': '要る', 'hint': 'ヒント', 'required': true, 'conditions': [{ 'kind': 'has', 'what': 'bed' }], 'thanks': [{ 'say': '寝られる' }] }"
                + ", { 'id': 'mood', 'text': 'おまかせ', 'hint': 'ヒント', 'conditions': [" + condition + "]" + wishExtra
                + ", 'thanks': [{ 'when': [{ 'kind': 'has', 'what': 'plant' }], 'say': '植物' }, { 'when': [{ 'kind': 'has', 'what': 'lamp' }], 'say': 'ランプ' }, { 'say': 'いい' }] }] }";
            return RequestLoader.Load(json.Replace('\'', '"'), Initial.Room, Catalog);
        }

        private const string WithMood = ", 'mood': { 'invite': 'もう少し', 'unmet': 'これから' }";

        private static RoomStyle Hotel => Styles.Single(style => style.Id == "hotel");

        [TestCase("plant", ExpectedResult = false)]
        [TestCase("plant,plant", ExpectedResult = false)]
        [TestCase("plant,lamp", ExpectedResult = false)]
        [TestCase("plant,plant,lamp", ExpectedResult = true)]
        public bool 選べる条件を決めた数だけ満たすとかなう(string kinds)
        {
            return Read(TwoOfThree).Wishes[1].IsGranted(WithAccessories(Initial, NearCenter, kinds.Split(',')));
        }

        [Test]
        public void 雰囲気も選べる条件に数える()
        {
            var layout = WithAccessories(Initial, NearCenter, "lamp");

            Assert.That(Read(TwoOfThree).Wishes[1].IsGranted(layout), Is.False);
            Assert.That(Read(TwoOfThree).Wishes[1].IsGranted(layout.WithStyle(Hotel)), Is.True);
            Assert.That(Read(TwoOfThree).Wishes[1].IsGranted(layout.WithStyle(Styles[0])), Is.False);
        }

        [Test]
        public void どこに置いてもよいので床に目印を付けない()
        {
            Assert.That(Read(TwoOfThree).Wishes[1].MarksIn(Initial).Cells, Is.Empty);
            Assert.That(Read("{ 'kind': 'has', 'what': 'lamp' }").Wishes[1].MarksIn(Initial).Cells, Is.Empty);
            Assert.That(Read("{ 'kind': 'style', 'style': 'hotel' }").Wishes[1].MarksIn(Initial).Cells, Is.Empty);
        }

        [Test]
        public void おまかせがかなうとお礼を2つ言いかなわなければこれからの話をする()
        {
            var request = Read(TwoOfThree, WithMood);
            var decorated = WithAccessories(Initial, NearCenter, "plant", "plant", "lamp");

            Assert.That(request.Mood, Is.SameAs(request.Wishes[1]));
            Assert.That(request.SpeechFor(decorated), Is.EqualTo(new[] { "ぜんぶ", "寝られる", "植物", "ランプ", "では" }));
            Assert.That(request.SpeechFor(Initial), Is.EqualTo(new[] { "やあ", "寝られる", "これから", "では" }));
        }

        [Test]
        public void おまかせの無い依頼も読める()
        {
            var request = Read(TwoOfThree);

            Assert.That(request.Mood, Is.Null);
            Assert.That(request.StyleId, Is.Null);
            Assert.That(request.SpeechFor(Initial), Is.EqualTo(new[] { "やあ", "寝られる", "では" }));
        }

        [Test]
        public void 始まりの雰囲気を読む() => Assert.That(Read(TwoOfThree, "", ", 'style': 'hotel'").StyleId, Is.EqualTo("hotel"));

        [Test]
        public void おまかせは一つまで()
        {
            const string Lamp = "{ 'kind': 'has', 'what': 'lamp' }";

            Assert.That(() => Read(Lamp + "], 'thanks': [{ 'say': 'いい' }]" + WithMood + " }, { 'id': 'again', 'text': 'また', 'hint': 'ヒント', 'conditions': [" + Lamp, WithMood), Throws.TypeOf<RoomDataException>().With.Message.Contains("おまかせ"));
        }

        [TestCase("{ 'kind': 'any', 'atLeast': 1, 'of': [{ 'kind': 'has', 'what': 'lamp' }] }", "", "", "atLeast", TestName = "選べない条件")]
        [TestCase("{ 'kind': 'any', 'atLeast': 0, 'of': [{ 'kind': 'has', 'what': 'lamp' }, { 'kind': 'has', 'what': 'rug' }] }", "", "", "atLeast", TestName = "0個でよい条件")]
        [TestCase("{ 'kind': 'has', 'what': 'ghost' }", "", "", "ghost", TestName = "知らない家具")]
        [TestCase("{ 'kind': 'has', 'what': 'lamp' }", ", 'required': true, 'mood': { 'invite': 'a', 'unmet': 'b' }", "", "おまかせ", TestName = "必ずのおまかせ")]
        [TestCase("{ 'kind': 'has', 'what': 'lamp' }", ", 'mood': { 'invite': 'a' }", "", "unmet", TestName = "言葉が足りないおまかせ")]
        [TestCase("{ 'kind': 'has', 'what': 'lamp' }", "", ", 'style': 'hotel', 'opensAfter': ['before'], 'continues': { 'request': 'before', 'memories': [] }", "style", TestName = "つづきの依頼の雰囲気")]
        public void おかしな書き方は理由を付けて断る(string condition, string wishExtra, string extra, string reason)
        {
            Assert.That(() => Read(condition, wishExtra, extra), Throws.TypeOf<RoomDataException>().With.Message.Contains(reason));
        }
    }
}
