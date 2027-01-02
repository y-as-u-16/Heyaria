using System.Collections;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class RequestGuideTests
    {
        private static readonly ResidentRequest Haru = SampleRoom.Requests[0];

        private UiStage stage;
        private RoomBar bar;
        private GameObject room;
        private RequestGuide guide;
        private int readyCount;
        private int grantedCount;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            stage = new UiStage();
            bar = new RoomBar(stage.Root);
            bar.ShowRequest(true);
            room = new GameObject("Room");
            guide = new RequestGuide(bar.WishArea, null, null, room.transform);
            readyCount = 0;
            guide.BecameReady += () => readyCount++;
            grantedCount = 0;
            guide.WishGranted += () => grantedCount++;
            guide.Show(Haru, SampleRoom.Layout);
            yield return UiStage.WaitForLayout();
        }

        [TearDown]
        public void TearDown()
        {
            stage.Dispose();
            Object.DestroyImmediate(room);
        }

        [Test]
        public void かなった希望にだけ印を付け崩すと外す()
        {
            Assert.That(Ticks(), Is.EqualTo(new[] { false, false, false, false, false }));
            Assert.That(Title(), Does.Contain("<nobr>0 / 5</nobr>"));

            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(Ticks(), Is.EqualTo(new[] { true, true, false, false, false }));
            Assert.That(Title(), Does.Contain("<nobr>2 / 5</nobr>"));

            guide.Follow(SampleRoom.Layout, false, false);
            Assert.That(Ticks(), Is.EqualTo(new[] { false, false, false, false, false }));
        }

        [Test]
        public void 戻すとやり直すで印も合う()
        {
            var controller = new RoomController(SampleRoom.ReadyForHaru, new Vector2(1000f, 2000f));
            controller.Reset(SampleRoom.Layout);
            guide.Follow(controller.Layout, false, false);
            Assert.That(Ticks(), Is.EqualTo(new[] { false, false, false, false, false }));

            controller.Undo();
            guide.Follow(controller.Layout, false, false);
            Assert.That(Ticks(), Is.EqualTo(new[] { true, true, false, false, false }));

            controller.Redo();
            guide.Follow(controller.Layout, false, false);
            Assert.That(Ticks(), Is.EqualTo(new[] { false, false, false, false, false }));
        }

        [Test]
        public void 必ずの希望がそろうと指を離したときに一度だけ知らせる()
        {
            var ready = SampleRoom.ReadyForHaru;

            guide.Follow(ready, true, false);
            Assert.That(guide.IsReady, Is.True);
            Assert.That(readyCount, Is.Zero, "動かしている途中では知らせない");

            guide.Follow(ready, false, false);
            guide.Follow(ready, false, false);
            Assert.That(readyCount, Is.EqualTo(1));

            guide.Follow(SampleRoom.Layout, false, false);
            Assert.That(guide.IsReady, Is.False, "崩すと引き渡せない");
            guide.Follow(ready, false, false);
            Assert.That(readyCount, Is.EqualTo(2));
        }

        [Test]
        public void 希望がかなうと指を離したときに一度だけ知らせて行を光らせる()
        {
            guide.Follow(SampleRoom.ReadyForHaru, true, false);
            Assert.That(grantedCount, Is.Zero, "通り過ぎただけでは知らせない");
            Assert.That(Flashing(), Is.EqualTo(new[] { false, false, false, false, false }));

            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(grantedCount, Is.EqualTo(1), "2 つ同時にかなっても、知らせは 1 回");
            Assert.That(Flashing(), Is.EqualTo(new[] { true, true, false, false, false }));

            guide.Follow(SampleRoom.Layout, false, false);
            Assert.That(grantedCount, Is.EqualTo(1), "崩したときは知らせない");
            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(grantedCount, Is.EqualTo(2));
        }

        [Test]
        public void 赤い所があるうちは希望がかなっても知らせず直したときに知らせる()
        {
            guide.Follow(SampleRoom.ReadyForHaru, false, true);
            Assert.That(grantedCount, Is.Zero);
            Assert.That(Flashing(), Is.EqualTo(new[] { false, false, false, false, false }));

            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(grantedCount, Is.EqualTo(1));
        }

        [Test]
        public void 色を替えるとその場で印が付いたり消えたりする()
        {
            var blue = new[] { "bed-1", "sofa-1", "fridge-1" }.Aggregate(SampleRoom.Layout, (layout, id) => layout.Paint(id, "blue"));
            guide.Follow(blue, false, false);
            Assert.That(Ticks()[3], Is.True);

            guide.Follow(blue.Paint("sofa-1", "beige"), false, false);
            Assert.That(Ticks()[3], Is.False);
        }

        [Test]
        public void かなったまま別の家具を動かしても知らせない()
        {
            guide.Follow(SampleRoom.ReadyForHaru, false, false);

            guide.Follow(SampleRoom.ReadyForHaru.WithStyle(SampleRoom.Styles[1]), false, false);

            Assert.That(grantedCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ヒントを見ている希望がかなうとヒントも光り少しで消える()
        {
            UiStage.Click(Rows()[0]);
            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(stage.Root.Query(className: "just-granted").ToList().Any(UiStage.IsShown), Is.True);

            var until = Time.realtimeSinceStartup + 3f;
            while (stage.Root.Query(className: "just-granted").ToList().Any() && Time.realtimeSinceStartup < until) yield return UiStage.WaitForLayout();
            Assert.That(stage.Root.Query(className: "just-granted").ToList(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 光は色を変えずに消える()
        {
            yield return UiStage.WaitForLayout();
            var row = Rows()[0];
            var rest = row.resolvedStyle.backgroundColor;

            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            var until = Time.realtimeSinceStartup + 3f;
            while (row.resolvedStyle.backgroundColor.a < 1f && Time.realtimeSinceStartup < until) yield return UiStage.WaitForLayout();

            var lit = row.resolvedStyle.backgroundColor;
            Assert.That(lit.a, Is.EqualTo(1f));
            Assert.That(rest, Is.EqualTo(new Color(lit.r, lit.g, lit.b, 0f)));
        }

        [Test]
        public void そろっている部屋を開いただけでは知らせない()
        {
            var ready = SampleRoom.ReadyForHaru;

            guide.Show(Haru, ready);
            guide.Follow(ready, false, false);

            Assert.That(guide.IsReady, Is.True);
            Assert.That(readyCount, Is.Zero);
            Assert.That(grantedCount, Is.Zero);
        }

        [Test]
        public void 飾らずに引き渡せるときだけもう少し飾るかを誘う()
        {
            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            Assert.That(guide.IsReady, Is.True, "飾らなくても引き渡せる");
            Assert.That(guide.TakeInvitation(), Is.EqualTo(Haru.Mood.Mood.Invite));
            Assert.That(guide.TakeInvitation(), Is.Null, "誘うのは 1 回だけ");
            guide.Show(Haru, SampleRoom.ReadyForHaru);
            Assert.That(guide.TakeInvitation(), Is.EqualTo(Haru.Mood.Mood.Invite), "部屋を開き直したら、また誘う");
            guide.Show(Haru, SampleRoom.ReadyForHaru);

            var decorated = new[] { "rug", "cushion" }.Aggregate(SampleRoom.ReadyForHaru, (layout, id) => AccessoryRules.Add(layout, SampleRoom.Catalog.Furniture.Single(item => item.Id == id), new GridPoint(8, 9)).Layout);
            guide.Follow(decorated, false, false);
            Assert.That(guide.TakeInvitation(), Is.Null);
            Assert.That(Ticks()[4], Is.True);

            guide.Show(null, decorated);
            Assert.That(guide.TakeInvitation(), Is.Null, "自由に飾る部屋では誘わない");
        }

        [Test]
        public void 決まった答えの無い希望だけにおまかせの札が付く()
        {
            var marked = Rows().Where(row => row.Query<Label>().ToList().Any(label => label.text == "おまかせ")).Select(row => row.name);

            Assert.That(marked, Is.EqualTo(new[] { Haru.Mood.Id }));
        }

        [Test]
        public void 引き渡せない理由は残った希望か赤い所を伝える()
        {
            Assert.That(guide.WhatIsLeft(null), Does.Contain(Haru.Wishes[0].Text));

            var blocked = SampleRoom.ReadyForHaru.Move("fridge-1", new GridPoint(2, 12));
            guide.Follow(blocked, false, false);
            Assert.That(guide.IsReady, Is.False);
            var trouble = PlacementRules.FindTrouble(blocked);
            Assert.That(trouble.IsOverlap, Is.False);
            Assert.That(guide.WhatIsLeft(trouble), Is.EqualTo(trouble.Text), "必ずの希望がそろっていれば、通り道");

            guide.Follow(SampleRoom.Layout, false, false);
            Assert.That(guide.WhatIsLeft(trouble), Does.Contain(Haru.Wishes[0].Text), "希望が残っていれば、通り道より先に希望");

            var overlap = PlacementRules.FindTrouble(SampleRoom.Layout.Move("fridge-1", SampleRoom.Layout.Get("bed-1").Position));
            Assert.That(overlap.IsOverlap, Is.True);
            Assert.That(guide.WhatIsLeft(overlap), Is.EqualTo(overlap.Text), "重なりは、希望より先に");
        }

        [UnityTest]
        public IEnumerator 希望を押すとヒントと床の目印が出て戻ると消える()
        {
            Assert.That(ShownTiles(), Is.Zero);

            UiStage.Click(Rows()[1]);
            guide.Follow(SampleRoom.Layout, false, false);
            yield return UiStage.WaitForLayout();
            Assert.That(stage.ShownTexts(), Does.Contain(Haru.Wishes[1].Hint));
            Assert.That(ShownTiles(), Is.EqualTo(Haru.Wishes[1].MarksIn(SampleRoom.Layout).Cells.Count).And.GreaterThan(0));

            stage.Click("希望の一覧にもどる");
            guide.Follow(SampleRoom.Layout, false, false);
            Assert.That(stage.ShownTexts(), Does.Not.Contain(Haru.Wishes[1].Hint));
            Assert.That(ShownTiles(), Is.Zero);
        }

        [Test]
        public void 自由に飾る部屋では希望も目印も出さない()
        {
            UiStage.Click(Rows()[0]);
            guide.Follow(SampleRoom.Layout, false, false);

            guide.Show(null, SampleRoom.ReadyForHaru);
            guide.Follow(SampleRoom.ReadyForHaru, false, false);

            Assert.That(UiStage.IsShown(stage.Root.Q(className: "wishes")), Is.False);
            Assert.That(ShownTiles(), Is.Zero);
            Assert.That(guide.IsReady, Is.False);
        }

        [UnityTest]
        public IEnumerator 二人の依頼では希望の持ち主とうれしい人が分かる()
        {
            const string pair = @"{ ""id"": ""pair"", ""name"": ""アとイ"", ""title"": ""部屋"", ""letter"": ""手紙"", ""room"": ""1ldk-b"",
                ""residents"": [{ ""name"": ""ア"", ""happyGreeting"": ""ア"" }, { ""name"": ""イ"", ""happyGreeting"": ""イ"" }],
                ""wishes"": [
                    { ""id"": ""bed"", ""from"": ""ア"", ""text"": ""ベッドが窓のそば"", ""hint"": ""寄せる"", ""required"": true, ""conditions"": [{ ""kind"": ""near"", ""what"": ""bed"", ""to"": ""window"", ""within"": 1 }], ""thanks"": [{ ""say"": ""a"" }] },
                    { ""id"": ""fridge"", ""from"": ""イ"", ""text"": ""冷蔵庫が窓のそば"", ""hint"": ""寄せる"", ""conditions"": [{ ""kind"": ""near"", ""what"": ""fridge"", ""to"": ""window"", ""within"": 1 }], ""thanks"": [{ ""say"": ""b"" }] }
                ], ""greeting"": ""c"", ""greetingForAll"": ""d"", ""remarks"": [], ""closing"": ""e"" }";

            guide.Show(RequestLoader.Load(pair, new[] { SampleRoom.LayoutB.Room }, SampleRoom.Catalog), SampleRoom.LayoutB);
            yield return UiStage.WaitForLayout();

            Assert.That(stage.Root.Query<Label>(className: "wish-from").ToList().Select(label => label.text), Is.EqualTo(new[] { "ア", "イ" }));
            Assert.That(Title(), Does.Contain("ア うれしい").And.Contain("イ もう少し").And.Contain("<nobr>1 / 2</nobr>"));
            UiStage.Click(Rows()[1]);
            Assert.That(stage.ShownTexts(), Has.Some.Contains("イ: 冷蔵庫が窓のそば"));
        }

        [UnityTest]
        public IEnumerator かなった印は広がっても送る枠の端で切れない()
        {
            guide.Follow(SampleRoom.ReadyForHaru, false, false);
            var until = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < until) yield return UiStage.WaitForLayout();

            Assert.That(Ticks().Count(isGranted => isGranted), Is.EqualTo(2));
            foreach (var row in Rows().Where(row => row.IsGranted))
            {
                var tick = row.Q(className: "wish-tick").worldBound;
                var frame = row.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound;
                Assert.That(tick.width, Is.GreaterThan(18.5f), "広がった大きさで確かめる");
                Assert.That(tick.xMin, Is.GreaterThanOrEqualTo(frame.xMin));
            }
        }

        [UnityTest]
        public IEnumerator どの大きさの画面でも希望とヒントが収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            var isLandscape = phone.Size.x > phone.Size.y;
            bar.Arrange(phone.Insets, isLandscape);
            foreach (var request in SampleRoom.Requests)
            {
                guide.Show(request, request.Room.Id == "1ldk-b" ? SampleRoom.LayoutB : SampleRoom.Layout);
                yield return UiStage.WaitForLayout();
                AssertFits(phone, request.Name, isLandscape ? float.MaxValue : 210f + Mathf.Max(0, request.Wishes.Count - 4) * 40f);
                Assert.That(Rows().Count(row => row.worldBound.yMax <= stage.Root.Q(className: "wishes").worldBound.yMax), Is.GreaterThanOrEqualTo(isLandscape ? 3 : request.Wishes.Count), "縦向きでは全部、横向きでも 3 つは、送らずに見える");
                Assert.That(Rows().Select(row => row.worldBound.height), Is.All.GreaterThanOrEqualTo(39.5f), "指で押せる高さ");

                for (var i = 0; i < request.Wishes.Count; i++)
                {
                    Rows()[i].GetFirstAncestorOfType<ScrollView>().ScrollTo(Rows()[i]);
                    yield return UiStage.WaitForLayout();
                    UiStage.Click(Rows()[i]);
                    yield return UiStage.WaitForLayout();
                    AssertFits(phone, request.Wishes[i].Text, float.MaxValue);
                    stage.Click("希望の一覧にもどる");
                    yield return UiStage.WaitForLayout();
                }
            }
        }

        private void AssertFits((Vector2Int Size, Vector4 Insets) phone, string what, float maxHeight)
        {
            var card = stage.Root.Q(className: "wishes").worldBound;
            Assert.That(card.yMax - phone.Insets.w, Is.LessThanOrEqualTo(maxHeight), what);
            foreach (var button in stage.Root.Q(className: "bar-actions").Query<Label>(className: "decor-button").ToList().Where(UiStage.IsShown))
            {
                Assert.That(button.worldBound.Overlaps(card), Is.False, $"{what}: {button.text}");
                Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(phone.Size.y - phone.Insets.y), $"{what}: {button.text}");
                Assert.That(button.worldBound.xMax, Is.LessThanOrEqualTo(phone.Size.x), $"{what}: {button.text}");
            }

            foreach (var label in stage.Root.Q(className: "wishes").Query<Label>().ToList().Where(UiStage.IsShown))
            {
                Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(card.xMax), $"{what}: {label.text}");
                if (label.GetFirstAncestorOfType<ScrollView>() == null) Assert.That(label.worldBound.yMax, Is.LessThanOrEqualTo(card.yMax), $"{what}: {label.text}");
            }
        }

        private string Title() => stage.Root.Q<Label>(className: "wishes-title").text;

        private WishRow[] Rows() => stage.Root.Query<WishRow>().ToList().ToArray();

        private bool[] Flashing() => Rows().Select(row => row.ClassListContains("just-granted")).ToArray();

        private bool[] Ticks() => Rows().Select(row => row.IsGranted).ToArray();

        private int ShownTiles() => room.GetComponentsInChildren<Renderer>().Count(tile => tile.enabled);
    }
}
