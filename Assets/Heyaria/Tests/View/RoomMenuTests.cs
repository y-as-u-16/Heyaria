using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class RoomMenuTests
    {
        private UiStage stage;
        private RoomMenu menu;
        private List<string> requested;
        private FeelSettings settings;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            stage = new UiStage();
            requested = new List<string>();
            settings = new FeelSettings(nameof(RoomMenuTests));
            settings.Forget();
            menu = new RoomMenu(stage.Root, settings);
            menu.RequestsRequested += () => requested.Add("依頼をえらぶ");
            menu.AlbumRequested += () => requested.Add("アルバム");
            menu.StylesRequested += () => requested.Add("お題と雰囲気");
            menu.ShareRequested += () => requested.Add("画像を共有");
            menu.ResetRequested += () => requested.Add("最初に戻す");
            menu.LicensesRequested += () => requested.Add("ライセンス");
            menu.FeelSwitched += feel => requested.Add(feel.ToString());
            menu.Show();
            yield return UiStage.WaitForLayout();
        }

        [TearDown]
        public void TearDown()
        {
            stage.Dispose();
            settings.Forget();
        }

        [TestCase("依頼をえらぶ")]
        [TestCase("アルバム")]
        [TestCase("お題と雰囲気")]
        [TestCase("画像を共有")]
        [TestCase("ライセンス")]
        public void 押したものだけを知らせて閉じる(string item)
        {
            stage.Click(item);

            Assert.That(requested, Is.EqualTo(new[] { item }));
            Assert.That(stage.ShownTexts(), Is.Empty);
        }

        [Test]
        public void 音と振動は別々に切り替わりメニューは開いたまま残る([Values] Feel feel)
        {
            Assert.That(States(), Is.EqualTo(new[] { "オン", "オン", "オン" }));

            UiStage.Click(Switches()[(int)feel]);
            Assert.That(settings.IsOn(feel), Is.False);
            Assert.That(States().Select((state, i) => (state == "オフ") == (i == (int)feel)), Is.All.True, "押したものだけが切れる");
            Assert.That(stage.ShownTexts(), Does.Contain("メニュー"));

            UiStage.Click(Switches()[(int)feel]);
            Assert.That(settings.IsOn(feel), Is.True);
            Assert.That(States(), Is.EqualTo(new[] { "オン", "オン", "オン" }));
            Assert.That(requested, Is.EqualTo(new[] { feel.ToString(), feel.ToString() }));
        }

        [Test]
        public void 切ってある設定は開き直したメニューにも出る()
        {
            settings.Set(Feel.Music, false);
            using var reopened = new UiStage();

            var again = new RoomMenu(reopened.Root, settings);
            again.Show();

            Assert.That(reopened.Root.Query<Label>(className: "switch-state").ToList().Select(label => label.text), Is.EqualTo(new[] { "オン", "オフ", "オン" }));
        }

        [UnityTest]
        public IEnumerator 最初に戻すは確かめてから一度だけ戻す()
        {
            stage.Click("最初に戻す");
            yield return UiStage.WaitForLayout();
            Assert.That(requested, Is.Empty, "押しただけでは戻さない");

            stage.Click("やめる");
            Assert.That(requested, Is.Empty);
            Assert.That(stage.ShownTexts(), Is.Empty);

            menu.Show();
            yield return UiStage.WaitForLayout();
            stage.Click("最初に戻す");
            yield return UiStage.WaitForLayout();
            stage.Click("戻す");
            Assert.That(requested, Is.EqualTo(new[] { "最初に戻す" }));
            Assert.That(stage.ShownTexts(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 戻す前に確かめる文が枠からはみ出さない()
        {
            stage.Click("最初に戻す");
            yield return UiStage.WaitForLayout();

            var labels = stage.Root.Q(className: "confirm-dialog").Query<Label>().ToList();
            Assert.That(labels, Has.Count.EqualTo(4));
            foreach (var label in labels) AssertFits(label);
        }

        private static void AssertFits(Label label)
        {
            var needed = label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.x, Is.LessThanOrEqualTo(label.contentRect.width + 0.5f), label.text);
        }

        private VisualElement[] Switches() => stage.Root.Query(className: "menu-switch").ToList().ToArray();

        private string[] States() => stage.Root.Query<Label>(className: "switch-state").ToList().Select(label => label.text).ToArray();

        [UnityTest]
        public IEnumerator どの大きさの画面でも収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            menu.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            yield return UiStage.WaitForLayout();

            var sheet = stage.Root.Q(className: "menu").worldBound;
            Assert.That(sheet.yMin, Is.GreaterThanOrEqualTo(phone.Insets.w));
            Assert.That(sheet.yMax, Is.LessThanOrEqualTo(phone.Size.y - phone.Insets.y));
            Assert.That(sheet.xMax, Is.LessThanOrEqualTo(phone.Size.x - phone.Insets.z));
            var items = stage.Root.Query(className: "menu-item").ToList();
            Assert.That(items, Has.Count.EqualTo(6));
            Assert.That(items.Select(item => item.worldBound.yMax), Is.All.LessThanOrEqualTo(sheet.yMax));
            Assert.That(items.Select(item => item.worldBound.height), Is.All.GreaterThanOrEqualTo(47f), "iPhone 17 Pro で 44pt になる高さ");
            Assert.That(Switches(), Has.Length.EqualTo(3));
            Assert.That(Switches().Select(each => each.worldBound.yMax), Is.All.LessThanOrEqualTo(sheet.yMax));
            Assert.That(Switches().Select(each => each.worldBound.height), Is.All.GreaterThanOrEqualTo(47f));
            foreach (var label in stage.Root.Q(className: "menu").Query<Label>().ToList()) AssertFits(label);
        }
    }
}
