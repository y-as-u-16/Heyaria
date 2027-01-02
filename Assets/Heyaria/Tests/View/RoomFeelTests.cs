using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>操作したときに、どの音と振動が出るか。</summary>
    public class RoomFeelTests
    {
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 1);
        private static readonly Furniture SoftSofa = new Furniture("soft-sofa", "ソファ", 3, 1, isSoft: true);

        private FeelSettings settings;
        private Recorder played;
        private RoomFeel feel;
        private RoomController controller;

        [SetUp]
        public void SetUp()
        {
            settings = new FeelSettings(nameof(RoomFeelTests));
            settings.Forget();
            played = new Recorder();
            feel = new RoomFeel(played, played, settings);
        }

        [TearDown]
        public void TearDown() => settings.Forget();

        [Test]
        public void 持ち上げて置くと材質に合う音がして置いたときだけ振動する()
        {
            Start(Layout(Place("wood", Box, 2, 2), Place("cloth", SoftSofa, 3, 4)));

            Drag("wood", 1);
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Lift, SoundKind.PlaceWood }));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Place }));

            played.Clear();
            Drag("cloth", 1);
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Lift, SoundKind.PlaceCloth }));
        }

        [Test]
        public void 動かしている途中では持ち上げる音を一度だけ鳴らす()
        {
            Start(Layout(Place("a", Box, 2, 2)));

            controller.Press(ScreenPointOf("a"));
            for (var i = 0; i < 5; i++) controller.DragTo(ScreenPointOf("a") + new Vector2(60f * i, 0f));

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Lift }));
            Assert.That(played.Taps, Is.Empty);
        }

        [Test]
        public void 赤くなる場所で離すと置けない音と振動になる()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 2)));

            Drag("a", 2);

            Assert.That(controller.Problems.HasFurniture("a"), Is.True);
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Lift, SoundKind.Refuse }));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Refuse }));
        }

        [Test]
        public void ほかの家具が赤くても離した家具が置けていれば置く音になる()
        {
            Start(Layout(Place("a", Box, 2, 2), Place("b", Box, 4, 4), Place("c", Box, 4, 4)));

            Drag("a", 1);

            Assert.That(played.Sounds.Last(), Is.EqualTo(SoundKind.PlaceWood));
        }

        [Test]
        public void 戻したときとやり直したときに音と振動を出す()
        {
            Start(Layout(Place("a", Box, 2, 2)));
            Drag("a", 1);
            played.Clear();

            controller.Undo();
            controller.Redo();
            controller.Redo();

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Turn, SoundKind.Turn }));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Place, HapticKind.Place }));
        }

        [Test]
        public void 途中で打ち切られたり別のボタンで手が離れたりしたら置く音を鳴らさない()
        {
            Start(Layout(Place("a", Box, 2, 2)));

            Hold("a", 1);
            controller.CancelDrag();
            Hold("a", 1);
            controller.Rest();
            controller.Drop();

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Lift, SoundKind.Lift }));
            Assert.That(played.Taps, Is.Empty);
        }

        [Test]
        public void 回せたら回す音で回せなければ置けない音になる()
        {
            Start(Layout(Place("a", Sofa, 2, 2)));
            controller.Select("a");
            controller.TurnSelected();
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Turn }));
            Assert.That(played.Taps, Is.Empty);

            played.Clear();
            Start(Layout(new[] { "#######", "#.....#", "#.....#", "#######" }, new GridPoint(5, 1), Place("a", Rug, 2, 1)));
            controller.Select("a");
            controller.TurnSelected();
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Refuse }));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Refuse }));
        }

        [Test]
        public void 小物を足すと置く音がして上限なら置けない音になる()
        {
            Start(Layout());

            controller.AddAccessory(Plant, Plant.Limit);
            controller.AddAccessory(Plant, Plant.Limit);

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.PlaceWood, SoundKind.Refuse }));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Place, HapticKind.Refuse }));
        }

        [Test]
        public void 触れただけや色替えや部屋の入れ替えでは鳴らさない()
        {
            var layout = Layout(Place("a", Box, 2, 2));
            Start(layout);

            controller.Press(ScreenPointOf("a"));
            controller.Tap();
            controller.TapEmpty();
            controller.Reset(layout);
            controller.Open(layout);

            Assert.That(played.Sounds, Is.Empty);
            Assert.That(played.Taps, Is.Empty);
        }

        [UnityTest]
        public IEnumerator 部屋と希望とメニューの出来事がすべて届く()
        {
            using var stage = new UiStage();
            var room = new GameObject("Room");
            var guide = new RequestGuide(stage.Root, null, null, room.transform);
            try
            {
                var menu = new RoomMenu(stage.Root, settings);
                controller = new RoomController(Layout(), Portrait);
                feel.Listen(controller, guide, menu);

                controller.AddAccessory(Plant, Plant.Limit);
                Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.PlaceWood }));

                guide.Show(SampleRoom.Requests[0], SampleRoom.Layout);
                guide.Follow(SampleRoom.ReadyForHaru, false, false);
                Assert.That(played.Sounds.Last(), Is.EqualTo(SoundKind.Wish));

                played.Clear();
                settings.Set(Feel.Sound, false);
                menu.Show();
                yield return UiStage.WaitForLayout();
                UiStage.Click(UnityEngine.UIElements.UQueryExtensions.Q(stage.Root, className: "menu-switch"));
                Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.PlaceWood }), "入れ直した音を試しに出す");
            }
            finally
            {
                guide.Dispose();
                Object.DestroyImmediate(room);
            }
        }

        [Test]
        public void 大きい家具ほど低い音で置かれる()
        {
            var small = RoomFeel.PitchOf(Box);
            var large = RoomFeel.PitchOf(new Furniture("table", "テーブル", 4, 4));
            var huge = RoomFeel.PitchOf(new Furniture("stage", "舞台", 50, 50));

            Assert.That(small, Is.GreaterThan(RoomFeel.PitchOf(Sofa)));
            Assert.That(RoomFeel.PitchOf(Sofa), Is.GreaterThan(large));
            Assert.That(huge, Is.EqualTo(large).And.GreaterThan(0.8f), "低くしすぎると、iPhone のスピーカーで聞こえない");
        }

        [Test]
        public void 希望がかなう音は置く音に重ならないように少し遅らせる()
        {
            feel.GrantWish();

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Wish }));
            Assert.That(played.Delays.Single(), Is.GreaterThan(0.05f));
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Wish }));
        }

        [Test]
        public void 引き渡すとお礼と新しい依頼の音が順に続く()
        {
            var mio = SampleRoom.Requests[2];
            var aoi = SampleRoom.Requests[3];

            feel.HandOver(new GiftArrival(new[] { mio }, new[] { aoi }));

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.HandOver, SoundKind.Gift, SoundKind.Opened }));
            Assert.That(played.Delays[1] - played.Delays[0], Is.GreaterThan(1f), "引き渡しの音に重ねない");
            Assert.That(played.Delays[2] - played.Delays[1], Is.GreaterThan(0.5f));
        }

        [Test]
        public void 届いたものが無ければ引き渡す音だけになる()
        {
            feel.HandOver(GiftArrival.None);
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.HandOver }));

            played.Clear();
            feel.ReceiveGifts(GiftArrival.None);
            Assert.That(played.Sounds, Is.Empty);

            feel.ReceiveGifts(new GiftArrival(new ResidentRequest[0], new[] { SampleRoom.Requests[3] }));
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Opened }));
        }

        [Test]
        public void つづきの手紙だけが届いたときも音が鳴る()
        {
            feel.ReceiveGifts(new GiftArrival(new ResidentRequest[0], new ResidentRequest[0], new[] { SampleRoom.Requests[5] }));

            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.Opened }));
        }

        [Test]
        public void 効果音と振動は別々に切れる()
        {
            settings.Set(Feel.Sound, false);
            feel.GrantWish();
            Assert.That(played.Sounds, Is.Empty);
            Assert.That(played.Taps, Has.Count.EqualTo(1));

            played.Clear();
            settings.Set(Feel.Sound, true);
            settings.Set(Feel.Haptics, false);
            feel.GrantWish();
            Assert.That(played.Sounds, Has.Count.EqualTo(1));
            Assert.That(played.Taps, Is.Empty);
        }

        [Test]
        public void 入れ直したときだけ試しに出す()
        {
            settings.Set(Feel.Sound, false);
            feel.Sample(Feel.Sound);
            Assert.That(played.Sounds, Is.Empty);

            settings.Set(Feel.Sound, true);
            feel.Sample(Feel.Sound);
            Assert.That(played.Sounds, Is.EqualTo(new[] { SoundKind.PlaceWood }));
            Assert.That(played.Taps, Is.Empty);

            feel.Sample(Feel.Haptics);
            Assert.That(played.Taps, Is.EqualTo(new[] { HapticKind.Place }));

            played.Clear();
            feel.Sample(Feel.Music);
            Assert.That(played.Sounds.Count + played.Taps.Count, Is.Zero, "曲は、入れるとそのまま流れる");
        }

        private void Start(RoomLayout layout)
        {
            controller = new RoomController(layout, Portrait);
            feel.Listen(controller);
        }

        private void Hold(string id, int cellsRight)
        {
            var to = ToScreen(controller.Camera, TopOf(id) + Vector3.right * cellsRight, Portrait);
            controller.Press(ScreenPointOf(id));
            controller.DragTo(to);
        }

        private void Drag(string id, int cellsRight)
        {
            Hold(id, cellsRight);
            controller.Drop();
        }

        private Vector2 ScreenPointOf(string id) => ToScreen(controller.Camera, TopOf(id), Portrait);

        private Vector3 TopOf(string id)
        {
            var item = controller.Layout.Get(id);
            return BoardSpace.CenterOf(item.Footprint) + Vector3.up * FurnitureShape.HeightOf(item.Furniture);
        }

        private sealed class Recorder : ISounds, IHaptics
        {
            public List<SoundKind> Sounds { get; } = new List<SoundKind>();

            public List<float> Delays { get; } = new List<float>();

            public List<HapticKind> Taps { get; } = new List<HapticKind>();

            public void Play(SoundKind kind, float pitch = 1f, float delay = 0f)
            {
                Sounds.Add(kind);
                Delays.Add(delay);
            }

            public void Play(HapticKind kind) => Taps.Add(kind);

            public void Clear()
            {
                Sounds.Clear();
                Delays.Clear();
                Taps.Clear();
            }
        }
    }
}
