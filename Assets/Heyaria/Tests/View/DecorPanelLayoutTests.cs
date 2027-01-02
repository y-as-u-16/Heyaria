using System.Collections;
using System.Collections.Generic;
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
            AssertContinuationIsClear(cards, tray);
            foreach (var accessory in accessories)
            {
                var card = stage.Root.Q(accessory.Id);
                tray.ScrollTo(card);
                yield return UiStage.WaitForLayout();
                AssertInside(card.worldBound, tray.worldBound);
                foreach (var label in card.Query<Label>().ToList()) Assert.That(TextWidth(label), Is.LessThanOrEqualTo(label.contentRect.width + 0.5f), label.text);
                UiStage.Click(card);
                Assert.That(added, Is.SameAs(accessory));
            }
        }

        [UnityTest]
        public IEnumerator 何種類あっても続きがあると分かる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone, [Values(4, 5, 6, 7)] int count)
        {
            stage.Resize(phone.Size);
            var panel = new DecorPanel(stage.Root, SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory).Take(count), item => item.Limit);
            panel.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();

            var cards = stage.Root.Query(className: "decor-card").ToList();
            Assert.That(cards, Has.Count.EqualTo(count));
            AssertContinuationIsClear(cards, stage.Root.Q<ScrollView>(className: "decor-tray"));
        }

        [UnityTest]
        public IEnumerator お礼で種類が増えると横向きでは3列になる()
        {
            var size = UiStage.Phones.First(phone => phone.Size.x > phone.Size.y).Size;
            stage.Resize(size);
            var accessories = SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory).ToList();
            var kinds = 6;
            var panel = new DecorPanel(stage.Root, accessories, item => accessories.IndexOf(item) < kinds ? item.Limit : 0);
            panel.Arrange(Vector4.zero, true);
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();
            Assert.That(CardsInFirstRow(), Is.EqualTo(2));

            kinds = 7;
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();
            Assert.That(CardsInFirstRow(), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator どの大きさの画面でも色の名前が見出しに収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            var panel = new DecorPanel(stage.Root, SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory), _ => 1);
            panel.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            SampleRoom.Catalog.TryGet("cushion", out var cushion);
            var layout = new RoomLayout(SampleRoom.Layout.Room, new[] { new PlacedFurniture("cushion-1", cushion, new GridPoint(9, 8), Rotation.Deg0) }).Paint("cushion-1", "blue");

            panel.Show(layout, "cushion-1");
            yield return UiStage.WaitForLayout();

            var title = stage.Root.Q<Label>(className: "decor-title");
            Assert.That(title.text, Is.EqualTo("クッションの色: <nobr>くすみブルー</nobr>"));
            var needed = title.MeasureTextSize(title.text, title.contentRect.width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.y, Is.LessThanOrEqualTo(title.contentRect.height + 0.5f));
            Assert.That(title.worldBound.Overlaps(stage.Root.Q(className: "decor-close").worldBound), Is.False);
            AssertInside(title.worldBound, stage.Root.Q(className: "decor-panel").worldBound);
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

        private int CardsInFirstRow()
        {
            var tops = stage.Root.Query(className: "decor-card").ToList().Where(UiStage.IsShown).Select(card => Mathf.Round(card.worldBound.yMin)).ToList();
            return tops.Count(top => top == tops.Min());
        }

        private static float TextWidth(Label label) =>
            label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;

        private static void AssertContinuationIsClear(IEnumerable<VisualElement> cards, VisualElement tray)
        {
            var cut = cards.Select(card => ShownPart(card.worldBound, tray.worldBound)).Where(part => part < 0.9f).ToList();
            Assert.That(cut.Count == 0 || cut.Any(part => part > 0.1f), Is.True, $"見えないカードがあるなら、続きがあると分かるように、次のカードの端をはっきり見せる（{string.Join(", ", cut)}）");
        }

        /// <summary>見えている割合。</summary>
        private static float ShownPart(Rect card, Rect tray)
        {
            var width = Mathf.Max(0f, Mathf.Min(card.xMax, tray.xMax) - Mathf.Max(card.xMin, tray.xMin));
            var height = Mathf.Max(0f, Mathf.Min(card.yMax, tray.yMax) - Mathf.Max(card.yMin, tray.yMin));
            return width * height / (card.width * card.height);
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            const float tolerance = 0.5f;
            return inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance;
        }

        private static void AssertInside(Rect inner, Rect outer) => Assert.That(Contains(outer, inner), Is.True, $"{inner} が {outer} からはみ出す");
    }
}
