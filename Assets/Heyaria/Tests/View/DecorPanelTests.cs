using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine.UIElements;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>パネルに出すもの。押したときの動きは、部屋の操作のテストと実機で確かめる。</summary>
    public class DecorPanelTests
    {
        private static readonly FurnitureColor White = new FurnitureColor("white", "ホワイト", "#FFFFFF");
        private static readonly FurnitureColor Black = new FurnitureColor("black", "ブラック", "#000000");
        private static readonly Furniture Chair = new Furniture("chair", "いす", 1, 1, colors: new[] { White, Black });
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 2, colors: new[] { Black });

        private VisualElement root;
        private DecorPanel panel;
        private int limit;

        [SetUp]
        public void SetUp()
        {
            root = new VisualElement();
            limit = Plant.Limit;
            panel = new DecorPanel(root, new[] { Plant }, _ => limit);
        }

        [Test]
        public void 選んでいなければ小物の数を出す()
        {
            panel.Show(Layout(Place("p", Plant, 2, 2)), null);

            Assert.That(IsShown("decor-tray"), Is.True);
            Assert.That(IsShown("decor-detail"), Is.False);
            Assert.That(root.Q<Label>(className: "decor-card-count").text, Is.EqualTo("1 / 2"));
            Assert.That(root.Q(className: "decor-card").ClassListContains("full"), Is.False);
        }

        [Test]
        public void 上限まで置くとカードが薄くなりしまうと戻る()
        {
            panel.Show(Layout(Place("p", Plant, 2, 2), Place("q", Plant, 3, 2)), null);
            Assert.That(root.Q(className: "decor-card").ClassListContains("full"), Is.True);

            panel.Show(Layout(Place("p", Plant, 2, 2)), null);
            Assert.That(root.Q(className: "decor-card").ClassListContains("full"), Is.False);
        }

        [Test]
        public void もらっていないお礼の家具は出さずもらうと出る()
        {
            limit = 0;
            panel.Show(Layout(), null);
            Assert.That(IsShown("decor-card"), Is.False);

            limit = 1;
            panel.Show(Layout(), null);
            Assert.That(IsShown("decor-card"), Is.True);
            Assert.That(root.Q<Label>(className: "decor-card-count").text, Is.EqualTo("0 / 1"));
        }

        [Test]
        public void 記録が壊れてお礼を失っても置いてある分は出す()
        {
            limit = 0;

            panel.Show(Layout(Place("p", Plant, 2, 2)), null);

            Assert.That(IsShown("decor-card"), Is.True);
            Assert.That(root.Q<Label>(className: "decor-card-count").text, Is.EqualTo("1 / 1"));
            Assert.That(root.Q(className: "decor-card").ClassListContains("full"), Is.True);
        }

        [Test]
        public void 家具を選ぶと色が出てしまうは出ない()
        {
            panel.Show(Layout(Place("c", Chair, 2, 2)).Paint("c", "black"), "c");

            Assert.That(IsShown("decor-tray"), Is.False);
            Assert.That(root.Q<Label>(className: "decor-title").text, Is.EqualTo("いすの色: <nobr>ブラック</nobr>"));
            Assert.That(Swatches(), Is.EqualTo(new[] { "white", "black" }));
            Assert.That(Chosen(), Is.EqualTo(new[] { "black" }));
            Assert.That(IsPutAwayShown(), Is.False);
        }

        [Test]
        public void 選び直すと色としまうが入れ替わる()
        {
            var layout = Layout(Place("c", Chair, 2, 2), Place("p", Plant, 3, 3), Place("b", ViewTestRooms.Box, 4, 4));
            panel.Show(layout, "c");

            panel.Show(layout, "p");
            Assert.That(Swatches(), Is.EqualTo(new[] { "black" }));
            Assert.That(IsPutAwayShown(), Is.True);

            panel.Show(layout, "b");
            Assert.That(Swatches(), Is.Empty);
            Assert.That(IsShown("decor-swatches"), Is.False, "色の無い家具");
            Assert.That(root.Q<Label>(className: "decor-title").text, Is.EqualTo(ViewTestRooms.Box.Name));
        }

        [Test]
        public void 選ぶのをやめると小物の一覧に戻る()
        {
            var layout = Layout(Place("p", Plant, 2, 2));
            panel.Show(layout, "p");

            panel.Show(layout, null);

            Assert.That(IsShown("decor-tray"), Is.True);
            Assert.That(IsShown("decor-detail"), Is.False);
        }

        [Test]
        public void 色を変えると選んだ色の印が移る()
        {
            var layout = Layout(Place("c", Chair, 2, 2));
            panel.Show(layout, "c");
            Assert.That(Chosen(), Is.EqualTo(new[] { "white" }));

            panel.Show(layout.Paint("c", "black"), "c");
            Assert.That(Chosen(), Is.EqualTo(new[] { "black" }));
        }

        private string[] Swatches() => root.Query(className: "decor-swatch").ToList().Select(swatch => swatch.name).ToArray();

        private string[] Chosen() => root.Query(className: "chosen").ToList().Select(swatch => swatch.name).ToArray();

        private bool IsPutAwayShown() => !root.Query<Label>(className: "decor-button").ToList().Single(button => button.text == "しまう").ClassListContains("hidden");

        private bool IsShown(string className) => !root.Q(className: className).ClassListContains("hidden");
    }
}
