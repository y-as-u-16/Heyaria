using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>指の動きから、配置と赤い表示が決まるまでを通して確かめる。</summary>
    public class RoomControllerTests
    {
        private RoomController controller;
        private GestureReader gestures;

        [Test]
        public void 家具をなぞるとその分だけマスが動く()
        {
            Start(Layout(Place("a", Box, 2, 2)));

            Drag("a", 2, 1);

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 3)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
            Assert.That(controller.DraggedId, Is.Null);
        }

        [Test]
        public void 視点を回したあとでも指のある所へ動く()
        {
            Start(Layout(Place("a", Box, 2, 2)));
            controller.Orbit(new Vector2(400f, 150f));

            Drag("a", 2, 1);

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 3)));
        }

        [Test]
        public void 選んだ家具をもう一度タップすると時計回りに90度回る()
        {
            Start(Layout(Place("a", Sofa, 2, 2)));
            var refused = new List<string>();
            controller.TurnRefused += refused.Add;

            TapTwice("a");

            Assert.That(controller.Layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg90));
            Assert.That(refused, Is.Empty);
        }

        [Test]
        public void 回して通り道をふさぐと赤くなる()
        {
            var layout = Layout(new[] { "#######", "#.....#", "#.....#", "#.....#", "#######" }, new GridPoint(5, 1), Place("a", Sofa, 2, 2));
            Start(layout);
            Assert.That(controller.Problems.HasFurniture("a"), Is.False);

            TapTwice("a");

            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
        }

        [Test]
        public void 打ち切られて戻ったら赤い表示も操作の前に戻る()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 2)));
            var to = ToScreen(controller.Camera, TopOf("a") + new Vector3(2f, 0f, 0f), Portrait);

            Read(new Finger(1, ScreenPointOf("a")));
            Read(new Finger(1, to));
            Assert.That(controller.Problems.HasFurniture("b"), Is.True);
            Read(new Finger(1, to, FingerPhase.Canceled));

            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
            Assert.That(controller.Problems.HasFurniture("b"), Is.False);
        }

        [Test]
        public void 回せない場所でタップすると配置を変えずに知らせる()
        {
            var layout = Layout(new[] { "#######", "#.....#", "#.....#", "#######" }, new GridPoint(5, 1), Place("a", Rug, 2, 1));
            Start(layout);
            var refused = new List<string>();
            controller.TurnRefused += refused.Add;

            TapTwice("a");

            Assert.That(controller.Layout, Is.SameAs(layout));
            Assert.That(refused, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void 横向きにする広さが無ければ反対を向く()
        {
            Start(Layout(new[] { "#######", "#.....#", "#######" }, new GridPoint(5, 1), Place("a", Sofa, 2, 1)));

            TapTwice("a");

            Assert.That(controller.Layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg180));
            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(2, 1)));
        }

        [Test]
        public void 重なって隠れた小さい家具をつかんで取り出せる()
        {
            Start(Layout(Place("sofa", Sofa, 2, 2), Place("box", Box, 3, 2)));

            Drag("box", 0, 2);

            Assert.That(PositionOf("box").Y, Is.GreaterThan(2));
            Assert.That(PositionOf("sofa"), Is.EqualTo(new GridPoint(2, 2)));
            Assert.That(controller.Problems.IsEmpty, Is.True);
        }

        [Test]
        public void 家具の形を渡すと見えている家具を選ぶ()
        {
            SampleRoom.Catalog.TryGet("sofa", out var sofa);
            Start(Layout(Place("sofa", sofa, 1, 4, Rotation.Deg180), Place("back", Box, 3, 3)));
            var real = new FurnitureSolids(SampleRoom.Looks[0].Furniture);
            var point = Enumerable.Range(0, 30)
                .Select(step => ToScreen(controller.Camera, BoardSpace.CenterOf(new CellRect(new GridPoint(3, 3), 1, 1)) + new Vector3(0f, step * 0.05f, -0.5f), Portrait))
                .First(each => HitWith(FurnitureSolids.Boxes, each) == "sofa" && HitWith(real, each) == "back");

            controller.Solids = real;
            controller.Press(point);
            controller.Tap();

            Assert.That(controller.SelectedId, Is.EqualTo("back"), "箱とみなすと手前のソファに当たる所でも、背もたれの上から見えている箱を選ぶ");
        }

        [Test]
        public void 別の家具に重ねて離すと赤いままそこに残る()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 2)));

            Drag("a", 2, 0);

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 2)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
            Assert.That(controller.Problems.HasFurniture("b"), Is.True);
        }

        [Test]
        public void 重なりを置き直すと両方の赤が消える()
        {
            Start(Layout(Place("a", Box, 4, 2), Place("b", Rug, 1, 4), Place("c", Box, 4, 2)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);

            Drag("a", -2, 0);

            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
            Assert.That(controller.Problems.HasFurniture("c"), Is.False);
        }

        [Test]
        public void 部屋の外へなぞると壁の上で止まって赤くなり置き直せる()
        {
            Start(Layout(Place("a", Box, 2, 2)));

            Drag("a", -30, 0);
            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(0, 2)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);

            Drag("a", 1, 0);
            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(1, 2)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
        }

        [Test]
        public void 赤い所が残っているかは重なりを直すと消える()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 2)));
            Assert.That(controller.Problems.IsEmpty, Is.True);

            Drag("a", 2, 0);
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
            Assert.That(controller.Problems.IsEmpty, Is.False);

            Drag("a", -2, 0);
            Assert.That(controller.Problems.IsEmpty, Is.True);
        }

        [Test]
        public void 通り道をふさぐと家具と窓が赤くなる()
        {
            Start(Layout(Place("b", Box, 5, 4), Place("a", Box, 5, 5), Place("c", Box, 2, 2)));

            Drag("b", 1, 0);

            Assert.That(controller.Problems.HasFurniture("b"), Is.True);
            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
            Assert.That(controller.Problems.HasFurniture("c"), Is.False);
            Assert.That(controller.Problems.HasGoal("window"), Is.True);
            Assert.That(controller.Problems.IsEmpty, Is.False);
        }

        [Test]
        public void 動かしている途中で打ち切られたら元の場所に戻る()
        {
            Start(Layout(Place("a", Box, 2, 2)));
            var from = ScreenPointOf("a");

            Read(new Finger(1, from));
            Read(new Finger(1, from + new Vector2(300f, 0f)));
            Assert.That(controller.DraggedId, Is.EqualTo("a"));
            Assert.That(PositionOf("a"), Is.Not.EqualTo(new GridPoint(2, 2)));
            Read(new Finger(1, from + new Vector2(300f, 0f), FingerPhase.Canceled));

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(2, 2)));
            Assert.That(controller.DraggedId, Is.Null);
        }

        [Test]
        public void 二回目の移動を打ち切られたら一回目に置いた場所と赤い表示に戻る()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 2)));
            Drag("a", 2, 0);
            var to = ToScreen(controller.Camera, TopOf("a") + new Vector3(0f, 0f, -2f), Portrait);

            Read(new Finger(1, ScreenPointOf("a")));
            Read(new Finger(1, to));
            Assert.That(controller.Problems.HasFurniture("a"), Is.False);
            Read(new Finger(1, to, FingerPhase.Canceled));

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 2)));
            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
        }

        [Test]
        public void 家具の無い所をなぞると視点だけが変わる()
        {
            var layout = Layout(Place("a", Box, 2, 2));
            Start(layout);
            var before = controller.Camera.Position;

            Read(new Finger(1, new Vector2(20f, 20f)));
            Read(new Finger(1, new Vector2(120f, 20f)));
            Read(new Finger(1, new Vector2(320f, 20f)));

            Assert.That(controller.Layout, Is.SameAs(layout));
            Assert.That(Vector3.Distance(controller.Camera.Position, before), Is.GreaterThan(1f));
        }

        [Test]
        public void ラグの上の家具に触れるとラグでなく家具をつかむ([Values] bool isRugFirst)
        {
            var box = Place("a", Box, 3, 2);
            var rug = Place("rug", Rug, 2, 1);
            Start(isRugFirst ? Layout(rug, box) : Layout(box, rug));

            Drag("a", 0, 2);

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(3, 4)));
            Assert.That(PositionOf("rug"), Is.EqualTo(new GridPoint(2, 1)));
        }

        [Test]
        public void 端末の向きを変えたあとでも指のある所へ動く()
        {
            Start(Layout(Place("a", Box, 2, 2)), Landscape);
            controller.Resize(Portrait, new Rect(Vector2.zero, Portrait));

            Drag("a", 2, 1);

            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 3)));
        }

        [Test]
        public void 二本指を広げると配置を変えずに近づきそのあとも指のある所へ動く()
        {
            var layout = Layout(Place("a", Box, 2, 2));
            Start(layout);
            var before = controller.Camera.Position.y;

            Read(new Finger(1, new Vector2(500f, 1300f)), new Finger(2, new Vector2(700f, 1300f)));
            Read(new Finger(1, new Vector2(450f, 1300f)), new Finger(2, new Vector2(750f, 1300f)));
            Read(new Finger(1, new Vector2(450f, 1300f), FingerPhase.Lifted), new Finger(2, new Vector2(750f, 1300f), FingerPhase.Lifted));

            Assert.That(controller.Camera.Position.y, Is.LessThan(before));
            Assert.That(controller.Layout, Is.SameAs(layout));
            Drag("a", 2, 1);
            Assert.That(PositionOf("a"), Is.EqualTo(new GridPoint(4, 3)));
        }

        private void Start(RoomLayout layout) => Start(layout, Portrait);

        private void Start(RoomLayout layout, Vector2 screen)
        {
            controller = new RoomController(layout, screen);
            gestures = new GestureReader(controller, 30f);
        }

        private void Read(params Finger[] fingers) => gestures.Read(fingers);

        private void Tap(string id)
        {
            Read(new Finger(1, ScreenPointOf(id)));
            Read(new Finger(1, ScreenPointOf(id), FingerPhase.Lifted));
        }

        private string HitWith(FurnitureSolids solids, Vector2 point) => new FurnitureStack(controller.Layout, solids).FindHit(controller.Camera.RayAt(point), out _)?.Id;

        private void TapTwice(string id)
        {
            Tap(id);
            Tap(id);
        }

        private void Drag(string id, int cellsRight, int cellsFront)
        {
            var from = ScreenPointOf(id);
            var to = ToScreen(controller.Camera, TopOf(id) + new Vector3(cellsRight, 0f, -cellsFront), Portrait);
            Read(new Finger(1, from));
            Read(new Finger(1, Vector2.Lerp(from, to, 0.5f)));
            Read(new Finger(1, to));
            Read(new Finger(1, to, FingerPhase.Lifted));
        }

        private GridPoint PositionOf(string id) => controller.Layout.Get(id).Position;

        private Vector2 ScreenPointOf(string id) => ToScreen(controller.Camera, TopOf(id), Portrait);

        private Vector3 TopOf(string id)
        {
            var item = controller.Layout.Get(id);
            return BoardSpace.CenterOf(item.Footprint) + Vector3.up * FurnitureShape.HeightOf(item.Furniture);
        }
    }
}
