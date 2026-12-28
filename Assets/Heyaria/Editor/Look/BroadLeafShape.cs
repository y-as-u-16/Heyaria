using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>葉脈のある幅の広い葉 1 枚。真ん中で軽く折れ、先が垂れる。表と裏の両方を描く。</summary>
    internal readonly struct BroadLeafShape
    {
        private const int Steps = 7;
        private const int Columns = 4;
        private const float Fold = 0.22f;
        private const float Delta = 0.01f;

        private readonly Vector3 root;
        private readonly Quaternion turn;
        private readonly float reach;
        private readonly float rise;
        private readonly float width;

        /// <param name="root">根元。</param>
        /// <param name="direction">葉が伸びる向き（真上から見た角度）。</param>
        /// <param name="reach">根元から先までの横の長さ。</param>
        /// <param name="rise">根元からいちばん高い所までの高さ。</param>
        /// <param name="width">葉のいちばん広い所の幅。</param>
        public BroadLeafShape(Vector3 root, float direction, float reach, float rise, float width)
        {
            this.root = root;
            turn = Quaternion.Euler(0f, direction, 0f);
            this.reach = reach;
            this.rise = rise;
            this.width = width;
        }

        public void AddTo(MeshDraft draft, int slot)
        {
            AddSide(draft, slot, isFront: true);
            AddSide(draft, slot, isFront: false);
        }

        private void AddSide(MeshDraft draft, int slot, bool isFront)
        {
            var first = draft.VertexCount;
            for (var step = 0; step <= Steps; step++)
            {
                for (var column = 0; column <= Columns; column++)
                {
                    var (along, across) = ((float)step / Steps, 2f * column / Columns - 1f);
                    var forward = PointAt(along + Delta, across) - PointAt(along - Delta, across);
                    // 根元と先は幅が 0 になるので、横の向きは形からでなく決めた値を使う
                    var right = new Vector3(1f, Fold * Mathf.Clamp(across * 4f, -1f, 1f), 0f);
                    var normal = Vector3.Cross(forward, right).normalized * (isFront ? 1f : -1f);
                    draft.AddVertex(root + turn * PointAt(along, across), turn * normal, new Vector2((across + 1f) / 2f, along));
                }
            }

            for (var step = 0; step < Steps; step++)
            {
                for (var column = 0; column < Columns; column++)
                {
                    var a = first + step * (Columns + 1) + column;
                    var above = a + Columns + 1;
                    if (isFront) draft.AddQuad(slot, a, above, above + 1, a + 1);
                    else draft.AddQuad(slot, a, a + 1, above + 1, above);
                }
            }
        }

        private Vector3 PointAt(float along, float across)
        {
            var t = Mathf.Clamp01(along);
            var half = width / 2f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.85f));
            var height = rise * Mathf.Sin(along * Mathf.PI * 0.72f) + Mathf.Abs(across) * half * Fold;
            return new Vector3(across * half, height, reach * along);
        }
    }
}
