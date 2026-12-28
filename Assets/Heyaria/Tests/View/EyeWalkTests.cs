using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class EyeWalkTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Furniture Fridge = new Furniture("fridge", "冷蔵庫", 1, 1, isTall: true);

        [Test]
        public void 初めは入口に立ち見通しのよい方を向く()
        {
            var walk = Enter(ViewTestRooms.Layout(new[] { "########", "#......#", "########" }, new GridPoint(6, 1)));

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(1.5f, 1.5f)));
            Assert.That(walk.Camera.Yaw, Is.EqualTo(90f));
        }

        [Test]
        public void 入口が家具でふさがっていれば近くの床に立つ()
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("sofa", ViewTestRooms.Sofa, 1, 1));

            Assert.That(Enter(layout).Camera.Spot, Is.EqualTo(new Vector2(1.5f, 2.5f)));
        }

        [Test]
        public void 床がすべて家具で埋まっていれば入れない()
        {
            var layout = ViewTestRooms.Layout(new[] { "#####", "#...#", "#####" }, new GridPoint(3, 1), ViewTestRooms.Place("sofa", ViewTestRooms.Sofa, 1, 1));

            Assert.That(EyeWalk.TryEnter(layout, ViewTestRooms.Portrait, null, out var walk), Is.False);
            Assert.That(walk, Is.Null);
        }

        [Test]
        public void もう一度入ると前に見ていた場所と向きから始まる()
        {
            var layout = ViewTestRooms.Layout();
            var last = new EyeCamera(new Vector2(3.4f, 3.6f), 200f, ViewTestRooms.Portrait).Looked(new Vector2(0f, 300f));

            EyeWalk.TryEnter(layout, ViewTestRooms.Landscape, last, out var walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(last.Spot));
            Assert.That(walk.Camera.Rotation, Is.EqualTo(last.Rotation));
        }

        [Test]
        public void 前に立っていた場所に家具を置いたら近くの床に立つ()
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("box", ViewTestRooms.Box, 3, 3));
            var last = new EyeCamera(new Vector2(3.5f, 3.6f), 200f, ViewTestRooms.Portrait);

            EyeWalk.TryEnter(layout, ViewTestRooms.Portrait, last, out var walk);

            Assert.That(DistanceToBlocked(new Strolling(layout), walk.Camera.Spot), Is.GreaterThanOrEqualTo(StrollPath.Clearance));
            Assert.That(Vector2.Distance(walk.Camera.Spot, last.Spot), Is.LessThan(1.5f));
            Assert.That(walk.Camera.Yaw, Is.EqualTo(200f));
        }

        [Test]
        public void 床をタップするとそのマスまで歩いて止まる()
        {
            var walk = Enter(ViewTestRooms.Layout(), 135f);

            TapAt(walk, new Vector3(4.6f, 0f, -4.4f));
            Assert.That(walk.IsWalking, Is.True);
            var before = walk.Camera.Rotation;
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(4.5f, 4.5f)));
            Assert.That(walk.Camera.Rotation, Is.EqualTo(before), "歩いても向きは変わらない");
        }

        [Test]
        public void 家具をタップするとその手前まで歩く()
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("box", ViewTestRooms.Box, 4, 1));
            var walk = Enter(layout, 90f);

            TapAt(walk, new Vector3(4f, 1f, -1.5f));
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(3.5f, 1.5f)));
        }

        [Test]
        public void 壁をタップしても歩かず向こうの床が透けて選ばれることもない()
        {
            var layout = ViewTestRooms.Layout(new[] { "#######", "#..#..#", "#..#..#", "#.....#", "#######" }, new GridPoint(5, 1));
            var walk = Enter(layout, 90f);

            TapAt(walk, new Vector3(5.5f, 0f, -1.5f));

            Assert.That(walk.IsWalking, Is.False);
        }

        [Test]
        public void 玄関のドアをタップしても歩かない()
        {
            var walk = Enter(ViewTestRooms.Layout(new[] { "#####", "#...#", "#...#", "#...#" }, new GridPoint(3, 1)), 180f);

            TapAt(walk, new Vector3(1.5f, 0f, -6f));

            Assert.That(walk.IsWalking, Is.False);
        }

        [Test]
        public void 壁ぎわの家具をタップするとその手前まで歩く()
        {
            var walk = Enter(ViewTestRooms.Layout(ViewTestRooms.Place("box", ViewTestRooms.Box, 6, 1)), 90f);

            TapAt(walk, new Vector3(6f, 1f, -1.5f));
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(5.5f, 1.5f)));
        }

        [Test]
        public void 背の高い家具は目の高さより上をタップしても少し手前まで歩く()
        {
            var walk = Enter(ViewTestRooms.Layout(ViewTestRooms.Place("fridge", Fridge, 6, 1)), 90f);

            TapAt(walk, new Vector3(6f, EyeCamera.Height + 0.2f, -1.5f));
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(3.5f, 1.5f)));
        }

        [Test]
        public void 背の高い家具の近くにいるときはタップしても寄らない()
        {
            var walk = Enter(ViewTestRooms.Layout(ViewTestRooms.Place("fridge", Fridge, 3, 1)), 90f);

            TapAt(walk, new Vector3(3f, 2f, -1.5f));

            Assert.That(walk.IsWalking, Is.False);
        }

        [Test]
        public void 背の高い家具の手前に低い家具があっても回り込んで寄らない()
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("fridge", Fridge, 6, 1), ViewTestRooms.Place("near", ViewTestRooms.Box, 2, 1), ViewTestRooms.Place("far", ViewTestRooms.Box, 3, 1));
            var walk = Enter(layout, 90f);

            TapAt(walk, new Vector3(6f, EyeCamera.Height + 0.2f, -1.5f));
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(1.5f, 1.5f)));
        }

        [Test]
        public void 歩いている途中に壁をタップしても元の行き先まで歩く()
        {
            var walk = Enter(ViewTestRooms.Layout(), 90f);
            TapAt(walk, new Vector3(5.5f, 0f, -1.5f));
            for (var i = 0; i < 20; i++) walk.Advance(Frame);

            TapAt(walk, new Vector3(7f, 2f, -1.5f));
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(5.5f, 1.5f)));
        }

        [Test]
        public void 天井をタップしても歩かない()
        {
            var layout = ViewTestRooms.Layout();
            // 後ろにも歩ける床がある所に立ち、線を逆向きに伸ばした床へ歩かないことを確かめる
            var middle = new EyeCamera(new Vector2(4.5f, 3.5f), 135f, ViewTestRooms.Portrait);
            Assert.That(EyeWalk.TryEnter(layout, ViewTestRooms.Portrait, middle, out var walk), Is.True);
            walk.Orbit(new Vector2(0f, -100000f));

            walk.Press(ViewTestRooms.Portrait / 2f);
            walk.TapEmpty();

            Assert.That(walk.IsWalking, Is.False);
        }

        [Test]
        public void 家具の上で触れても家具は動かさず見回せる()
        {
            var layout = ViewTestRooms.Layout(ViewTestRooms.Place("box", ViewTestRooms.Box, 4, 1));
            var walk = Enter(layout, 90f);

            Assert.That(walk.Press(ViewTestRooms.Portrait / 2f), Is.False);
        }

        [Test]
        public void 歩いている途中で別の床をタップすると行き先が変わる()
        {
            var walk = Enter(ViewTestRooms.Layout(), 135f);
            TapAt(walk, new Vector3(6.5f, 0f, -5.5f));
            for (var i = 0; i < 20; i++) walk.Advance(Frame);

            TapAt(walk, new Vector3(5.5f, 0f, -3.5f));
            while (walk.IsWalking)
            {
                walk.Advance(Frame);
                Assert.That(walk.Camera.Spot.y, Is.LessThan(3.51f), "前の行き先へは向かわない");
            }

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(5.5f, 3.5f)));
        }

        [Test]
        public void フレームが長く止まっても行き過ぎない()
        {
            var layout = SampleRoom.Layout;
            var walk = Enter(layout);
            TapAt(walk, new Vector3(4.5f, 0f, -9.5f));
            Assert.That(walk.IsWalking, Is.True);

            walk.Advance(30f);

            Assert.That(DistanceToBlocked(new Strolling(layout), walk.Camera.Spot), Is.GreaterThanOrEqualTo(StrollPath.Clearance - 0.01f));
        }

        [Test]
        public void 画面を回すと画角が変わりタップした床へ歩ける()
        {
            var walk = Enter(ViewTestRooms.Layout(), 135f);

            walk.Resize(ViewTestRooms.Landscape);
            TapAt(walk, new Vector3(4.6f, 0f, -4.4f), ViewTestRooms.Landscape);
            WalkOut(walk);

            Assert.That(walk.Camera.FieldOfView, Is.LessThan(new EyeCamera(Vector2.one, 0f, ViewTestRooms.Portrait).FieldOfView));
            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(4.5f, 4.5f)));
        }

        [Test]
        public void 歩きながら見回しても行き先に着く()
        {
            var walk = Enter(ViewTestRooms.Layout(), 135f);
            TapAt(walk, new Vector3(4.6f, 0f, -4.4f));

            walk.Advance(Frame);
            walk.Orbit(new Vector2(200f, 0f));
            var looked = walk.Camera.Rotation;
            WalkOut(walk);

            Assert.That(walk.Camera.Spot, Is.EqualTo(new Vector2(4.5f, 4.5f)));
            Assert.That(walk.Camera.Rotation, Is.EqualTo(looked));
        }

        [Test]
        public void 部屋のどこからどこへ歩いても壁や家具に入らず行き先に着く()
        {
            const float step = 0.1f;
            var layout = SampleRoom.Layout;
            var strolling = new Strolling(layout);
            var map = layout.Room.Map;
            var stands = new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells().Where(strolling.CanStandAt).ToList();
            foreach (var from in stands)
            {
                foreach (var to in stands)
                {
                    var spot = StrollPath.CenterOf(from);
                    foreach (var point in StrollPath.Find(strolling, spot, StrollPath.CenterOf(to)))
                    {
                        // 道を作る計算を答え合わせに使うと、計算の間違いに気づけない
                        for (var walked = 0f; walked < Vector2.Distance(spot, point); walked += step)
                        {
                            var passing = Vector2.MoveTowards(spot, point, walked);
                            var distance = DistanceToBlocked(strolling, passing);
                            if (distance < StrollPath.Clearance - 0.01f) Assert.Fail($"{from} から {to} の途中の {passing} は、壁か家具まで {distance}");
                        }

                        spot = point;
                    }

                    var isReachable = strolling.FindRoute(from, to.X + 0.5, to.Y + 0.5).LastOrDefault().Equals(to);
                    if (isReachable && spot != StrollPath.CenterOf(to)) Assert.Fail($"{from} から {to} に着かない");
                }
            }
        }

        [TestCase(1.5f, 1.5f, 5.5f, 1.5f, false, TestName = "まっすぐ進むと家具に当たる")]
        [TestCase(2.71f, 1.5f, 2.71f, 1.5f, false, TestName = "家具に近すぎる")]
        [TestCase(2.69f, 1.5f, 2.69f, 1.5f, true, TestName = "家具から少し離れている")]
        [TestCase(2.5f, 1.5f, 3.5f, 2.5f, false, TestName = "斜めに進むと家具の角をかすめる")]
        [TestCase(1.5f, 2.5f, 6.5f, 2.5f, true, TestName = "家具の横を通り抜ける")]
        [TestCase(1.5f, 1.5f, 1.5f, -2.5f, false, TestName = "壁の外へは出られない")]
        public void 線が壁と家具から離れているかを見分ける(float fromX, float fromY, float toX, float toY, bool expected)
        {
            var strolling = new Strolling(ViewTestRooms.Layout(ViewTestRooms.Place("box", ViewTestRooms.Box, 3, 1)));

            Assert.That(StrollPath.IsClear(strolling, new Vector2(fromX, fromY), new Vector2(toX, toY)), Is.EqualTo(expected));
        }

        [Test]
        public void 障害物が無ければ曲がらずにまっすぐ歩く()
        {
            var strolling = new Strolling(ViewTestRooms.Layout());

            Assert.That(StrollPath.Find(strolling, new Vector2(1.5f, 1.5f), new Vector2(6.5f, 4.5f)), Is.EqualTo(new[] { new Vector2(6.5f, 4.5f) }));
        }

        private static EyeWalk Enter(RoomLayout layout)
        {
            Assert.That(EyeWalk.TryEnter(layout, ViewTestRooms.Portrait, null, out var walk), Is.True);
            return walk;
        }

        /// <summary>入口に、決めた向きで立つ。</summary>
        private static EyeWalk Enter(RoomLayout layout, float yaw)
        {
            var camera = new EyeCamera(StrollPath.CenterOf(layout.Room.Entrance), yaw, ViewTestRooms.Portrait);
            Assert.That(EyeWalk.TryEnter(layout, ViewTestRooms.Portrait, camera, out var walk), Is.True);
            return walk;
        }

        /// <summary>いちばん近い、立てないマスまでの距離。</summary>
        private static float DistanceToBlocked(Strolling strolling, Vector2 spot)
        {
            var nearest = float.MaxValue;
            for (var y = Mathf.FloorToInt(spot.y) - 1; y <= Mathf.FloorToInt(spot.y) + 1; y++)
            {
                for (var x = Mathf.FloorToInt(spot.x) - 1; x <= Mathf.FloorToInt(spot.x) + 1; x++)
                {
                    if (strolling.CanStandAt(new GridPoint(x, y))) continue;
                    var closest = new Vector2(Mathf.Clamp(spot.x, x, x + 1f), Mathf.Clamp(spot.y, y, y + 1f));
                    nearest = Mathf.Min(nearest, Vector2.Distance(spot, closest));
                }
            }

            return nearest;
        }

        private static void TapAt(EyeWalk walk, Vector3 point) => TapAt(walk, point, ViewTestRooms.Portrait);

        private static void TapAt(EyeWalk walk, Vector3 point, Vector2 screen)
        {
            var camera = walk.Camera;
            var local = Quaternion.Inverse(camera.Rotation) * (point - camera.Position);
            var slope = Mathf.Tan(camera.FieldOfView * Mathf.Deg2Rad / 2f);
            var x = local.x / local.z / (slope * screen.x / screen.y);
            var y = local.y / local.z / slope;
            walk.Press(new Vector2((x + 1f) / 2f * screen.x, (y + 1f) / 2f * screen.y));
            walk.TapEmpty();
        }

        private static void WalkOut(EyeWalk walk)
        {
            for (var i = 0; i < 3000 && walk.IsWalking; i++) walk.Advance(Frame);
            Assert.That(walk.IsWalking, Is.False, "いつまでも着かない");
        }
    }
}
