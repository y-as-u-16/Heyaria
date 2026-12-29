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
        private static readonly Color Wood = new Color32(0xB9, 0x8E, 0x63, 0xFF);
        private static readonly Color Inside = new Color32(0xF1, 0xE6, 0xD6, 0xFF);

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
                case "desk":
                    Fill(painter, Pole, new Vector2(6f, 16f), new Vector2(9f, 16f), new Vector2(9f, 36f), new Vector2(6f, 36f));
                    Fill(painter, Pole, new Vector2(31f, 16f), new Vector2(34f, 16f), new Vector2(34f, 36f), new Vector2(31f, 36f));
                    Fill(painter, ClothEdge, new Vector2(20f, 16f), new Vector2(31f, 16f), new Vector2(31f, 23f), new Vector2(20f, 23f));
                    Fill(painter, Wood, new Vector2(3f, 11f), new Vector2(37f, 11f), new Vector2(37f, 16f), new Vector2(3f, 16f));
                    break;
                case "chair":
                    Fill(painter, Pole, new Vector2(11f, 24f), new Vector2(14f, 24f), new Vector2(12f, 38f), new Vector2(9f, 38f));
                    Fill(painter, Pole, new Vector2(26f, 24f), new Vector2(29f, 24f), new Vector2(31f, 38f), new Vector2(28f, 38f));
                    Fill(painter, Leaf, new Vector2(11f, 3f), new Vector2(29f, 3f), new Vector2(28f, 17f), new Vector2(12f, 17f));
                    Fill(painter, Wood, new Vector2(8f, 20f), new Vector2(32f, 20f), new Vector2(32f, 25f), new Vector2(8f, 25f));
                    break;
                case "shelf":
                    Fill(painter, Wood, new Vector2(6f, 2f), new Vector2(34f, 2f), new Vector2(34f, 38f), new Vector2(6f, 38f));
                    FillShelfRow(painter, 5f, Pillow, Leaf, Pot);
                    FillShelfRow(painter, 16f, Pot, Shade, Pole);
                    FillShelfRow(painter, 27f, Leaf, Pole, Pillow);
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

        /// <summary>本棚の 1 段。左に本を 3 冊立てる。</summary>
        private void FillShelfRow(Painter2D painter, float top, params Color[] books)
        {
            Fill(painter, Inside, new Vector2(9f, top), new Vector2(31f, top), new Vector2(31f, top + 8f), new Vector2(9f, top + 8f));
            for (var i = 0; i < books.Length; i++)
            {
                var left = 10f + i * 4f;
                Fill(painter, books[i], new Vector2(left, top + 1f), new Vector2(left + 3f, top + 1f), new Vector2(left + 3f, top + 8f), new Vector2(left, top + 8f));
            }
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
