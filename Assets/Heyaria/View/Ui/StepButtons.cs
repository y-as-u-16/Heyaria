using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>「ひとつ戻す」と「やり直す」。できないときは、薄くして押せなくする。</summary>
    internal sealed class StepButtons : VisualElement
    {
        private readonly VisualElement undo;
        private readonly VisualElement redo;

        public StepButtons()
        {
            pickingMode = PickingMode.Ignore;
            undo = Add("undo", false, () => UndoRequested?.Invoke());
            redo = Add("redo", true, () => RedoRequested?.Invoke());
            Allow(false, false);
        }

        public event Action UndoRequested;

        public event Action RedoRequested;

        public void Allow(bool canUndo, bool canRedo)
        {
            undo.SetEnabled(canUndo);
            redo.SetEnabled(canRedo);
        }

        private VisualElement Add(string buttonName, bool isForward, Action onClick)
        {
            var button = UiParts.Add(this, new VisualElement { name = buttonName }, "decor-step");
            button.AddManipulator(new Clickable(onClick));
            UiParts.Add(button, new StepArrow(isForward), "decor-step-arrow");
            return button;
        }

        /// <summary>曲がって戻る矢印。24 x 24 の座標で描き、部品の大きさに合わせて伸び縮みする。</summary>
        private sealed class StepArrow : VisualElement
        {
            private const float Canvas = 24f;
            private const float LineWidth = 2.4f;

            private readonly bool isForward;

            public StepArrow(bool isForward)
            {
                this.isForward = isForward;
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                var painter = context.painter2D;
                painter.strokeColor = resolvedStyle.color;
                painter.lineWidth = LineWidth * contentRect.width / Canvas;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;

                painter.BeginPath();
                painter.MoveTo(At(9f, 4f));
                painter.LineTo(At(4f, 9f));
                painter.LineTo(At(9f, 14f));
                painter.Stroke();

                painter.BeginPath();
                painter.MoveTo(At(4f, 9f));
                painter.LineTo(At(14f, 9f));
                painter.BezierCurveTo(At(22f, 9f), At(22f, 20f), At(14f, 20f));
                painter.LineTo(At(9f, 20f));
                painter.Stroke();
            }

            private Vector2 At(float x, float y)
            {
                return new Vector2(isForward ? Canvas - x : x, y) * contentRect.width / Canvas;
            }
        }
    }
}
