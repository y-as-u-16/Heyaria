using System.Collections;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    /// <summary>「ひとつ戻す」と「やり直す」のボタン。</summary>
    public class StepButtonsTests
    {
        // 44pt は、PanelSettings の 1/163 インチでは 46.8
        private const float MinTouchSize = 46.8f;

        private UiStage stage;
        private DecorPanel panel;
        private int undos;
        private int redos;

        [SetUp]
        public void SetUp()
        {
            stage = new UiStage();
            (undos, redos) = (0, 0);
            panel = new DecorPanel(stage.Root, SampleRoom.Catalog.Furniture.Where(item => item.IsAccessory), item => item.Limit);
            panel.UndoRequested += () => undos++;
            panel.RedoRequested += () => redos++;
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [UnityTest]
        public IEnumerator できるときだけ押せる()
        {
            panel.Show(SampleRoom.Layout, null);
            yield return PressBoth();
            Assert.That((undos, redos), Is.EqualTo((0, 0)), "始めは、どちらもできない");

            panel.AllowSteps(true, false);
            yield return PressBoth();
            Assert.That((undos, redos), Is.EqualTo((1, 0)));

            panel.AllowSteps(false, true);
            yield return PressBoth();
            Assert.That((undos, redos), Is.EqualTo((1, 1)));
        }

        [UnityTest]
        public IEnumerator 押せないときは矢印が薄くなり触れても後ろの家具に届かない()
        {
            panel.Show(SampleRoom.Layout, null);
            panel.AllowSteps(true, false);
            yield return UiStage.WaitForLayout();

            Assert.That(ArrowOf("undo").resolvedStyle.opacity, Is.EqualTo(1f));
            Assert.That(ArrowOf("redo").resolvedStyle.opacity, Is.LessThan(0.5f));
            Assert.That(stage.Root.panel.Pick(stage.Root.Q("redo").worldBound.center), Is.SameAs(stage.Root.Q("redo")));
        }

        [UnityTest]
        public IEnumerator どの画面でも指で押せる大きさでほかのボタンに重ならない([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone, [Values(null, "bed-1", "rug-1")] string selectedId)
        {
            stage.Resize(phone.Size);
            var isLandscape = phone.Size.x > phone.Size.y;
            var bar = new RoomBar(stage.Root);
            bar.ShowRequest(true);
            bar.Arrange(phone.Insets, isLandscape);
            panel.Arrange(phone.Insets, isLandscape);
            SampleRoom.Catalog.TryGet("rug", out var rug);
            panel.Show(AccessoryRules.Add(SampleRoom.Layout, rug, new GridPoint(8, 9)).Layout, selectedId);
            yield return UiStage.WaitForLayout();

            var screen = Rect.MinMaxRect(phone.Insets.x, phone.Insets.w, phone.Size.x - phone.Insets.z, phone.Size.y - phone.Insets.y);
            var steps = new[] { stage.Root.Q("undo").worldBound, stage.Root.Q("redo").worldBound };
            var box = stage.Root.Q(className: "decor-panel").worldBound;
            Assert.That(steps[0].Overlaps(steps[1]), Is.False);
            foreach (var step in steps)
            {
                Assert.That(Mathf.Min(step.width, step.height), Is.GreaterThanOrEqualTo(MinTouchSize));
                Assert.That(step.Overlaps(box), Is.False, "下のパネル");
                Assert.That(step.xMin >= screen.xMin && step.xMax <= screen.xMax && step.yMin >= screen.yMin && step.yMax <= screen.yMax, Is.True, $"{step} が {screen} からはみ出す");
                foreach (var button in stage.Root.Q(className: "bar-actions").Query<Label>(className: "decor-button").ToList().Where(UiStage.IsShown)) Assert.That(step.Overlaps(button.worldBound), Is.False, button.text);
            }

            Assert.That(box.yMax, Is.LessThanOrEqualTo(screen.yMax), "ボタンの分だけ、パネルが下にはみ出さない");
            if (selectedId == null) yield break;

            foreach (var button in stage.Root.Q(className: "decor-detail").Query<Label>(className: "decor-button").ToList().Where(UiStage.IsShown)) Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(box.yMax), button.text);
        }

        [UnityTest]
        public IEnumerator 中から見ている間は隠す()
        {
            panel.Show(SampleRoom.Layout, null);
            panel.SetShown(false);
            yield return UiStage.WaitForLayout();
            Assert.That(UiStage.IsShown(stage.Root.Q("undo")), Is.False);

            panel.SetShown(true);
            yield return UiStage.WaitForLayout();
            Assert.That(UiStage.IsShown(stage.Root.Q("undo")), Is.True);
        }

        [UnityTest]
        public IEnumerator シートを重ねている間は見えず押せない()
        {
            panel.Show(SampleRoom.Layout, null);
            yield return UiStage.WaitForLayout();
            var center = stage.Root.Q("undo").worldBound.center;

            panel.SetCovered(true);
            yield return UiStage.WaitForLayout();
            Assert.That(stage.Root.Q("undo").resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));
            Assert.That(stage.Root.panel.Pick(center), Is.Null);

            panel.SetCovered(false);
            yield return UiStage.WaitForLayout();
            Assert.That(stage.Root.panel.Pick(center), Is.SameAs(stage.Root.Q("undo")));
        }

        [UnityTest]
        public IEnumerator 親を隠すとボタンも隠れる()
        {
            panel.Show(SampleRoom.Layout, null);
            panel.SetCovered(false);

            stage.Root.style.visibility = Visibility.Hidden;
            yield return UiStage.WaitForLayout();

            Assert.That(stage.Root.Q("undo").resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));
        }

        private VisualElement ArrowOf(string button) => stage.Root.Q(button).Q(className: "decor-step-arrow");

        private IEnumerator PressBoth()
        {
            yield return UiStage.WaitForLayout();
            UiStage.Click(stage.Root.Q("undo"));
            UiStage.Click(stage.Root.Q("redo"));
        }
    }
}
