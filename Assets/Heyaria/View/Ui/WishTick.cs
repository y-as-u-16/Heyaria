using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>希望の左の丸。かなうと、チェックの付いた緑の丸に変わる。</summary>
    internal sealed class WishTick : VisualElement
    {
        private const string GrantedClass = "granted";
        private const float LineWidth = 2.2f;

        public WishTick()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("wish-tick");
            generateVisualContent += Draw;
        }

        public bool IsGranted
        {
            get => ClassListContains(GrantedClass);
            set
            {
                if (IsGranted == value) return;

                EnableInClassList(GrantedClass, value);
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!IsGranted) return;

            var painter = context.painter2D;
            painter.strokeColor = Color.white;
            painter.lineWidth = LineWidth;
            painter.BeginPath();
            painter.MoveTo(At(0.20f, 0.52f));
            painter.LineTo(At(0.42f, 0.74f));
            painter.LineTo(At(0.82f, 0.28f));
            painter.Stroke();
        }

        private Vector2 At(float x, float y) => contentRect.position + Vector2.Scale(contentRect.size, new Vector2(x, y));
    }
}
