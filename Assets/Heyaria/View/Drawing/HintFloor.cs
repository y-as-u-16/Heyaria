using System;
using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>ヒントの目印。床のマスに色を付ける。</summary>
    internal sealed class HintFloor : IDisposable
    {
        // 家具の足元の影（高さ 0.07）と重なると、面がちらつく
        private const float Height = 0.08f;
        private const float Thickness = 0.001f;
        private const float TileSize = 0.94f;
        private const float Softness = 0.1f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SoftnessId = Shader.PropertyToID("_Softness");

        // 赤は「置けない・通れない」、黄は選んだ家具に使っている
        private static readonly Color UseColor = new Color(0.16f, 0.62f, 0.52f, 0.55f);
        private static readonly Color AvoidColor = new Color(0.50f, 0.34f, 0.78f, 0.50f);

        private readonly Mesh cube;
        private readonly Material material;
        private readonly Transform root;
        private readonly List<Renderer> tiles = new List<Renderer>();

        public HintFloor(Mesh cube, Material material, Transform parent)
        {
            this.cube = cube;
            this.material = material;
            root = new GameObject("Hint").transform;
            root.SetParent(parent, false);
        }

        /// <param name="marks">目印。消すなら null。</param>
        public void Show(HintMarks marks)
        {
            var count = marks?.Cells.Count ?? 0;
            while (tiles.Count < count) tiles.Add(CreateTile());
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(SoftnessId, Softness);
            properties.SetColor(ColorId, marks != null && marks.IsToAvoid ? AvoidColor : UseColor);
            for (var i = 0; i < tiles.Count; i++)
            {
                tiles[i].enabled = i < count;
                if (i >= count) continue;

                tiles[i].transform.localPosition = BoardSpace.CenterOf(new CellRect(marks.Cells[i], 1, 1)) + Vector3.up * Height;
                tiles[i].SetPropertyBlock(properties);
            }
        }

        public void SetShown(bool isShown) => root.gameObject.SetActive(isShown);

        public void Dispose() => SceneObjects.Destroy(root.gameObject);

        private Renderer CreateTile()
        {
            var tile = new GameObject("Tile", typeof(MeshFilter), typeof(MeshRenderer));
            tile.transform.SetParent(root, false);
            tile.transform.localScale = new Vector3(TileSize, Thickness, TileSize);
            tile.GetComponent<MeshFilter>().sharedMesh = cube;
            var renderer = tile.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
