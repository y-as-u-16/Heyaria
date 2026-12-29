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

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            stage = new UiStage();
            requested = new List<string>();
            menu = new RoomMenu(stage.Root);
            menu.RequestsRequested += () => requested.Add("依頼をえらぶ");
            menu.AlbumRequested += () => requested.Add("アルバム");
            menu.StylesRequested += () => requested.Add("お題と雰囲気");
            menu.ShareRequested += () => requested.Add("画像を共有");
            menu.ResetRequested += () => requested.Add("最初に戻す");
            menu.LicensesRequested += () => requested.Add("ライセンス");
            menu.Show();
            yield return UiStage.WaitForLayout();
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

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
            foreach (var label in labels)
            {
                var needed = label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                Assert.That(needed.x, Is.LessThanOrEqualTo(label.contentRect.width + 0.5f), label.text);
            }
        }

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
            Assert.That(items.Select(item => item.worldBound.height), Is.All.GreaterThanOrEqualTo(39.5f));
        }
    }
}
