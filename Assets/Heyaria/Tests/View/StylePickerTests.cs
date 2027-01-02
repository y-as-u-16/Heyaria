using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class StylePickerTests
    {
        private static readonly RoomStyle Bright = new RoomStyle("bright", "北欧風", new Theme("a", "明るい北欧のひとり暮らし"), new Dictionary<string, FurnitureColor>());
        private static readonly RoomStyle Calm = new RoomStyle("calm", "ホテル風", new Theme("b", "ホテルのような落ち着く部屋"), new Dictionary<string, FurnitureColor>());
        private static readonly RoomStyle Old = new RoomStyle("old", "クラシック", new Theme("c", "古い洋館のような優雅な部屋"), new Dictionary<string, FurnitureColor>());

        // 横向きの iPhone SE・13 mini・17 Pro と、縦向きの SE・17 Pro。余白は切り欠きとホームバー
        private static readonly (Vector2Int Size, Vector4 Insets)[] Screens =
        {
            (new Vector2Int(667, 375), Vector4.zero),
            (new Vector2Int(812, 375), new Vector4(50f, 21f, 50f, 0f)),
            (new Vector2Int(874, 402), new Vector4(62f, 21f, 62f, 0f)),
            (new Vector2Int(375, 667), new Vector4(0f, 0f, 0f, 20f)),
            (new Vector2Int(402, 874), new Vector4(0f, 34f, 0f, 62f)),
        };

        private RenderTexture screen;
        private PanelSettings settings;
        private GameObject gameObject;
        private VisualElement root;
        private StylePicker picker;
        private List<RoomStyle> picked;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var source = AssetDatabase.FindAssets("t:PanelSettings", new[] { "Assets/Heyaria" }).Select(AssetDatabase.GUIDToAssetPath).Single();
            screen = new RenderTexture(1206, 2622, 24);
            settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(source));
            settings.targetTexture = screen;
            gameObject = new GameObject("StylePicker");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
            picked = new List<RoomStyle>();
            picker = new StylePicker(root);
            picker.Offer(new[] { (Bright, Texture2D.whiteTexture), (Calm, (Texture2D)null), (Old, null) });
            picker.Picked += picked.Add;
            yield return WaitForLayout();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameObject);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(screen);
        }

        [Test]
        public void 開くまでは出さず閉じると消える()
        {
            Assert.That(IsShown(), Is.False);

            picker.Show();
            Assert.That(IsShown(), Is.True);

            picker.Hide();
            Assert.That(IsShown(), Is.False);
        }

        [UnityTest]
        public IEnumerator 押した雰囲気を知らせ見比べられるように開いたままにする()
        {
            picker.Show();
            yield return WaitForLayout();

            Click(root.Q("calm"));
            Click(root.Q("old"));
            Click(root.Q("bright"));

            Assert.That(picked, Is.EqualTo(new[] { Calm, Old, Bright }));
            Assert.That(IsShown(), Is.True);
        }

        [UnityTest]
        public IEnumerator バツを押すと何も選ばずに閉じる()
        {
            picker.Show();
            yield return WaitForLayout();

            Click(root.Q(className: "decor-close"));

            Assert.That(picked, Is.Empty);
            Assert.That(IsShown(), Is.False);
        }

        [Test]
        public void 今の雰囲気だけに印を付ける()
        {
            picker.Mark(Bright);
            picker.Mark(Calm);

            Assert.That(root.Q("bright").ClassListContains("chosen"), Is.False);
            Assert.That(root.Q("calm").ClassListContains("chosen"), Is.True);
        }

        [UnityTest]
        public IEnumerator どの大きさの画面でもシートと文字が収まる([ValueSource(nameof(Screens))] (Vector2Int Size, Vector4 Insets) phone)
        {
            var small = new RenderTexture(phone.Size.x, phone.Size.y, 24);
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.targetTexture = small;
            picker.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            picker.Show();
            yield return WaitForLayout();

            var area = root.panel.visualTree.worldBound;
            Assert.That(area.size, Is.EqualTo((Vector2)phone.Size));
            var sheet = root.Q(className: "style-sheet").worldBound;
            Assert.That(sheet.yMin, Is.GreaterThanOrEqualTo(phone.Insets.w));
            Assert.That(sheet.yMax, Is.LessThanOrEqualTo(area.yMax - phone.Insets.y));
            Assert.That(sheet.xMax, Is.LessThanOrEqualTo(area.xMax - phone.Insets.z));
            var cards = root.Query(className: "style-card").ToList();
            Assert.That(cards.Select(card => card.name), Is.EqualTo(new[] { "bright", "calm", "old" }));
            Assert.That(cards.Zip(cards.Skip(1), (a, b) => a.worldBound.Overlaps(b.worldBound)), Has.None.True);
            foreach (var card in cards)
            {
                Assert.That(card.worldBound.xMin, Is.GreaterThanOrEqualTo(sheet.xMin), card.name);
                Assert.That(card.worldBound.xMax, Is.LessThanOrEqualTo(sheet.xMax), card.name);
                Assert.That(card.worldBound.yMax, Is.LessThanOrEqualTo(sheet.yMax), card.name);
                foreach (var label in card.Query<Label>().ToList())
                {
                    Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(card.worldBound.xMax), label.text);
                    Assert.That(label.worldBound.yMax, Is.LessThanOrEqualTo(card.worldBound.yMax), label.text);
                }
            }

            settings.targetTexture = screen;
            Object.DestroyImmediate(small);
        }

        private static IEnumerator WaitForLayout()
        {
            for (var i = 0; i < 3; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
        }

        private bool IsShown() => !root.Q(className: "style-sheet").parent.ClassListContains("hidden");

        private static void Click(VisualElement button)
        {
            var press = new Event { type = EventType.MouseDown, mousePosition = button.worldBound.center, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(press)) Send(down, button);
            press.type = EventType.MouseUp;
            using (var up = PointerUpEvent.GetPooled(press)) Send(up, button);
        }

        private static void Send(EventBase message, VisualElement target)
        {
            message.target = target;
            target.SendEvent(message);
        }
    }
}
