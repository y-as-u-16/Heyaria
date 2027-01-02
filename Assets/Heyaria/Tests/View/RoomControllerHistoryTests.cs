using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>ひとつ戻す・やり直す操作。</summary>
    public class RoomControllerHistoryTests
    {
        private static readonly FurnitureColor White = new FurnitureColor("white", "ホワイト", "#FFFFFF");
        private static readonly FurnitureColor Black = new FurnitureColor("black", "ブラック", "#000000");
        private static readonly Furniture Chair = new Furniture("chair", "いす", 2, 1, colors: new[] { White, Black });
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 2, colors: new[] { White, Black });
        private static readonly RoomStyle Dark = new RoomStyle("dark", "暗い", new Theme("dark", "暗い部屋"), new Dictionary<string, FurnitureColor> { ["chair"] = Black });

        private RoomController controller;
        private RoomLayout initial;

        [SetUp]
        public void SetUp()
        {
            initial = Layout(Place("a", Chair, 2, 2), Place("p", Plant, 5, 4));
            controller = new RoomController(initial, Portrait);
        }

        private static IEnumerable<TestCaseData> Operations()
        {
            TestCaseData Case(string name, Action<RoomControllerHistoryTests> run) => new TestCaseData(run).SetName("どの操作も1回で戻せて1回でやり直せる: " + name);

            yield return Case("動かす", test => test.Drag("a"));
            yield return Case("回す", test => test.Selected("a").TurnSelected());
            yield return Case("色を替える", test => test.Selected("a").PaintSelected("black"));
            yield return Case("小物を足す", test => test.controller.AddAccessory(Plant, Plant.Limit));
            yield return Case("しまう", test => test.Selected("p").PutAwaySelected());
            yield return Case("雰囲気を変える", test => test.controller.ChangeStyle(Dark));
        }

        [TestCaseSource(nameof(Operations))]
        public void どの操作も1回で戻せて1回でやり直せる(Action<RoomControllerHistoryTests> operate)
        {
            operate(this);
            var after = controller.Layout;
            Assert.That(after, Is.Not.SameAs(initial));
            Assert.That(controller.CanUndo, Is.True);

            controller.Undo();
            Assert.That(controller.Layout, Is.SameAs(initial));
            Assert.That(controller.CanUndo, Is.False);

            controller.Redo();
            Assert.That(controller.Layout, Is.SameAs(after));
            Assert.That(controller.CanRedo, Is.False);
        }

        [Test]
        public void 別の間取りを開くと視点はその部屋の中央から始め直す()
        {
            controller.Orbit(new Vector2(200f, 50f));
            var turned = controller.Camera.Rotation;
            controller.Open(initial.Move("a", new GridPoint(3, 3)));
            Assert.That(controller.Camera.Rotation, Is.EqualTo(turned), "間取りが同じなら、向きを変えない");

            controller.Open(SampleRoom.LayoutB);

            var map = SampleRoom.LayoutB.Room.Map;
            Assert.That(controller.Camera.Pivot, Is.EqualTo(new Vector3(map.Width / 2f, 0f, -map.Depth / 2f)));
            Assert.That(controller.Camera.Rotation, Is.EqualTo(new RoomController(SampleRoom.LayoutB, Portrait).Camera.Rotation));
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void 最初に戻したあとでも前の飾りに戻せる()
        {
            Selected("a").PaintSelected("black");
            controller.AddAccessory(Plant, Plant.Limit);
            var decorated = controller.Layout;

            controller.Reset(initial);
            controller.Undo();

            Assert.That(controller.Layout, Is.SameAs(decorated));

            controller.Redo();
            Assert.That(controller.Layout.Get("a").IsPainted, Is.False);
            Assert.That(controller.Layout.Placements.Count, Is.EqualTo(2));
        }

        [Test]
        public void いろいろな操作を続けて24回戻せてやり直せる()
        {
            var layouts = new List<RoomLayout> { controller.Layout };
            for (var round = 0; round < 6; round++)
            {
                foreach (var operate in new Action[] { () => Selected("a").TurnSelected(), () => Selected("a").PaintSelected(round % 2 == 0 ? "black" : "white"), () => controller.AddAccessory(Plant, 2), () => Selected("plant-1").PutAwaySelected() })
                {
                    operate();
                    layouts.Add(controller.Layout);
                }
            }

            foreach (var layout in Enumerable.Reverse(layouts).Skip(1))
            {
                controller.Undo();
                Assert.That(controller.Layout, Is.SameAs(layout));
            }

            Assert.That(controller.CanUndo, Is.False);
            foreach (var layout in layouts.Skip(1))
            {
                controller.Redo();
                Assert.That(controller.Layout, Is.SameAs(layout));
            }

            Assert.That(controller.CanRedo, Is.False);
        }

        [Test]
        public void 戻したあとに別の操作をするとやり直せない()
        {
            Selected("a").TurnSelected();
            controller.Undo();
            Assert.That(controller.CanRedo, Is.True);

            controller.AddAccessory(Plant, Plant.Limit);

            Assert.That(controller.CanRedo, Is.False);
        }

        [Test]
        public void 戻すと赤い表示も戻りやり直すとまた出る()
        {
            controller = new RoomController(Layout(Place("a", Chair, 1, 3), Place("p", Plant, 4, 3)), Portrait);
            Drag("p", -2);
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);

            controller.Undo();
            Assert.That(controller.Problems.IsEmpty, Is.True);

            controller.Redo();
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
        }

        [Test]
        public void 通り道をふさいだ家具の赤い表示は戻してもやり直しても同じになる()
        {
            controller = new RoomController(Layout(Place("b", Box, 5, 4), Place("a", Box, 4, 5), Place("c", Box, 1, 3)), Portrait);
            Drag("a");
            Drag("b");
            AssertRed("b", "a");

            controller.ChangeStyle(Dark);
            StartDragging("a", 0);
            controller.Drop();
            AssertRed("b", "a");
            Drag("c");
            AssertRed("a", "b");

            controller.Undo();
            AssertRed("b", "a");
            controller.Redo();
            AssertRed("a", "b");
        }

        [Test]
        public void 別の部屋を開くと前の部屋の操作は戻らない()
        {
            Drag("a");
            controller.Undo();
            controller.Redo();
            var other = Layout(Place("b", Chair, 1, 1));

            controller.Open(other);

            Assert.That(controller.CanUndo || controller.CanRedo, Is.False);
            controller.Undo();
            Assert.That(controller.Layout, Is.SameAs(other));
        }

        [Test]
        public void 動かしている間に戻すと動かす前になり続きは動かさない()
        {
            StartDragging("a", 1);

            controller.Undo();
            controller.DragTo(PointOf("a") + new Vector2(300f, 0f));
            controller.Drop();

            Assert.That(controller.Layout, Is.SameAs(initial));
            Assert.That(controller.DraggedId, Is.Null);
        }

        [Test]
        public void 持ち上げただけで戻すとその前の操作は戻らない()
        {
            Selected("p").TurnSelected();
            var turned = controller.Layout;
            StartDragging("a", 0);

            controller.Undo();

            Assert.That(controller.Layout, Is.SameAs(turned));
            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.CanUndo, Is.True);
        }

        [Test]
        public void 動かしている間はやり直せず戻した分も残る()
        {
            Selected("p").TurnSelected();
            var turned = controller.Layout;
            controller.Undo();
            StartDragging("a", 1);
            Assert.That(controller.CanRedo, Is.False);

            controller.Redo();
            Assert.That(controller.DraggedId, Is.EqualTo("a"));
            controller.Undo();
            controller.Redo();

            Assert.That(controller.Layout, Is.SameAs(turned));
        }

        [Test]
        public void 動かして元の所に離すか打ち切ったら戻す回数に数えない()
        {
            StartDragging("a", 1);
            controller.DragTo(PointOf("a"));
            controller.CancelDrag();
            controller.Drop();

            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void 足した小物を選んでいても戻すと選択が外れほかの選択は残る()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");
            controller.Undo();
            Assert.That(controller.SelectedId, Is.Null);

            Selected("a").TurnSelected();
            controller.Undo();
            Assert.That(controller.SelectedId, Is.EqualTo("a"), "続けて回したり色を替えたりできる");
        }

        [Test]
        public void 戻せたときだけ知らせる()
        {
            var restored = 0;
            controller.Restored += () => restored++;
            controller.Undo();
            controller.Redo();
            Assert.That(restored, Is.Zero);

            Drag("a");
            controller.Undo();
            controller.Redo();
            Assert.That(restored, Is.EqualTo(2));
        }

        private void AssertRed(string red, string other)
        {
            Assert.That(controller.Problems.HasFurniture(red), Is.True, red);
            Assert.That(controller.Problems.HasFurniture(other), Is.False, other);
        }

        private RoomController Selected(string id)
        {
            controller.Select(id);
            return controller;
        }

        private void Drag(string id, int cells = 1)
        {
            StartDragging(id, cells);
            controller.Drop();
        }

        private void StartDragging(string id, int cells)
        {
            var item = controller.Layout.Get(id);
            var grabbed = BoardSpace.CenterOf(item.Footprint) + Vector3.up * FurnitureShape.HeightOf(item.Furniture);
            Assert.That(controller.Press(ToScreen(controller.Camera, grabbed, Portrait)), Is.True);
            controller.DragTo(ToScreen(controller.Camera, grabbed + Vector3.right * cells, Portrait));
            Assert.That(controller.DraggedId, Is.EqualTo(id));
        }

        private Vector2 PointOf(string id)
        {
            var item = controller.Layout.Get(id);
            return ToScreen(controller.Camera, BoardSpace.CenterOf(item.Footprint) + Vector3.up * FurnitureShape.HeightOf(item.Furniture), Portrait);
        }
    }
}
