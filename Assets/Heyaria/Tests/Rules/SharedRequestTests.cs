using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>2 人で暮らす依頼と、依頼ごとの間取り。</summary>
    public class SharedRequestTests
    {
        private const string Json = @"{
            ""id"": ""pair"", ""name"": ""アとイ"", ""title"": ""ふたりの部屋"", ""letter"": ""よろしく"", ""room"": ""second"",
            ""residents"": [{ ""name"": ""ア"", ""happyGreeting"": ""アだけ"" }, { ""name"": ""イ"", ""happyGreeting"": ""イだけ"" }],
            ""wishes"": [
                { ""id"": ""near"", ""from"": ""ア"", ""text"": ""箱が入口のそば"", ""hint"": ""近づける"", ""required"": true,
                  ""conditions"": [{ ""kind"": ""near"", ""what"": ""box"", ""to"": ""entrance"", ""within"": 2 }], ""thanks"": [{ ""say"": ""近い"" }] },
                { ""id"": ""far"", ""from"": ""イ"", ""text"": ""箱が入口から遠い"", ""hint"": ""離す"",
                  ""conditions"": [{ ""kind"": ""far"", ""what"": ""box"", ""from"": ""entrance"", ""atLeast"": 2 }], ""thanks"": [{ ""say"": ""遠い"" }] },
                { ""id"": ""open"", ""text"": ""空き"", ""hint"": ""片付ける"",
                  ""conditions"": [{ ""kind"": ""open"", ""width"": 2, ""depth"": 2 }], ""thanks"": [{ ""say"": ""広い"" }] }
            ],
            ""greeting"": ""どうも"", ""greetingForAll"": ""ぜんぶ"", ""remarks"": [], ""closing"": ""では"" }";

        private static readonly Room First = Walled(5, 5);
        private static readonly Room Second = new Room("second", "2 つ目", First.Map, First.PassageWidth, First.Entrance, First.Goals);
        private static readonly FurnitureCatalog Catalog = new FurnitureCatalog(new[] { Box, Sofa });

        private static ResidentRequest Load(string json) => RequestLoader.Load(json, new[] { First, Second }, Catalog);

        [Test]
        public void 依頼ごとに間取りを選べて書かなければ先頭になる()
        {
            Assert.That(Load(Json).Room, Is.SameAs(Second));
            Assert.That(Load(Json.Replace(@"""room"": ""second"",", "")).Room, Is.SameAs(First));

            var error = Assert.Throws<RoomDataException>(() => Load(Json.Replace("second", "third")));
            Assert.That(error.Message, Does.Contain("third").And.Contain("room"));
        }

        [Test]
        public void どちらの希望かが分かる()
        {
            var request = Load(Json);

            Assert.That(request.Residents.Select(resident => resident.Name), Is.EqualTo(new[] { "ア", "イ" }));
            Assert.That(request.Wishes.Select(request.OwnerOf), Is.EqualTo(new[] { "ア", "イ", "ふたり" }));
            Assert.That(request.TextOf(request.Wishes[0]), Is.EqualTo("ア: 箱が入口のそば"));
        }

        [Test]
        public void 一人で暮らす依頼には希望の持ち主を付けない()
        {
            var request = RequestSamples.Load("haru");

            Assert.That(request.Residents, Is.Empty);
            Assert.That(request.Wishes.Select(request.OwnerOf), Is.All.Null);
            Assert.That(request.TextOf(request.Wishes[0]), Is.EqualTo(request.Wishes[0].Text));
        }

        [TestCase(4, 4, "ぜんぶ")]
        [TestCase(2, 2, "アだけ")]
        [TestCase(5, 5, "イだけ")]
        public void 片方の希望だけがかなうとその人のセリフで始まる(int x, int y, string expected)
        {
            var layout = Layout(Second, Place("a", Box, x, y));
            Assert.That(Load(Json).SpeechFor(layout).First(), Is.EqualTo(expected));
        }

        [Test]
        public void どちらもうれしくなければいつもの挨拶で始まる()
        {
            Assert.That(Load(Json).SpeechFor(Layout(Second)).First(), Is.EqualTo("どうも"));
        }

        [Test]
        public void 二人ともうれしくてもふたりの希望が残ればいつもの挨拶で始まる()
        {
            var request = Load(Json);
            var crowded = Layout(Second, Place("a", Box, 4, 4), Place("b", Sofa, 1, 2), Place("c", Sofa, 1, 4), Place("d", Sofa, 4, 1, Rotation.Deg90));

            Assert.That(request.GrantedIn(crowded).Select(wish => wish.Id), Is.EqualTo(new[] { "near", "far" }));
            Assert.That(request.SpeechFor(crowded).First(), Is.EqualTo("どうも"));
        }

        [TestCase(@"""from"": ""ア""", @"""from"": ""ウ""", "ウ")]
        [TestCase(@"""from"": ""イ""", @"""from"": ""ア""", "イ")]
        [TestCase(@"{ ""name"": ""ア"", ""happyGreeting"": ""アだけ"" }, ", "", "2 人")]
        [TestCase(@"{ ""name"": ""イ""", @"{ ""name"": ""ア""", "重複")]
        [TestCase("happyGreeting", "happy", "happy")]
        public void 住む人の書き間違いは場所が分かる(string before, string after, string expected)
        {
            Assert.That(Json, Does.Contain(before));

            var error = Assert.Throws<RoomDataException>(() => Load(Json.Replace(before, after)));

            Assert.That(error.Message, Does.Contain(expected));
        }
    }
}
