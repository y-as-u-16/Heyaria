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
        private int shares;
        private int stylePresses;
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
            shares = 0;
            stylePresses = 0;
            bar = new RoomBar(root);
            bar.Show(new Theme("test", "テストのお題"));
            bar.StylePressed += () => stylePresses++;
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

        [Test]
        public void 共有を押すと一度だけ知らせる()
        {
            Click("共有");

            Assert.That(shares, Is.EqualTo(1));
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

            Assert.That(stylePresses, Is.EqualTo(1));
            Assert.That(shares, Is.Zero);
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
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "中から見る", "メニュー" }));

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
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "中から見る", "メニュー" }));
        }

        [UnityTest]
        public IEnumerator 中から見られない雰囲気では入口を出さない()
        {
            bar.AllowEntering(false);
            yield return WaitForLayout();

            Assert.That(ShownButtons(), Is.EqualTo(new[] { "共有", "メニュー" }));
        }

        [UnityTest]
        public IEnumerator 依頼の部屋では共有とお題の代わりに引き渡すと希望の一覧を出す()
        {
            var handOvers = 0;
            bar.HandOverRequested += () => handOvers++;
            bar.ShowRequest(true);
            bar.ShowReady(false);
            yield return WaitForLayout();

            Assert.That(ShownButtons(), Is.EqualTo(new[] { "引き渡す", "中から見る", "雰囲気", "メニュー" }));
            Assert.That(root.Q(className: "bar-theme").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Q(className: "bar-wishes").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));

            Click("雰囲気");
            Assert.That(stylePresses, Is.EqualTo(1), "飾る画面から 1 回で選べる");

            Click("引き渡す");
            Assert.That(handOvers, Is.EqualTo(1), "まだ引き渡せなくても、理由を知らせられるように押せる");
        }

        [UnityTest]
        public IEnumerator 中から見ている間は希望の一覧も隠し戻ると出す()
        {
            bar.ShowRequest(true);
            bar.ShowInside(true);
            yield return WaitForLayout();
            Assert.That(ShownButtons(), Is.EqualTo(new[] { "上から見る" }));
            Assert.That(root.Q(className: "bar-wishes").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

            bar.ShowInside(false);
            yield return WaitForLayout();
            Assert.That(root.Q(className: "bar-wishes").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Q(className: "bar-theme").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void 引き渡せるときだけボタンの色を変える()
        {
            bar.ShowReady(false);
            Assert.That(root.Query(className: "waiting").ToList(), Has.Count.EqualTo(1));

            bar.ShowReady(true);
            Assert.That(root.Query(className: "waiting").ToList(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 小さい縦向きの画面でもボタンの列が部屋に重ならない()
        {
            // iPhone SE の縦向きは余白が無く、部屋の奥の壁が上から 180 の所に見える
            bar.Arrange(Vector4.zero, false);
            yield return WaitForLayout();

            var buttons = root.Q(className: "bar-actions").Query<Label>(className: "decor-button").ToList();
            Assert.That(buttons.Max(button => button.worldBound.yMax), Is.LessThan(180f));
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
