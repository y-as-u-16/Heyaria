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
        private int themePresses;
        private RoomBar bar;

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
            themePresses = 0;
            bar = new RoomBar(root);
            bar.Show(new Theme("test", "テストのお題"));
            bar.ThemePressed += () => themePresses++;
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

        [Test]
        public void お題を押すと一度だけ知らせる()
        {
            Click(root.Q(className: "bar-theme"));

            Assert.That(themePresses, Is.EqualTo(1));
            Assert.That(shares + resets, Is.Zero);
        }

        [Test]
        public void 雰囲気を変えるとお題の名前も変わる()
        {
            Assert.That(root.Q<Label>(className: "bar-theme-name").text, Is.EqualTo("テストのお題"));

            bar.Show(new Theme("other", "別のお題"));

            Assert.That(root.Q<Label>(className: "bar-theme-name").text, Is.EqualTo("別のお題"));
        }

        [UnityTest]
        public IEnumerator 中から見ている間は戻るボタンだけになる()
        {
            var entered = 0;
            var left = 0;
            bar.EnterRequested += () => entered++;
            bar.LeaveRequested += () => left++;
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "中から見る", "最初に戻す", "i" }));

            Click("中から見る");
            bar.ShowInside(true);
            yield return WaitForLayout();
            Assert.That(entered, Is.EqualTo(1));
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "上から見る" }));
            Assert.That(root.Q(className: "bar-theme").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

            Click("上から見る");
            bar.ShowInside(false);
            yield return WaitForLayout();
            Assert.That(left, Is.EqualTo(1));
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "中から見る", "最初に戻す", "i" }));
        }

        [UnityTest]
        public IEnumerator 中から見られない雰囲気では入口を出さない()
        {
            bar.AllowEntering(false);
            yield return WaitForLayout();

            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "最初に戻す", "i" }));
        }

        [UnityTest]
        public IEnumerator 小さい縦向きの画面でもボタンの列が部屋に重ならない()
        {
            // iPhone SE の縦向きは余白が無く、部屋の奥の壁が上から 180 の所に見える
            bar.Arrange(Vector4.zero, false);
            yield return WaitForLayout();

            var buttons = root.Q(className: "bar-actions").Query<Label>(className: "decor-button").ToList();
            var info = buttons.Single(button => button.text == "i");
            var reset = buttons.Single(button => button.text == "最初に戻す");
            Assert.That(buttons.Max(button => button.worldBound.yMax), Is.LessThan(180f));
            Assert.That(info.worldBound.xMax, Is.LessThanOrEqualTo(reset.worldBound.xMin));
            Assert.That(info.worldBound.width, Is.EqualTo(48f).Within(0.5f));
            Assert.That(info.worldBound.yMin, Is.GreaterThan(root.Q(className: "bar-theme").worldBound.yMax));
        }

        private static IEnumerator WaitForLayout()
        {
            for (var i = 0; i < 3; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
        }

        private string[] ShownButtons()
        {
            return root.Q(className: "bar-buttons").Query<Label>(className: "decor-button").Where(button => button.worldBound.height > 1f).ToList().Select(button => button.text).ToArray();
        }

        private bool IsAsking() => !root.Q(className: "confirm").ClassListContains("hidden");

        private void Click(string text) => Click(root.Query<Label>(className: "decor-button").Where(label => label.text == text).First());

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
