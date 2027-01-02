using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>家具を選ぶ・色を変える・小物を足す・しまう操作。</summary>
    public class RoomControllerDecorTests
    {
        private static readonly FurnitureColor White = new FurnitureColor("white", "ホワイト", "#FFFFFF");
        private static readonly FurnitureColor Black = new FurnitureColor("black", "ブラック", "#000000");
        private static readonly Furniture Chair = new Furniture("chair", "いす", 2, 1, colors: new[] { White, Black });
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 2, colors: new[] { White, Black });

        private static readonly RoomStyle Dark = new RoomStyle("dark", "暗い", new Theme("dark", "暗い部屋"), new Dictionary<string, FurnitureColor> { ["chair"] = Black });

        private RoomController controller;

        [Test]
        public void タップすると回らずに選ばれる()
        {
            Start(Place("a", Chair, 2, 2));
            var before = controller.Layout;

            Tap("a");

            Assert.That(controller.SelectedId, Is.EqualTo("a"));
            Assert.That(controller.Layout, Is.SameAs(before));
        }

        [Test]
        public void 別の家具をタップすると回らずに選び直す()
        {
            Start(Place("a", Chair, 2, 2), Place("b", Chair, 2, 4));
            Tap("a");

            Tap("b");

            Assert.That(controller.SelectedId, Is.EqualTo("b"));
            Assert.That(controller.Layout.Placements.Select(item => item.Rotation), Is.All.EqualTo(Rotation.Deg0));
        }

        [Test]
        public void 家具の無い所をタップすると選ぶのをやめる()
        {
            Start(Place("a", Chair, 2, 2));
            Tap("a");

            controller.TapEmpty();

            Assert.That(controller.SelectedId, Is.Null);
        }

        [Test]
        public void 動かしても選んでいるものは変わらない()
        {
            Start(Place("a", Chair, 2, 2), Place("b", Chair, 2, 4));
            Tap("a");

            StartDragging("b");
            controller.Drop();

            Assert.That(controller.SelectedId, Is.EqualTo("a"));
        }

        [Test]
        public void 選んだ家具だけ色が変わる()
        {
            Start(Place("a", Chair, 2, 2), Place("b", Chair, 2, 4));
            Tap("a");

            controller.PaintSelected("black");

            Assert.That(controller.Layout.Get("a").Color, Is.SameAs(Black));
            Assert.That(controller.Layout.Get("b").Color, Is.SameAs(White));
            Assert.That(controller.SelectedId, Is.EqualTo("a"));
        }

        [Test]
        public void ボタンで回せて回せないときは知らせる()
        {
            Start(Place("a", Chair, 2, 2));
            Tap("a");
            controller.TurnSelected();
            Assert.That(controller.Layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg90));

            controller = new RoomController(Layout(new[] { "#######", "#.....#", "#.....#", "#######" }, new GridPoint(5, 1), Place("a", Rug, 2, 1)), Portrait);
            var refused = "";
            controller.TurnRefused += id => refused = id;
            Tap("a");
            controller.TurnSelected();
            Assert.That(refused, Is.EqualTo("a"));
            Assert.That(controller.Layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg0));
        }

        [Test]
        public void 小物は見ている場所の近くに足され赤くならない()
        {
            Start();
            var center = BoardSpace.ToCell(controller.Camera.Pivot);

            Assert.That(controller.AddAccessory(Plant, Plant.Limit), Is.EqualTo(AddOutcome.Added));

            var added = controller.Layout.Placements.Single();
            Assert.That(added.Position, Is.EqualTo(center));
            Assert.That(controller.Problems.HasFurniture(added.Id), Is.False);
            Assert.That(controller.SelectedId, Is.Null, "続けて足せるように、小物の一覧を出したままにする");
        }

        [Test]
        public void 小物は背の高い家具に隠れない所に足される()
        {
            Start();
            var center = BoardSpace.ToCell(controller.Camera.Pivot);
            var wall = new Furniture("wall", "棚", 1, 1, isTall: true);
            Start(Place("w", wall, center.X, center.Y + 1));
            Assert.That(AccessoryRules.Add(controller.Layout, Plant, center, Plant.Limit).Layout.Get("plant-1").Position, Is.EqualTo(center), "近さだけなら、棚の後ろに隠れる所");

            controller.AddAccessory(Plant, Plant.Limit);

            Assert.That(controller.Layout.Get("plant-1").Position, Is.Not.EqualTo(center));
            Assert.That(controller.Press(PointOf("plant-1")), Is.True);
            controller.Tap();
            Assert.That(controller.SelectedId, Is.EqualTo("plant-1"));
        }

        [Test]
        public void 上限を超えると断って配置は変わらない()
        {
            Start();
            controller.AddAccessory(Plant, Plant.Limit);
            controller.AddAccessory(Plant, Plant.Limit);
            var before = controller.Layout;

            Assert.That(controller.AddAccessory(Plant, Plant.Limit), Is.EqualTo(AddOutcome.LimitReached));
            Assert.That(controller.Layout, Is.SameAs(before));
        }

        [Test]
        public void 家具の上限より少なくしか持っていなければその数まで足せる()
        {
            Start();
            Assert.That(controller.AddAccessory(Plant, 0), Is.EqualTo(AddOutcome.LimitReached));
            Assert.That(controller.AddAccessory(Plant, 1), Is.EqualTo(AddOutcome.Added));

            Assert.That(controller.AddAccessory(Plant, 1), Is.EqualTo(AddOutcome.LimitReached));
            Assert.That(controller.Layout.Placements.Count, Is.EqualTo(1));
        }

        [Test]
        public void 置ける場所が無いと断って配置は変わらない()
        {
            controller = new RoomController(Layout(new[] { "####", "#..#", "####" }, new GridPoint(2, 1)), Portrait);
            var before = controller.Layout;

            Assert.That(controller.AddAccessory(Plant, Plant.Limit), Is.EqualTo(AddOutcome.NoSpace));
            Assert.That(controller.Layout, Is.SameAs(before));
        }

        [Test]
        public void 小物をしまうと消えて選択も外れまた足せる()
        {
            Start(Place("a", Plant, 2, 2), Place("b", Plant, 4, 4));
            Tap("a");

            controller.PutAwaySelected();

            Assert.That(controller.Layout.Placements.Select(item => item.Id), Is.EqualTo(new[] { "b" }));
            Assert.That(controller.SelectedId, Is.Null);
            Assert.That(controller.AddAccessory(Plant, Plant.Limit), Is.EqualTo(AddOutcome.Added));
        }

        [Test]
        public void 重なっていた小物をしまうと相手の赤も消える()
        {
            Start(Place("a", Plant, 2, 2), Place("b", Chair, 2, 2));
            controller.Select("a");
            Assert.That(controller.Problems.HasFurniture("b"), Is.True);

            controller.PutAwaySelected();

            Assert.That(controller.Problems.HasFurniture("b"), Is.False);
        }

        [Test]
        public void 指で触れている間に別の指でしまっても落ちない()
        {
            Start(Place("a", Plant, 2, 2));
            controller.Select("a");
            controller.Press(PointOf("a"));

            controller.PutAwaySelected();
            controller.DragTo(new Vector2(600f, 1300f));
            controller.Drop();
            controller.Tap();

            Assert.That(controller.Layout.Placements, Is.Empty);
        }

        [Test]
        public void 動かしている間に色を変えたらあとで打ち切られても色は残る()
        {
            Start(Place("a", Plant, 2, 2));
            controller.Select("a");
            StartDragging("a");

            controller.PaintSelected("black");
            controller.CancelDrag();

            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.Layout.Get("a").Color, Is.SameAs(Black));
        }

        [Test]
        public void 動かしている間に小物を足したらあとで打ち切られても残る()
        {
            Start(Place("a", Chair, 2, 2));
            StartDragging("a");

            controller.AddAccessory(Plant, Plant.Limit);
            controller.CancelDrag();

            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.Layout.Placements.Count, Is.EqualTo(2));
        }

        [Test]
        public void 動かしている間にボタンで回したらあとで打ち切られても回ったまま()
        {
            Start(Place("a", Chair, 2, 2));
            controller.Select("a");
            StartDragging("a");

            controller.TurnSelected();
            controller.CancelDrag();

            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.Layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg90));
        }

        [Test]
        public void 動かしている間に最初に戻してもあとで打ち切られて元の配置に戻らない()
        {
            Start(Place("a", Chair, 2, 2));
            var initial = controller.Layout;
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");
            StartDragging("a");

            controller.Reset(initial);
            controller.CancelDrag();

            Assert.That(controller.Layout.Placements.Select(item => (item.Id, item.Position)), Is.EqualTo(new[] { ("a", new GridPoint(2, 2)) }));
            Assert.That(controller.SelectedId, Is.Null);
            Assert.That(controller.DraggedId, Is.Null);
        }

        [Test]
        public void 最初に戻しても雰囲気は変わらず選んだ色と配置は戻る()
        {
            Start(Place("a", Chair, 2, 2));
            var initial = controller.Layout;
            controller.ChangeStyle(Dark);
            controller.Select("a");
            controller.PaintSelected("white");
            controller.TurnSelected();
            controller.AddAccessory(Plant, Plant.Limit);

            controller.Reset(initial);

            Assert.That(controller.Layout.Style, Is.SameAs(Dark));
            var chair = controller.Layout.Placements.Single();
            Assert.That((chair.Position, chair.Rotation), Is.EqualTo((new GridPoint(2, 2), Rotation.Deg0)));
            Assert.That(chair.Color, Is.SameAs(Black), "雰囲気に合う色に戻る");
            Assert.That(chair.IsPainted, Is.False);
        }

        [Test]
        public void 何も選んでいなければ色もしまうも回すも何もしない()
        {
            Start(Place("a", Plant, 2, 2));
            var before = controller.Layout;

            controller.PaintSelected("black");
            controller.TurnSelected();
            controller.PutAwaySelected();

            Assert.That(controller.Layout, Is.SameAs(before));
        }

        [Test]
        public void 雰囲気を変えても配置と視点と選んだ家具は変わらない()
        {
            Start(Place("a", Chair, 2, 2), Place("b", Chair, 2, 4));
            Tap("a");
            controller.PaintSelected("white");
            var (camera, problems) = (controller.Camera, controller.Problems);

            controller.ChangeStyle(Dark);

            Assert.That(controller.SelectedId, Is.EqualTo("a"));
            Assert.That(controller.Camera, Is.SameAs(camera));
            Assert.That(controller.Problems, Is.SameAs(problems));
            Assert.That(controller.Layout.Get("a").Color, Is.SameAs(White), "選んだ色は残る");
            Assert.That(controller.Layout.Get("b").Color, Is.SameAs(Black));
        }

        [Test]
        public void 動かしている途中で雰囲気を変えるとその場に置いて続きは動かさない()
        {
            Start(Place("a", Chair, 2, 2));
            StartDragging("a");
            var position = controller.Layout.Get("a").Position;

            controller.ChangeStyle(Dark);
            controller.DragTo(PointOf("a") + new Vector2(-300f, 0f));
            controller.CancelDrag();

            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.Layout.Get("a").Position, Is.EqualTo(position));
            Assert.That(controller.Layout.Style, Is.SameAs(Dark), "指を離しても前の雰囲気に戻らない");
        }

        [Test]
        public void 別の部屋を開くと触れていた家具を放し配置と印を入れ替える()
        {
            Start(Place("a", Chair, 2, 2));
            controller.Select("a");
            StartDragging("a");
            var other = Layout(Place("b", Chair, 1, 1), Place("c", Chair, 1, 1));

            controller.Open(other);
            controller.DragTo(Vector2.zero);

            Assert.That(controller.Layout, Is.SameAs(other));
            Assert.That(controller.SelectedId, Is.Null);
            Assert.That(controller.DraggedId, Is.Null);
            Assert.That(controller.Problems, Is.Not.Null);
        }

        [Test]
        public void 今と同じ雰囲気を選んでも何も変わらない()
        {
            Start(Place("a", Chair, 2, 2));
            controller.ChangeStyle(Dark);
            var before = controller.Layout;

            controller.ChangeStyle(Dark);

            Assert.That(controller.Layout, Is.SameAs(before));
        }

        private void Start(params PlacedFurniture[] placements) => controller = new RoomController(Layout(placements), Portrait);

        private void Tap(string id)
        {
            Assert.That(controller.Press(PointOf(id)), Is.True);
            controller.Tap();
        }

        private void StartDragging(string id)
        {
            var start = PointOf(id);
            Assert.That(controller.Press(start), Is.True);
            controller.DragTo(start + new Vector2(200f, 0f));
            Assert.That(controller.DraggedId, Is.EqualTo(id));
        }

        private Vector2 PointOf(string id)
        {
            var item = controller.Layout.Get(id);
            return ToScreen(controller.Camera, BoardSpace.CenterOf(item.Footprint) + Vector3.up * FurnitureShape.HeightOf(item.Furniture), Portrait);
        }
    }
}
