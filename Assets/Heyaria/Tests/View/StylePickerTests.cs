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
        private static readonly RoomStyle Bright = Style("bright");
        private static readonly RoomStyle Calm = Style("calm");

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
            picker = new StylePicker(root, new[] { (Bright, Texture2D.whiteTexture), (Calm, (Texture2D)null) });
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
            Click(root.Q("bright"));

            Assert.That(picked, Is.EqualTo(new[] { Calm, Bright }));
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

        private static RoomStyle Style(string id) => new RoomStyle(id, id, new Theme(id, id), new Dictionary<string, FurnitureColor>());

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
