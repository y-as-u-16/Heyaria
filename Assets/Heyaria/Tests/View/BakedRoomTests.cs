using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Heyaria.View.Tests
{
    public class BakedRoomTests
    {
        private Scene scene;
        private BakedRoom bakedRoom;

        [SetUp]
        public void SetUp()
        {
            scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Room.unity");
            bakedRoom = scene.GetRootGameObjects().Select(root => root.GetComponent<BakedRoom>()).Single(room => room != null);
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(scene);

        [Test]
        public void 焼き込んだ部屋が今の間取りと合っている()
        {
            Assert.That(bakedRoom.IsMadeFrom(SampleRoom.Layout.Room), Is.True, "間取りを変えたら、Heyaria > 部屋の見た目を作り直す を実行する");
        }

        [Test]
        public void 今の間取りなら表示する()
        {
            Assert.That(bakedRoom.TryUse(SampleRoom.Layout.Room), Is.True);
            Assert.That(bakedRoom.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void 窓や入口だけが違っても使わずに隠す()
        {
            var room = SampleRoom.Layout.Room;
            var movedGoal = new[] { new PassageGoal(room.Goals[0].Id, "窓", new[] { new GridPoint(2, 1) }), room.Goals[1] };
            var movedEntrance = room.Entrance.Offset(1, 0);

            foreach (var changed in new[]
            {
                ViewTestRooms.Layout().Room,
                new Room(room.Id, room.Name, room.Map, room.PassageWidth, room.Entrance, movedGoal),
                new Room(room.Id, room.Name, room.Map, room.PassageWidth, movedEntrance, room.Goals),
            })
            {
                Assert.That(bakedRoom.TryUse(changed), Is.False);
                Assert.That(bakedRoom.gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void 部屋の部品にメッシュとマテリアルが欠けていない()
        {
            foreach (var filter in bakedRoom.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
                Assert.That(filter.GetComponent<Renderer>().sharedMaterial, Is.Not.Null, filter.name);
            }
        }

        [Test]
        public void 見えている範囲に隠した部品を含めない()
        {
            bakedRoom.TryUse(SampleRoom.Layout.Room);
            var hidden = bakedRoom.GetComponentsInChildren<Renderer>().First(part => part.enabled);
            var before = bakedRoom.VisibleParts().Count();

            hidden.enabled = false;

            Assert.That(bakedRoom.VisibleParts().Count(), Is.EqualTo(before - 1));
        }

        [Test]
        public void 行けない窓だけ床に印を出す()
        {
            var room = SampleRoom.Layout.Room;
            var goal = room.Goals[0];
            var cover = goal.Cells.Select((cell, index) => ViewTestRooms.Place($"box-{index}", ViewTestRooms.Box, cell.X, cell.Y)).ToArray();

            bakedRoom.Show(new RoomProblems(new RoomLayout(room, cover)));

            Assert.That(MarksOf(goal), Is.Not.Empty.And.All.True);
            Assert.That(MarksOf(room.Goals[1]), Is.Not.Empty.And.All.False);

            bakedRoom.Show(new RoomProblems(new RoomLayout(room, Enumerable.Empty<PlacedFurniture>())));

            Assert.That(MarksOf(goal), Is.All.False);
        }

        [Test]
        public void 奥の壁だけが高くなる()
        {
            Settle(Quaternion.Euler(50f, 0f, 0f));

            Assert.That(HeightOf(WallNamed("North")), Is.EqualTo(1f).Within(0.01f));
            Assert.That(WallNamed("South").gameObject.activeSelf, Is.False);
            Assert.That(WallNamed("East").gameObject.activeSelf, Is.False);

            Settle(Quaternion.Euler(50f, 180f, 0f));

            Assert.That(HeightOf(WallNamed("South")), Is.EqualTo(1f).Within(0.01f));
            Assert.That(WallNamed("North").gameObject.activeSelf, Is.False);
        }

        [TestCase(0f, true)]
        [TestCase(45f, true)]
        [TestCase(-45f, true)]
        [TestCase(90f, false)]
        [TestCase(180f, false)]
        public void 北の壁は奥に見えるときだけ高くする(float yaw, bool expected)
        {
            Assert.That(BakedRoom.IsBehindRoom(Vector3.forward, Quaternion.Euler(50f, yaw, 0f)), Is.EqualTo(expected));
        }

        [Test]
        public void 真下を見ても奥の壁が決まる()
        {
            Assert.That(BakedRoom.IsBehindRoom(Vector3.forward, Quaternion.Euler(90f, 0f, 0f)), Is.True);
        }

        private static float HeightOf(Transform wall) => wall.localScale.y;

        private bool[] MarksOf(PassageGoal goal)
        {
            return bakedRoom.GetComponentsInChildren<Renderer>(true).Where(mark => mark.name.StartsWith($"Goal {goal.Id} ")).Select(mark => mark.enabled).ToArray();
        }

        private Transform WallNamed(string side) => bakedRoom.transform.Find($"Tall Walls {side}");

        private void Settle(Quaternion rotation)
        {
            for (var i = 0; i < 120; i++) bakedRoom.Follow(rotation, 1f / 60f);
        }
    }
}
