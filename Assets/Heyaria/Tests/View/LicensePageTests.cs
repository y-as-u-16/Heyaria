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
    public class LicensePageTests
    {
        private const int Year = 2030;
        private const float PixelRounding = 0.5f;
        private const float FlickLimitSeconds = 1f;
        private const float SettleSeconds = 0.1f;
        private static readonly Vector4 Insets = new Vector4(20f, 10f, 25f, 30f);

        private RenderTexture screen;
        private PanelSettings settings;
        private GameObject gameObject;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameObject);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(screen);
        }

        [UnityTest]
        public IEnumerator ライセンスを押すと開き閉じると部屋に戻る()
        {
            var root = Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Assert.That(IsOpen(root), Is.False);

            Click(root, "ライセンス");
            yield return WaitForLayout();
            Assert.That(IsOpen(root), Is.True);

            Click(root, "×");
            yield return WaitForLayout();
            Assert.That(IsOpen(root), Is.False);
        }

        [UnityTest]
        public IEnumerator 開いている間は画面のどこに触れてもライセンスの画面が受け取る([Values(true, false)] bool isLandscape)
        {
            var root = isLandscape ? Open(2622, 1206, Shipped()) : Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var page = root.Q(className: "license");
            var area = root.panel.visualTree.worldBound;

            foreach (var x in new[] { 0.02f, 0.5f, 0.98f })
            foreach (var y in new[] { 0.02f, 0.5f, 0.98f })
            {
                var touched = root.panel.Pick(new Vector2(area.width * x, area.height * y));
                Assert.That(touched == page || page.Contains(touched), Is.True, $"({x}, {y})");
            }
        }

        [UnityTest]
        public IEnumerator 文と閉じるボタンは切り欠きを避ける([Values(true, false)] bool isLandscape)
        {
            var root = isLandscape ? Open(2622, 1206, Shipped()) : Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var area = root.panel.visualTree.worldBound;
            var close = ButtonOf(root, "×").worldBound;
            var body = root.Q<ScrollView>().worldBound;

            Assert.That(close.yMin, Is.GreaterThanOrEqualTo(area.yMin + Insets.w));
            Assert.That(close.xMax, Is.LessThanOrEqualTo(area.xMax - Insets.z));
            Assert.That(body.xMin, Is.EqualTo(area.xMin + Insets.x).Within(PixelRounding));
            Assert.That(body.yMax, Is.EqualTo(area.yMax - Insets.y).Within(PixelRounding));
        }

        [UnityTest]
        public IEnumerator 長い文は横にはみ出さず最後まで送れる([Values(true, false)] bool isLandscape)
        {
            var root = isLandscape ? Open(2622, 1206, Shipped()) : Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var body = root.Q<ScrollView>();
            var texts = body.Query<Label>().ToList();
            Assert.That(texts.Select(text => text.worldBound.xMax), Is.All.LessThanOrEqualTo(body.worldBound.xMax));
            Assert.That(texts.Last().worldBound.yMin, Is.GreaterThan(body.worldBound.yMax));

            body.scrollOffset = new Vector2(0f, body.verticalScroller.highValue);
            yield return WaitForLayout();

            Assert.That(texts.Last().worldBound.yMax, Is.LessThanOrEqualTo(body.worldBound.yMax));
        }

        [UnityTest]
        public IEnumerator 左右の端の余白からも指で送れる([Values(0.01f, 0.99f)] float x)
        {
            var root = Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var body = root.Q<ScrollView>();

            var touched = root.panel.Pick(new Vector2(Mathf.Lerp(body.worldBound.xMin, body.worldBound.xMax, x), body.worldBound.center.y));

            Assert.That(touched, Is.EqualTo(body.contentContainer));
        }

        [UnityTest]
        public IEnumerator 途中まで読んで閉じても次は先頭から始まる()
        {
            var root = Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var body = root.Q<ScrollView>();
            body.scrollOffset = new Vector2(0f, 500f);
            yield return WaitForLayout();
            Assert.That(body.scrollOffset.y, Is.EqualTo(500f));

            Click(root, "×");
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();

            Assert.That(body.scrollOffset.y, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 文は初めて開いたときに並べ開き直しても増やさない()
        {
            var root = Open(1206, 2622, LicenseNotice.ReadAll("# A\nMIT", Year));
            yield return WaitForLayout();
            Assert.That(TextsOf(root), Is.Empty);

            Click(root, "ライセンス");
            yield return WaitForLayout();
            Click(root, "×");
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();

            Assert.That(TextsOf(root), Is.EqualTo(new[] { "このアプリは、次のソフトウェアを使って作られています。", "A", "MIT" }));
        }

        [UnityTest]
        public IEnumerator はじいた直後に閉じても次は先頭から始まりまたはじける()
        {
            var root = Open(1206, 2622, Shipped());
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();
            var body = root.Q<ScrollView>();
            yield return AssertFlickKeepsMoving(body);

            Click(root, "×");
            yield return WaitForLayout();
            Click(root, "ライセンス");
            var limit = Time.realtimeSinceStartup + SettleSeconds;
            while (Time.realtimeSinceStartup < limit) yield return WaitForLayout();

            Assert.That(body.scrollOffset.y, Is.Zero);
            yield return AssertFlickKeepsMoving(body);
        }

        [UnityTest]
        public IEnumerator 文が無くても開けて読み込めなかったことを伝える()
        {
            var root = Open(1206, 2622, LicenseNotice.ReadAll(null, Year));
            yield return WaitForLayout();

            Click(root, "ライセンス");
            yield return WaitForLayout();

            Assert.That(IsOpen(root), Is.True);
            Assert.That(TextsOf(root), Is.EqualTo(new[] { "ライセンスの文を読み込めませんでした" }));
        }

        [UnityTest]
        public IEnumerator 原文の記号はそのまま見せる()
        {
            var root = Open(1206, 2622, LicenseNotice.ReadAll("# A\n<b>MIT</b>", Year));
            yield return WaitForLayout();
            Click(root, "ライセンス");
            yield return WaitForLayout();

            var text = root.Q<ScrollView>().Query<Label>().ToList().Last();

            Assert.That(text.text, Is.EqualTo("<b>MIT</b>"));
            Assert.That(text.enableRichText, Is.False);
        }

        private static IReadOnlyList<LicenseNotice> Shipped()
        {
            return LicenseNotice.ReadAll(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Heyaria/Data/licenses.txt").text, Year);
        }

        private static IEnumerator WaitForLayout()
        {
            for (var i = 0; i < 3; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
        }

        private static bool IsOpen(VisualElement root) => root.Q(className: "license").resolvedStyle.display == DisplayStyle.Flex;

        private static IEnumerable<string> TextsOf(VisualElement root) => root.Q<ScrollView>().Query<Label>().ToList().Select(label => label.text);

        private static Label ButtonOf(VisualElement root, string text)
        {
            return root.Query<Label>(className: "decor-button").ToList().Last(label => label.text == text && UiStage.IsShown(label));
        }

        private static void Click(VisualElement root, string text)
        {
            var button = ButtonOf(root, text);
            var press = new Event { type = EventType.MouseDown, mousePosition = button.worldBound.center, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(press)) Send(down, button);
            press.type = EventType.MouseUp;
            using (var up = PointerUpEvent.GetPooled(press)) Send(up, button);
        }

        private static IEnumerator AssertFlickKeepsMoving(ScrollView body)
        {
            var touch = new Touch { fingerId = 0, phase = TouchPhase.Began, position = body.worldBound.center };
            using (var down = PointerDownEvent.GetPooled(touch)) Send(down, body.contentContainer);
            touch.phase = TouchPhase.Moved;
            for (var i = 0; i < 3; i++)
            {
                yield return WaitForLayout();
                touch.position += Vector2.down * 60f;
                touch.deltaPosition = Vector2.down * 60f;
                using (var move = PointerMoveEvent.GetPooled(touch)) Send(move, body.contentContainer);
            }

            touch.phase = TouchPhase.Ended;
            using (var up = PointerUpEvent.GetPooled(touch)) Send(up, body.contentContainer);
            var released = body.scrollOffset.y;
            var limit = Time.realtimeSinceStartup + FlickLimitSeconds;
            while (body.scrollOffset.y <= released && Time.realtimeSinceStartup < limit) yield return WaitForLayout();

            Assert.That(body.scrollOffset.y, Is.GreaterThan(released));
        }

        private static void Send(EventBase message, VisualElement target)
        {
            message.target = target;
            target.SendEvent(message);
        }

        private VisualElement Open(int width, int height, IReadOnlyList<LicenseNotice> notices)
        {
            var source = AssetDatabase.FindAssets("t:PanelSettings", new[] { "Assets/Heyaria" }).Select(AssetDatabase.GUIDToAssetPath).Single();
            screen = new RenderTexture(width, height, 24);
            settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(source));
            settings.targetTexture = screen;
            gameObject = new GameObject("LicensePage");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            var root = document.rootVisualElement;
            var menu = new RoomMenu(root, new FeelSettings(nameof(LicensePageTests)));
            var page = new LicensePage(root, notices);
            menu.LicensesRequested += page.Show;
            menu.LicensesRequested += menu.Show;
            menu.Arrange(Vector4.zero, width > height);
            menu.Show();
            page.Arrange(Insets, width > height);
            return root;
        }
    }
}
