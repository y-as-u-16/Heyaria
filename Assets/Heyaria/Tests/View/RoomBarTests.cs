using System.Collections;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class RoomBarTests
    {
        private RenderTexture screen;
        private PanelSettings settings;
        private GameObject gameObject;
        private VisualElement root;
        private int resets;
        private int shares;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var source = AssetDatabase.FindAssets("t:PanelSettings", new[] { "Assets/Heyaria" }).Select(AssetDatabase.GUIDToAssetPath).Single();
            screen = new RenderTexture(1206, 2622, 24);
            settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(source));
            settings.targetTexture = screen;
            gameObject = new GameObject("RoomBar");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
            resets = 0;
            shares = 0;
            var bar = new RoomBar(root, new Theme("test", "テストのお題"));
            bar.ResetRequested += () => resets++;
            bar.ShareRequested += () => shares++;
            yield return WaitForLayout();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameObject);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(screen);
        }

        [UnityTest]
        public IEnumerator 最初に戻すを押しただけでは戻さずやめると何も起きない()
        {
            Click("最初に戻す");
            yield return WaitForLayout();
            Assert.That(resets, Is.Zero);
            Assert.That(IsAsking(), Is.True);

            Click("やめる");
            Assert.That(resets, Is.Zero);
            Assert.That(IsAsking(), Is.False);
        }

        [UnityTest]
        public IEnumerator 確かめてから戻すを押すと一度だけ戻す()
        {
            Click("最初に戻す");
            yield return WaitForLayout();

            Click("戻す");

            Assert.That(resets, Is.EqualTo(1));
            Assert.That(IsAsking(), Is.False);
        }

        [Test]
        public void 共有を押すと一度だけ知らせる()
        {
            Click("共有");

            Assert.That(shares, Is.EqualTo(1));
            Assert.That(resets, Is.Zero);
        }

        [Test]
        public void お題の枠に触れても後ろの家具に届かない()
        {
            Assert.That(root.Q(className: "bar-theme").pickingMode, Is.EqualTo(PickingMode.Position));
        }

        private static IEnumerator WaitForLayout()
        {
            for (var i = 0; i < 3; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
        }

        private bool IsAsking() => !root.Q(className: "confirm").ClassListContains("hidden");

        private void Click(string text)
        {
            var button = root.Query<Label>(className: "decor-button").Where(label => label.text == text).First();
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
