using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    /// <summary>引き渡せない理由の札と、歩いて行けない床の目印。</summary>
    public class DecorTroubleTests
    {
        // 44pt は、PanelSettings の 1/163 インチでは 46.8
        private const float MinTouchHeight = 46.8f;

        private UiStage stage;
        private GameObject room;
        private DecorPanel panel;

        private static RoomTrouble Overlapping => PlacementRules.FindTrouble(SampleRoom.Layout.Move("fridge-1", SampleRoom.Layout.Get("bed-1").Position), "fridge-1");

        [SetUp]
        public void SetUp()
        {
            stage = new UiStage();
            room = new GameObject("Room");
            panel = new DecorPanel(stage.Root, SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory), item => item.Limit);
            panel.Show(SampleRoom.Layout, null);
        }

        [TearDown]
        public void TearDown()
        {
            stage.Dispose();
            Object.DestroyImmediate(room);
        }

        [UnityTest]
        public IEnumerator どの画面でも理由が収まりほかのボタンに重ならない([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone, [Values(null, "bed-1")] string selectedId)
        {
            stage.Resize(phone.Size);
            var isLandscape = phone.Size.x > phone.Size.y;
            var bar = new RoomBar(stage.Root);
            bar.ShowRequest(true);
            bar.Arrange(phone.Insets, isLandscape);
            panel.Arrange(phone.Insets, isLandscape);
            using var guide = new RequestGuide(bar.WishArea, null, null, room.transform);
            guide.Show(SampleRoom.Requests[0], SampleRoom.Layout);
            panel.Show(SampleRoom.Layout, selectedId);
            Assert.That(UiStage.IsShown(stage.Root.Q(className: "wishes")), Is.True);
            foreach (var trouble in Troubles())
            {
                panel.ShowTrouble(trouble);
                yield return UiStage.WaitForLayout();

                var box = Label.worldBound;
                var screen = Rect.MinMaxRect(phone.Insets.x, phone.Insets.w, phone.Size.x - phone.Insets.z, phone.Size.y - phone.Insets.y);
                Assert.That(box.xMin >= screen.xMin && box.xMax <= screen.xMax && box.yMin >= screen.yMin && box.yMax <= screen.yMax, Is.True, $"{box} が {screen} からはみ出す: {trouble.Text}");
                var needed = Label.MeasureTextSize(Label.text, Label.contentRect.width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                Assert.That(needed.y, Is.LessThanOrEqualTo(Label.contentRect.height + 0.5f), trouble.Text);
                Assert.That(box.height, Is.GreaterThanOrEqualTo(MinTouchHeight));
                Assert.That(box.Overlaps(stage.Root.Q(className: "wishes").worldBound), Is.False, "希望の一覧");
                Assert.That(box.Overlaps(stage.Root.Q(className: "decor-panel").worldBound), Is.False, "パネル");
                Assert.That(box.Overlaps(stage.Root.Q(className: "decor-steps").worldBound), Is.False, "戻すボタン");
                foreach (var button in stage.Root.Q(className: "bar-actions").Query<Label>(className: "decor-button").ToList().Where(UiStage.IsShown)) Assert.That(box.Overlaps(button.worldBound), Is.False, button.text);
            }
        }

        [UnityTest]
        public IEnumerator 赤い所が無くなると理由も消える()
        {
            Assert.That(UiStage.IsShown(Label), Is.False);

            panel.ShowTrouble(Overlapping);
            yield return UiStage.WaitForLayout();
            Assert.That(stage.ShownTexts(), Has.Some.EqualTo(Overlapping.Text));

            panel.ShowTrouble(null);
            Assert.That(UiStage.IsShown(Label), Is.False);
        }

        [UnityTest]
        public IEnumerator 理由を押すと知らせる([Values] bool isLandscape)
        {
            var presses = 0;
            panel.TroublePressed += () => presses++;
            stage.Resize(UiStage.Phones.First(phone => phone.Size.x > phone.Size.y == isLandscape).Size);
            panel.Arrange(Vector4.zero, isLandscape);
            panel.ShowTrouble(Overlapping);
            yield return UiStage.WaitForLayout();

            Assert.That(stage.Root.panel.Pick(Label.worldBound.center), Is.SameAs(Label));
            UiStage.Click(Label);

            Assert.That(presses, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 中から見ている間とシートを重ねた間は理由を出さない([Values] bool isLandscape)
        {
            stage.Resize(UiStage.Phones.First(phone => phone.Size.x > phone.Size.y == isLandscape).Size);
            panel.Arrange(Vector4.zero, isLandscape);
            panel.ShowTrouble(Overlapping);

            panel.SetShown(false);
            yield return UiStage.WaitForLayout();
            Assert.That(Label.worldBound.width, Is.Zero.Or.NaN);

            panel.SetShown(true);
            panel.SetCovered(true);
            yield return UiStage.WaitForLayout();
            Assert.That(Label.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));

            panel.SetCovered(false);
            yield return UiStage.WaitForLayout();
            Assert.That(Label.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Assert.That(Label.worldBound.width, Is.GreaterThan(0f));
        }

        [Test]
        public void 重なりの理由は最後に動かした家具を示す([Values("a", "b")] string lastMovedId)
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("a", ViewTestRooms.Box, 3, 3), ViewTestRooms.Place("b", ViewTestRooms.Sofa, 2, 3));

            Assert.That(new RoomProblems(layout, lastMovedId).Trouble.PlacementIds, Is.EqualTo(new[] { lastMovedId }));
        }

        [Test]
        public void 歩いて行けない床だけに目印を出す()
        {
            var wall = Enumerable.Range(1, 5).Select(y => ViewTestRooms.Place($"box-{y}", ViewTestRooms.Box, 4, y)).ToArray();
            var problems = new RoomProblems(ViewTestRooms.Layout(wall));
            Assert.That(problems.CutOffFloor.Select(cell => cell.X).Distinct(), Is.EquivalentTo(new[] { 5, 6 }), "窓の側だけ");
            using var floor = new HintFloor(null, null, room.transform);

            floor.ShowCutOff(problems.CutOffFloor);
            Assert.That(room.GetComponentsInChildren<Renderer>().Count(tile => tile.enabled), Is.EqualTo(10));

            floor.ShowCutOff(new RoomProblems(ViewTestRooms.Layout()).CutOffFloor);
            Assert.That(room.GetComponentsInChildren<Renderer>().Count(tile => tile.enabled), Is.Zero);
        }

        private Label Label => stage.Root.Q<Label>(className: "decor-trouble");

        /// <summary>重なりと、通れない理由。文の長いものも入れる。</summary>
        private static IEnumerable<RoomTrouble> Troubles()
        {
            yield return Overlapping;
            var layout = SampleRoom.Layout;
            var found = layout.Placements
                .SelectMany(item => new CellRect(new GridPoint(0, 0), layout.Room.Map.Width, layout.Room.Map.Depth).Cells().Select(cell => PlacementRules.FindTrouble(layout.Move(item.Id, cell), item.Id)))
                .Where(trouble => trouble != null).ToList();
            yield return found.Where(trouble => trouble.IsOverlap).OrderByDescending(trouble => trouble.Text.Length).First();
            yield return found.Where(trouble => !trouble.IsOverlap).OrderByDescending(trouble => trouble.Text.Length).First();
        }
    }
}
