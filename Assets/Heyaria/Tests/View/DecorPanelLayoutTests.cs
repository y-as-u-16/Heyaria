using System.Collections;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    /// <summary>お礼の家具がそろって小物が増えても、どの画面でも選べることを確かめる。</summary>
    public class DecorPanelLayoutTests
    {
        private UiStage stage;

        [SetUp]
        public void SetUp() => stage = new UiStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [UnityTest]
        public IEnumerator すべての小物を画面の中で送って選べる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            var accessories = SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory).ToList();
            var panel = new DecorPanel(stage.Root, accessories, item => item.Limit);
            Furniture added = null;
            panel.AddRequested += item => added = item;
            panel.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();

            var screen = new Rect(phone.Insets.x, phone.Insets.w, phone.Size.x - phone.Insets.x - phone.Insets.z, phone.Size.y - phone.Insets.y - phone.Insets.w);
            AssertInside(stage.Root.Q(className: "decor-panel").worldBound, screen);
            var tray = stage.Root.Q<ScrollView>(className: "decor-tray");
            var cards = stage.Root.Query(className: "decor-card").ToList();
            Assert.That(cards.Any(card => !Contains(tray.worldBound, card.worldBound) && card.worldBound.Overlaps(tray.worldBound)), Is.True, "続きがあると分かるように、次のカードの端を見せる");
            foreach (var accessory in accessories)
            {
                var card = stage.Root.Q(accessory.Id);
                tray.ScrollTo(card);
                yield return UiStage.WaitForLayout();
                AssertInside(card.worldBound, tray.worldBound);
                foreach (var label in card.Query<Label>().ToList()) Assert.That(label.worldBound.width, Is.LessThanOrEqualTo(card.worldBound.width + 0.5f), label.text);
                UiStage.Click(card);
                Assert.That(added, Is.SameAs(accessory));
            }
        }

        [UnityTest]
        public IEnumerator 小物が少ないうちは縦向きの幅いっぱいに並べる()
        {
            var size = UiStage.Phones.Last().Size;
            var panel = new DecorPanel(stage.Root, SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory), new Progress(SampleRoom.Requests, new string[0]).LimitOf);
            panel.Arrange(Vector4.zero, false);
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();

            var cards = stage.Root.Query(className: "decor-card").ToList().Where(UiStage.IsShown).ToList();
            Assert.That(cards.Select(card => card.name), Is.EqualTo(new[] { "rug", "plant", "lamp", "cushion" }));
            Assert.That(cards.Last().worldBound.xMax - cards.First().worldBound.xMin, Is.GreaterThan(size.x * 0.85f));
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            const float tolerance = 0.5f;
            return inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance;
        }

        private static void AssertInside(Rect inner, Rect outer) => Assert.That(Contains(outer, inner), Is.True, $"{inner} が {outer} からはみ出す");
    }
}
