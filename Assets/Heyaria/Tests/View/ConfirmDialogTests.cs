using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class ConfirmDialogTests
    {
        private UiStage stage;
        private ConfirmDialog dialog;
        private int accepted;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            stage = new UiStage();
            accepted = 0;
            dialog = new ConfirmDialog(stage.Root, "もう少し飾る", "引き渡す", "confirm-go");
            dialog.Accepted += () => accepted++;
            yield return UiStage.WaitForLayout();
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void 開くまでは何も出さない() => Assert.That(stage.ShownTexts(), Is.Empty);

        [UnityTest]
        public IEnumerator 答えると閉じ進むほうだけを一度知らせる()
        {
            dialog.Show("題", "文");
            yield return UiStage.WaitForLayout();
            Assert.That(stage.ShownTexts(), Is.EqualTo(new[] { "題", "文", "もう少し飾る", "引き渡す" }));
            stage.Click("もう少し飾る");
            Assert.That(accepted, Is.Zero);
            Assert.That(stage.ShownTexts(), Is.Empty);

            dialog.Show("題", "文");
            yield return UiStage.WaitForLayout();
            stage.Click("引き渡す");
            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(stage.ShownTexts(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator どの依頼の誘いもどの画面でも収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            foreach (var request in SampleRoom.Requests)
            {
                dialog.Show($"{request.Name}から、ひとこと", UiParts.Prose(request.Mood.Mood.Invite));
                yield return UiStage.WaitForLayout();

                var box = stage.Root.Q(className: "confirm-dialog").worldBound;
                Assert.That(box.yMin, Is.GreaterThanOrEqualTo(phone.Insets.w), request.Id);
                Assert.That(box.yMax, Is.LessThanOrEqualTo(phone.Size.y - phone.Insets.y), request.Id);
                foreach (var label in stage.Root.Q(className: "confirm-dialog").Query<Label>().ToList())
                {
                    Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(box.xMax), label.text);
                }
            }
        }
    }
}
