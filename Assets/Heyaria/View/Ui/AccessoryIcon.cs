using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>小物の絵。40 x 40 の座標で描き、部品の大きさに合わせて伸び縮みする。</summary>
    internal sealed class AccessoryIcon : VisualElement
    {
        private const float Canvas = 40f;

        private static readonly Color Cloth = new Color32(0xCD, 0xB7, 0x9C, 0xFF);
        private static readonly Color ClothEdge = new Color32(0xA9, 0x8F, 0x70, 0xFF);
        private static readonly Color Leaf = new Color32(0x7F, 0x96, 0x71, 0xFF);
        private static readonly Color Pot = new Color32(0xD0, 0xC2, 0xAE, 0xFF);
        private static readonly Color Shade = new Color32(0xE8, 0xCF, 0x98, 0xFF);
        private static readonly Color Pole = new Color32(0x6B, 0x5A, 0x48, 0xFF);
        private static readonly Color Pillow = new Color32(0xC9, 0xA4, 0x5C, 0xFF);

        private readonly string furnitureId;

        public AccessoryIcon(string furnitureId)
        {
            this.furnitureId = furnitureId;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            switch (furnitureId)
            {
                case "rug":
                    Fill(painter, ClothEdge, new Vector2(3f, 9f), new Vector2(37f, 9f), new Vector2(37f, 31f), new Vector2(3f, 31f));
                    Fill(painter, Cloth, new Vector2(6f, 12f), new Vector2(34f, 12f), new Vector2(34f, 28f), new Vector2(6f, 28f));
                    break;
                case "plant":
                    FillLeaf(painter, new Vector2(20f, 25f), new Vector2(5f, 8f));
                    FillLeaf(painter, new Vector2(20f, 25f), new Vector2(35f, 8f));
                    FillLeaf(painter, new Vector2(20f, 25f), new Vector2(20f, 2f));
                    Fill(painter, Pot, new Vector2(12f, 24f), new Vector2(28f, 24f), new Vector2(26f, 38f), new Vector2(14f, 38f));
                    break;
                case "lamp":
                    Fill(painter, Pole, new Vector2(19f, 16f), new Vector2(21f, 16f), new Vector2(21f, 36f), new Vector2(19f, 36f));
                    Fill(painter, Pole, new Vector2(12f, 35f), new Vector2(28f, 35f), new Vector2(28f, 38f), new Vector2(12f, 38f));
                    Fill(painter, Shade, new Vector2(14f, 3f), new Vector2(26f, 3f), new Vector2(32f, 18f), new Vector2(8f, 18f));
                    break;
                default:
                    FillPillow(painter);
                    break;
            }
        }

        private void Fill(Painter2D painter, Color color, params Vector2[] corners)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(At(corners[0]));
            foreach (var corner in corners) painter.LineTo(At(corner));
            painter.ClosePath();
            painter.Fill();
        }

        private void FillLeaf(Painter2D painter, Vector2 from, Vector2 to)
        {
            const float bulge = 0.35f;
            var middle = (from + to) / 2f;
            var side = Vector2.Perpendicular(to - from) * bulge;
            painter.fillColor = Leaf;
            painter.BeginPath();
            painter.MoveTo(At(from));
            painter.QuadraticCurveTo(At(middle + side), At(to));
            painter.QuadraticCurveTo(At(middle - side), At(from));
            painter.Fill();
        }

        /// <summary>角が少しとがり、辺がへこんだ四角。</summary>
        private void FillPillow(Painter2D painter)
        {
            painter.fillColor = Pillow;
            painter.BeginPath();
            painter.MoveTo(At(new Vector2(5f, 5f)));
            painter.QuadraticCurveTo(At(new Vector2(20f, 10f)), At(new Vector2(35f, 5f)));
            painter.QuadraticCurveTo(At(new Vector2(30f, 20f)), At(new Vector2(35f, 35f)));
            painter.QuadraticCurveTo(At(new Vector2(20f, 30f)), At(new Vector2(5f, 35f)));
            painter.QuadraticCurveTo(At(new Vector2(10f, 20f)), At(new Vector2(5f, 5f)));
            painter.Fill();
        }

        private Vector2 At(Vector2 point)
        {
            var scale = Mathf.Min(contentRect.width, contentRect.height) / Canvas;
            return contentRect.center + (point - Vector2.one * Canvas / 2f) * scale;
        }
    }
}
