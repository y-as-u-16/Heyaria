using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;
using Object = UnityEngine.Object;

namespace Heyaria.View.Tests
{
    /// <summary>引き渡したあとに、住む人が過ごす場面。</summary>
    public class ResidentSceneTests
    {
        private const float Frame = 1f / 30f;
        private static readonly Furniture WideSofa = new Furniture("sofa", "ソファ", 4, 2);
        private static readonly Furniture Bed = new Furniture("bed", "ベッド", 5, 3);
        private static readonly Vector2 Portrait = new Vector2(1206f, 2622f);
        private Transform parent;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            parent = new GameObject("Room").transform;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(parent.gameObject);
            Object.DestroyImmediate(material);
        }

        private static IEnumerable<ResidentRequest> Requests => SampleRoom.Requests;

        [TestCaseSource(nameof(Requests))]
        public void どの依頼でも二十秒までに終わり壁と家具を突き抜けない(ResidentRequest request)
        {
            var layout = request.Room == SampleRoom.LayoutB.Room ? SampleRoom.LayoutB : SampleRoom.Layout;
            var strolling = new Strolling(layout);
            var seats = StayPlanner.Plan(request, layout).SelectMany(person => person.Stays).Where(stay => stay.Item != null).Select(stay => stay.Item.Footprint).ToList();
            using var scene = Create(request, layout);

            Assert.That(scene.Seconds, Is.InRange(ResidentScene.ShortestSeconds, ResidentScene.LongestSeconds + 0.01f));
            for (var time = 0f; !scene.IsOver; time += Frame)
            {
                Assert.That(time, Is.LessThan(ResidentScene.LongestSeconds + 1f));
                foreach (var spot in scene.Spots)
                {
                    var cell = BoardSpace.ToCell(spot);
                    Assert.That(strolling.CanStandAt(cell) || seats.Any(seat => seat.Contains(cell)), Is.True, $"{time} 秒に {cell} にいる");
                }

                scene.Follow(Frame);
            }
        }

        [TestCaseSource(nameof(Requests))]
        public void 場面では挨拶としていることの言葉を1つずつ言う(ResidentRequest request)
        {
            var layout = request.Room == SampleRoom.LayoutB.Room ? SampleRoom.LayoutB : SampleRoom.Layout;
            var doing = StayPlanner.Plan(request, layout).SelectMany(person => person.Stays).Where(stay => stay.Say != null).Select(stay => stay.Say);
            using var scene = Create(request, layout);

            var heard = new List<(SpokenLine Line, float Seconds)>();
            for (; !scene.IsOver; scene.Follow(Frame))
            {
                if (scene.Saying == null) continue;
                if (heard.Count == 0 || heard.Last().Line != scene.Saying) heard.Add((scene.Saying, 0f));
                heard[heard.Count - 1] = (scene.Saying, heard.Last().Seconds + Frame);
            }

            Assert.That(heard.Select(line => line.Line.Words), Is.EquivalentTo(SpokenLine.Split(request.Greeting).Select(line => line.Words).Concat(doing)));
            Assert.That(heard.Select(line => line.Seconds), Is.All.GreaterThan(SceneWords.ShortestSeconds - 2f * Frame));
        }

        [Test]
        public void 過ごしている間にその言葉を言う()
        {
            using var scene = Create(Request(new StayWish(StayKind.Sit, WideSofa, say: "ふかふか")), Layout(Place("s", WideSofa, 2, 3)));

            Assert.That(scene.Saying.Words, Is.EqualTo("どうも"));
            while (scene.Saying?.Words != "ふかふか") scene.Follow(Frame);

            Assert.That(BoardSpace.ToCell(scene.Spots.Single()).Y, Is.InRange(3, 4), "座ってから言う");
            Assert.That(scene.Face, Is.Not.Null);
        }

        [TestCaseSource(nameof(Requests))]
        public void 終わりには顔の側から映す(ResidentRequest request)
        {
            var layout = request.Room == SampleRoom.LayoutB.Room ? SampleRoom.LayoutB : SampleRoom.Layout;
            var whole = new RoomController(layout, Portrait).WholeRoom(Portrait);
            var camera = new SceneCamera(whole, layout.Room.Map.Width);
            using var scene = Create(request, layout);

            for (; !scene.IsOver; scene.Follow(Frame)) camera.Follow(scene.Middles, whole, scene.Face, Frame);

            var middle = scene.Face.Value.Middle;
            var body = parent.Cast<Transform>().Where(child => child.name == "Resident").OrderBy(child => Vector3.Distance(HipOf(child), middle)).First();
            var toCamera = (camera.Position - middle).normalized;
            Assert.That(Vector3.Angle(body.localRotation * Vector3.back, toCamera), Is.LessThan(80f));
            Assert.That(Vector3.Angle(camera.Rotation * Vector3.forward, -toCamera), Is.LessThan(8f), "真ん中に映る");
        }

        [Test]
        public void 正面が背の高い家具でふさがっていれば斜めから映す()
        {
            var open = Layout();
            var shut = Layout(Place("t", new Furniture("tall", "棚", 1, 1, isTall: true), 4, 4));
            var middle = new Vector3(4.5f, 1f, -2.5f);

            Assert.That(FaceAngle.YawFor(open, middle, Vector3.back, null), Is.EqualTo(0f).Within(0.01f));
            Assert.That(Mathf.Abs(FaceAngle.YawFor(shut, middle, Vector3.back, null)), Is.InRange(30f, 70f));
        }

        [Test]
        public void とばすとすぐに終わる()
        {
            using var scene = Create(Request(new StayWish(StayKind.Yoga, null)), Layout());

            scene.Follow(1f);
            Assert.That(scene.IsOver, Is.False);
            scene.Skip();

            Assert.That(scene.IsOver, Is.True);
        }

        [Test]
        public void どこへも行けなくても終わり玄関に立てなければ始まらない()
        {
            using (var shut = Create(Request(new StayWish(StayKind.Sleep, Bed)), Layout(Place("a", Box, 2, 1), Place("b", Box, 1, 2))))
            {
                Assert.That(shut.Spots.Single(), Is.EqualTo(new Vector3(1.5f, 0f, -1.5f)));
                shut.Follow(ResidentScene.ShortestSeconds);
                Assert.That(shut.IsOver, Is.True);
            }

            using var blocked = Create(Request(new StayWish(StayKind.Yoga, null)), Layout(Place("a", Box, 1, 1)));
            Assert.That(blocked.IsOver, Is.True);
            Assert.That(parent.childCount, Is.Zero);
        }

        [Test]
        public void ソファの上に正面を向いて座る()
        {
            var layout = Layout(Place("s", WideSofa, 2, 3));
            using var scene = Create(Request(new StayWish(StayKind.Sit, WideSofa)), layout);

            scene.Follow(scene.Seconds - 0.1f);

            var body = Body();
            Assert.That(layout.Placements[0].Footprint.Contains(BoardSpace.ToCell(body.localPosition)), Is.True);
            Assert.That(Vector3.Angle(body.localRotation * Vector3.back, Vector3.back), Is.LessThan(1f));
        }

        [TestCase(Rotation.Deg0, -1f, 0f)]
        [TestCase(Rotation.Deg90, 0f, 1f)]
        [TestCase(Rotation.Deg180, 1f, 0f)]
        [TestCase(Rotation.Deg270, 0f, -1f)]
        public void ベッドでは枕に頭をのせてあおむけに眠る(Rotation rotation, float x, float z)
        {
            var layout = Layout(new[] { "##########", "#........#", "#........#", "#........#", "#........#", "#........#", "#........#", "#........#", "##########" }, new GridPoint(8, 7), Place("b", Bed, 3, 2, rotation));
            using var scene = Create(Request(new StayWish(StayKind.Sleep, Bed)), layout);

            var hips = new List<Vector3>();
            for (var time = Frame; time < scene.Seconds; time += Frame)
            {
                scene.Follow(Frame);
                if ((Body().localRotation * Vector3.up).y < 0.99f) hips.Add(HipOf(Body()));
            }

            var body = Body();
            Assert.That(hips, Is.All.Matches<Vector3>(hip => Vector3.Distance(hip, HipOf(body)) < 0.01f), "倒れる間、腰はベッドから動かない");
            var center = BoardSpace.CenterOf(layout.Placements[0].Footprint);
            var head = body.localPosition + body.localRotation * Vector3.up * (3.62f * body.localScale.y);
            Assert.That(Vector3.Angle(body.localRotation * Vector3.up, new Vector3(x, 0f, z)), Is.LessThan(1f), "頭は枕の側");
            Assert.That(Vector3.Angle(body.localRotation * Vector3.back, Vector3.up), Is.LessThan(1f), "顔は上");
            Assert.That(Vector3.Dot(head - center, new Vector3(x, 0f, z)), Is.InRange(1.5f, 2f), "枕の上");
            Assert.That(head.y, Is.GreaterThan(1f));
            Assert.That(Vector3.Distance(scene.Middles.Single(), HipOf(body)), Is.LessThan(0.01f), "カメラは体の真ん中を追う");
        }

        [Test]
        public void ベッドには脚を上げてから乗る()
        {
            var layout = Layout(Place("b", Bed, 2, 2));
            const float scale = 0.76f;
            var timeline = new ResidentTimeline(StayPlanner.Plan(Request(new StayWish(StayKind.Sleep, Bed)), layout).Single(), new Strolling(layout), scale);

            var end = timeline.Plan(0f, 3f);

            for (var time = 0f; time < end; time += Frame)
            {
                var moment = timeline.At(time);
                var hip = moment.Position + moment.Rotation * Vector3.up * (moment.Pose.Hip * scale);
                var isOnBed = layout.Placements[0].Footprint.Contains(BoardSpace.ToCell(hip));
                var legSlope = moment.Pose.LeftLeg.Swing - Vector3.Angle(moment.Rotation * Vector3.up, Vector3.up);
                if (isOnBed && (moment.Rotation * Vector3.up).y > 0.99f) Assert.That(legSlope, Is.GreaterThan(75f), $"{time} 秒");
            }
        }

        [Test]
        public void 二人が離れても二人とも画面に入るまで引く()
        {
            var layout = SampleRoom.LayoutB;
            var whole = new RoomController(layout, Portrait).WholeRoom(Portrait);
            var camera = new SceneCamera(whole, layout.Room.Map.Width);
            var spots = new[] { new Vector3(1.5f, 0f, -3.5f), new Vector3(layout.Room.Map.Width - 1.5f, 0f, -3.5f) };
            for (var time = 0f; time < 8f; time += Frame) camera.Follow(spots, whole, null, Frame);

            var view = new GameObject("View").AddComponent<Camera>();
            view.transform.SetParent(parent);
            view.transform.SetPositionAndRotation(camera.Position, camera.Rotation);
            view.fieldOfView = OrbitCamera.FieldOfView;
            view.aspect = Portrait.x / Portrait.y;
            foreach (var spot in spots) Assert.That(view.WorldToViewportPoint(spot).x, Is.InRange(0.02f, 0.98f));
        }

        [Test]
        public void 二人は重ならない()
        {
            foreach (var request in SampleRoom.Requests.Where(request => request.Residents.Count == 2))
            {
                using var scene = Create(request, SampleRoom.LayoutB);
                for (; !scene.IsOver; scene.Follow(Frame))
                {
                    var spots = scene.Spots.ToList();
                    if (spots.Count == 2) Assert.That(Vector3.Distance(spots[0], spots[1]), Is.GreaterThan(0.9f), request.Id);
                }
            }
        }

        [Test]
        public void 片付けると体も影も残らない()
        {
            var scene = Create(Request(new StayWish(StayKind.Dance, null)), Layout());
            Assert.That(parent.childCount, Is.EqualTo(2));

            scene.Dispose();

            Assert.That(parent.childCount, Is.Zero);
        }

        [Test]
        public void アプリの住む人にはそれぞれの見た目がある()
        {
            var names = SampleRoom.Requests.SelectMany(request => request.Residents.Count == 0 ? new[] { request.Name } : request.Residents.Select(resident => resident.Name)).Distinct().ToList();
            var looks = names.Select(ResidentLook.Of).ToList();

            Assert.That(looks, Is.Unique);
            Assert.That(looks, Has.None.SameAs(ResidentLook.Of("知らない人")));
        }

        private Transform Body() => parent.Cast<Transform>().Single(child => child.name == "Resident");

        private static Vector3 HipOf(Transform body) => body.localPosition + body.localRotation * Vector3.up * (ResidentPose.StandingHip * body.localScale.y);

        private ResidentScene Create(ResidentRequest request, RoomLayout layout)
        {
            return new ResidentScene(request, layout, look => new ResidentBody(look, material, null, material, parent));
        }

        private static ResidentRequest Request(StayWish stay)
        {
            var say = new SpeechLines(new (IReadOnlyList<Condition>, string)[] { (Array.Empty<Condition>(), "どうも") });
            var wish = new Wish("open", "床", "空ける", true, new Condition[] { new OpenFloorCondition(1, 1) }, say);
            return new ResidentRequest("test", "テスト", "題", "手紙", new[] { wish }, "どうも", "ぜんぶ", say, "では", stays: new[] { stay });
        }
    }
}
