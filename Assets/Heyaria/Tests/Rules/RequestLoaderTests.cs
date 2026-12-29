using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class RequestLoaderTests
    {
        private const string Json = @"{
            ""id"": ""test"", ""name"": ""テストさん"", ""title"": ""試す部屋"", ""letter"": ""よろしく"",
            ""wishes"": [
                { ""id"": ""near"", ""text"": ""箱が窓のそば"", ""hint"": ""近づける"", ""required"": true,
                  ""conditions"": [{ ""kind"": ""near"", ""what"": ""box"", ""to"": ""window"", ""within"": 1 }],
                  ""thanks"": [
                    { ""when"": [{ ""kind"": ""near"", ""what"": ""box"", ""to"": ""window:window"", ""within"": 0 }], ""say"": ""すぐとなり"" },
                    { ""say"": ""近い"" }] },
                { ""id"": ""open"", ""text"": ""空き"", ""hint"": ""片付ける"",
                  ""conditions"": [{ ""kind"": ""open"", ""width"": 4, ""depth"": 5 }],
                  ""thanks"": [{ ""say"": ""広い"" }] }
            ],
            ""greeting"": ""どうも"", ""greetingForAll"": ""ぜんぶ"",
            ""remarks"": [
                { ""when"": [{ ""kind"": ""sees"", ""from"": ""entrance"", ""to"": ""box"" }], ""say"": ""箱が見える"" },
                { ""when"": [{ ""kind"": ""far"", ""what"": ""box"", ""from"": ""entrance"", ""atLeast"": 2 }], ""say"": ""箱が遠い"" },
                { ""when"": [{ ""kind"": ""hidden"", ""from"": ""box"", ""to"": ""entrance"" }], ""say"": ""入口に背を向けている"" }],
            ""closing"": ""では"" }";

        private const string GiftJson = "\"gift\": { \"furniture\": \"plant\", \"say\": \"どうぞ\" }, ";

        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 3);

        // 窓は右下の (5, 5)
        private static readonly Room Room = Walled(5, 5);
        private static readonly FurnitureCatalog Catalog = new FurnitureCatalog(new[] { Box, Sofa, Plant });

        [Test]
        public void お礼と開く条件を読めて書かなければ無い()
        {
            var plain = RequestLoader.Load(Json, Room, Catalog);
            Assert.That(plain.Gift, Is.Null);
            Assert.That(plain.OpensAfter, Is.Empty);

            var request = RequestLoader.Load(WithExtra(GiftJson + "\"opensAfter\": [\"haru\", \"mio\"], "), Room, Catalog);

            Assert.That(request.Gift.Furniture, Is.SameAs(Plant));
            Assert.That(request.Gift.Words, Is.EqualTo("どうぞ"));
            Assert.That(request.OpensAfter, Is.EqualTo(new[] { "haru", "mio" }));
        }

        [TestCase("\"furniture\": \"plant\"", "\"furniture\": \"piano\"", "piano")]
        [TestCase("\"furniture\": \"plant\"", "\"furniture\": \"box\"", "limit")]
        [TestCase("\"say\"", "\"says\"", "says")]
        public void お礼の書き間違いは場所が分かる(string before, string after, string expected)
        {
            Assert.That(GiftJson, Does.Contain(before));

            var error = Assert.Throws<RoomDataException>(() => RequestLoader.Load(WithExtra(GiftJson.Replace(before, after)), Room, Catalog));

            Assert.That(error.Message, Does.Contain("gift").And.Contain(expected));
        }

        [Test]
        public void 名前と手紙と希望を読める()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);

            Assert.That(new[] { request.Id, request.Name, request.Title, request.Letter }, Is.EqualTo(new[] { "test", "テストさん", "試す部屋", "よろしく" }));
            Assert.That(request.Wishes.Select(wish => wish.Text), Is.EqualTo(new[] { "箱が窓のそば", "空き" }));
            Assert.That(request.Wishes.Select(wish => wish.Hint), Is.EqualTo(new[] { "近づける", "片付ける" }));
            Assert.That(request.Wishes.Select(wish => wish.IsRequired), Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void かなえた希望と置き方でセリフが変わり気づいたことは2つまで言う()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);

            Assert.That(request.SpeechFor(Layout(Room, Place("a", Box, 5, 4))), Is.EqualTo(new[] { "ぜんぶ", "すぐとなり", "広い", "箱が見える", "箱が遠い", "では" }));
            Assert.That(request.SpeechFor(Layout(Room, Place("a", Box, 3, 3))), Is.EqualTo(new[] { "どうも", "近い", "箱が見える", "入口に背を向けている", "では" }));
        }

        [Test]
        public void 必須がかなって赤い所が無ければ引き渡せる()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);

            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 2, 2))), Is.EqualTo(HandOverState.WishesLeft));
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 3, 3))), Is.EqualTo(HandOverState.Ready), "必須でない希望は残っていてよい");
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 4, 4), Place("b", Sofa, 3, 4))), Is.EqualTo(HandOverState.RoomInTrouble), "重なり");
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 5, 5))), Is.EqualTo(HandOverState.RoomInTrouble), "窓の前へ行けない");
        }

        [TestCase("\"id\": \"test\"", "\"id\": \"../test\"", "id")]
        [TestCase("\"kind\": \"open\"", "\"kind\": \"wide\"", "kind")]
        [TestCase("\"what\": \"box\", \"to\": \"window\"", "\"what\": \"desk\", \"to\": \"window\"", "desk")]
        [TestCase("window:window", "window:door", "window:door")]
        [TestCase("\"within\": 1", "\"within\": -1", "within")]
        [TestCase("\"atLeast\": 2", "\"atLeast\": 0", "atLeast")]
        [TestCase("\"width\": 4", "\"width\": 101", "width")]
        [TestCase("\"hint\": \"近づける\",", "", "hint")]
        [TestCase("\"required\": true", "\"required\": false", "required")]
        [TestCase("\"id\": \"open\"", "\"id\": \"near\"", "wishes[1].id")]
        [TestCase("[{ \"kind\": \"open\", \"width\": 4, \"depth\": 5 }]", "[]", "conditions")]
        [TestCase("{ \"say\": \"広い\" }", "", "thanks")]
        [TestCase("\"closing\"", "\"colsing\"", "colsing")]
        public void 依頼の書き間違いは場所が分かる(string before, string after, string expected)
        {
            Assert.That(Json, Does.Contain(before));

            var error = Assert.Throws<RoomDataException>(() => RequestLoader.Load(Json.Replace(before, after), Room, Catalog));

            Assert.That(error.Message, Does.Contain(expected));
        }

        private static string WithExtra(string fields) => Json.Replace("\"greeting\": ", fields + "\"greeting\": ");
    }
}
