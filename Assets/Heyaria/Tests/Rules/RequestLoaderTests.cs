using System.Collections.Generic;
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
                { ""when"": [{ ""kind"": ""hidden"", ""from"": ""box"", ""to"": ""entrance"" }], ""say"": ""入口に背を向けている"" },
                { ""when"": [{ ""kind"": ""far"", ""what"": ""box"", ""from"": ""entrance"", ""atLeast"": 2 }], ""say"": ""4 つ目は言わない"" }],
            ""closing"": ""では"" }";

        private const string GiftJson = "\"gift\": { \"furniture\": \"plant\", \"say\": \"どうぞ\" }, ";

        private const string ContinuesJson = "\"opensAfter\": [\"haru\"], \"continues\": { \"request\": \"haru\", \"memories\": [" +
            "{ \"furniture\": \"box\", \"is\": \"kept\", \"say\": \"箱はそのまま\" }," +
            "{ \"furniture\": \"sofa\", \"is\": \"kept\", \"say\": \"ソファはそのまま\" }," +
            "{ \"furniture\": \"box\", \"is\": \"moved\", \"say\": \"箱が動いた\" }] }, ";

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
        public void かなえた希望と置き方でセリフが変わり気づいたことは3つまで言う()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);

            Assert.That(request.SpeechFor(Layout(Room, Place("a", Box, 5, 4))), Is.EqualTo(new[] { "ぜんぶ", "すぐとなり", "広い", "箱が見える", "箱が遠い", "入口に背を向けている", "では" }));
            Assert.That(request.SpeechFor(Layout(Room, Place("a", Box, 3, 3))), Is.EqualTo(new[] { "どうも", "近い", "箱が見える", "入口に背を向けている", "では" }));
        }

        [Test]
        public void つづきの依頼は前の依頼と残した所と変えた所のセリフを読める()
        {
            var request = RequestLoader.Load(WithExtra(ContinuesJson), Room, Catalog);
            var before = Layout(Room, Place("a", Box, 3, 3), Place("b", Sofa, 1, 1));

            Assert.That(RequestLoader.Load(Json, Room, Catalog).Continues, Is.Null);
            Assert.That(request.Continues.RequestId, Is.EqualTo("haru"));
            Assert.That(MemoriesOf(request, before, before), Is.EqualTo(new[] { "箱はそのまま" }), "同じ種類のセリフは 1 つだけ");
            Assert.That(MemoriesOf(request, before.Move("a", new GridPoint(3, 4)), before), Is.EqualTo(new[] { "ソファはそのまま", "箱が動いた" }));
            Assert.That(MemoriesOf(request, before.Turn("a", TurnDirection.Clockwise), before), Is.EqualTo(new[] { "箱はそのまま" }), "その場で回しただけ");
            Assert.That(MemoriesOf(request, before.Move("b", new GridPoint(1, 2)), before), Is.EqualTo(new[] { "箱はそのまま" }), "セリフの無い変え方には触れない");
        }

        [Test]
        public void 前の部屋が分からなければ変えた所にはふれない()
        {
            var request = RequestLoader.Load(WithExtra(ContinuesJson), Room, Catalog);
            var layout = Layout(Room, Place("a", Box, 3, 3));

            Assert.That(request.SpeechFor(layout), Is.EqualTo(RequestLoader.Load(Json, Room, Catalog).SpeechFor(layout)));
        }

        [TestCase("\"request\": \"haru\"", "\"request\": \"test\"", "request")]
        [TestCase("\"request\": \"haru\"", "\"request\": \"mio\"", "opensAfter")]
        [TestCase("\"is\": \"moved\"", "\"is\": \"gone\"", "is")]
        [TestCase("\"furniture\": \"sofa\"", "\"furniture\": \"plant\"", "plant")]
        [TestCase("\"furniture\": \"sofa\"", "\"furniture\": \"piano\"", "piano")]
        public void つづきの書き間違いは場所が分かる(string before, string after, string expected)
        {
            Assert.That(ContinuesJson, Does.Contain(before));

            var error = Assert.Throws<RoomDataException>(() => RequestLoader.Load(WithExtra(ContinuesJson.Replace(before, after)), Room, Catalog));

            Assert.That(error.Message, Does.Contain("continues").And.Contain(expected));
        }

        [Test]
        public void 向いている数を読める()
        {
            const string open = "{ \"kind\": \"open\", \"width\": 4, \"depth\": 5 }";
            Assert.That(Json, Does.Contain(open));
            var wish = RequestLoader.Load(Json.Replace(open, "{ \"kind\": \"faces\", \"who\": \"plant\", \"to\": \"box\", \"count\": 2 }"), Room, Catalog).Wishes[1];
            var one = new[] { Place("a", Box, 2, 3), Place("b", Plant, 2, 2) };

            Assert.That(wish.IsGranted(Layout(Room, one)), Is.False);
            Assert.That(wish.IsGranted(Layout(Room, one.Append(Place("c", Plant, 3, 3, Rotation.Deg90)).ToArray())), Is.True);
        }

        [TestCase("{ \"kind\": \"colored\", \"color\": \"blue\", \"count\": 2 }")]
        [TestCase("{ \"kind\": \"matching\", \"furniture\": [\"sofa\", \"chair\"] }")]
        [TestCase("{ \"kind\": \"palette\", \"furniture\": [\"sofa\", \"chair\"], \"atMost\": 1 }")]
        public void 色の条件を読める(string condition)
        {
            var wish = LoadWithCondition(condition).Wishes[1];
            var layout = RequestSamples.WithAccessories(RequestSamples.Initial, RequestSamples.NearCenter, "chair");
            var oneBlue = layout.Paint("sofa-1", "blue");

            Assert.That(wish.IsGranted(oneBlue), Is.False);
            Assert.That(wish.IsGranted(oneBlue.Paint(oneBlue.Placements.Last().Id, "blue")), Is.True);
        }

        [TestCase("{ \"kind\": \"colored\", \"color\": \"pink\", \"count\": 2 }", "pink")]
        [TestCase("{ \"kind\": \"colored\", \"color\": \"blue\", \"count\": 0 }", "count")]
        [TestCase("{ \"kind\": \"matching\", \"furniture\": [\"sofa\"] }", "2 種類以上")]
        [TestCase("{ \"kind\": \"matching\", \"furniture\": [\"sofa\", \"sofa\"] }", "ちがう家具")]
        [TestCase("{ \"kind\": \"matching\", \"furniture\": [\"sofa\", \"washer\"] }", "washer")]
        [TestCase("{ \"kind\": \"matching\", \"furniture\": [\"sofa\", \"piano\"] }", "piano")]
        [TestCase("{ \"kind\": \"palette\", \"furniture\": [\"sofa\"], \"atMost\": 0 }", "atMost")]
        [TestCase("{ \"kind\": \"palette\", \"furniture\": [\"sofa\"], \"atMost\": 1, \"needs\": \"rug\" }", "needs")]
        public void 色の条件の書き間違いは場所が分かる(string condition, string expected)
        {
            var error = Assert.Throws<RoomDataException>(() => LoadWithCondition(condition));

            Assert.That(error.Message, Does.Contain(expected).And.Contain("conditions"));
        }

        [Test]
        public void 必須がかなって赤い所が無ければ引き渡せる()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);

            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 2, 2))), Is.EqualTo(HandOverState.WishesLeft));
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 3, 3))), Is.EqualTo(HandOverState.Ready), "必須でない希望は残っていてよい");
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 3, 3), Place("b", Sofa, 1, 5), Place("c", Sofa, 2, 5))), Is.EqualTo(HandOverState.RoomInTrouble), "重なり");
            Assert.That(request.HandOverStateOf(Layout(Room, Place("a", Box, 5, 5))), Is.EqualTo(HandOverState.RoomInTrouble), "窓の前へ行けない");
        }

        [Test]
        public void 重なって赤い家具は希望に数えない()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);
            var overlapping = Layout(Room, Place("a", Box, 3, 3), Place("b", Sofa, 2, 3));

            Assert.That(request.Wishes[0].IsGranted(overlapping), Is.True, "場所だけなら合っている");
            Assert.That(request.GrantedIn(overlapping).Select(wish => wish.Id), Does.Not.Contain("near"));
            Assert.That(request.HandOverStateOf(overlapping), Is.EqualTo(HandOverState.WishesLeft));
        }

        [Test]
        public void 重なった家具をどけたつもりで広い床がかなったことにはしない()
        {
            var request = RequestLoader.Load(Json, Room, Catalog);
            var clear = Layout(Room, Place("a", Box, 5, 1));
            Assert.That(request.GrantedIn(clear).Select(wish => wish.Id), Does.Contain("open"));

            var covered = Layout(Room, Place("a", Box, 5, 1), Place("b", Sofa, 2, 3), Place("c", Sofa, 2, 3));

            Assert.That(request.GrantedIn(covered).Select(wish => wish.Id), Does.Not.Contain("open"));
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

        /// <summary>前の部屋があるときだけ言うセリフ。</summary>
        private static IEnumerable<string> MemoriesOf(ResidentRequest request, RoomLayout layout, RoomLayout before) => request.SpeechFor(layout, before).Except(request.SpeechFor(layout));

        private static ResidentRequest LoadWithCondition(string condition)
        {
            var json = Json.Replace("{ \"kind\": \"open\", \"width\": 4, \"depth\": 5 }", condition).Replace("\"box\"", "\"table\"").Replace("window:window", "window:win1");
            return RequestLoader.Load(json, RequestSamples.Initial.Room, RequestSamples.Catalog);
        }

        private static string WithExtra(string fields) => Json.Replace("\"greeting\": ", fields + "\"greeting\": ");
    }
}
