using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>根元から外へ反る葉 1 枚。表と裏の両方を描く。</summary>
    internal readonly struct LeafShape
    {
        private const int Steps = 5;

        private readonly Vector3 root;
        private readonly Quaternion turn;
        private readonly float reach;
        private readonly float rise;
        private readonly float width;

        /// <param name="root">根元。</param>
        /// <param name="direction">葉が伸びる向き（真上から見た角度）。</param>
        /// <param name="reach">根元から先までの横の長さ。</param>
        /// <param name="rise">いちばん高い所までの高さ。</param>
        /// <param name="width">葉のいちばん広い所の幅。</param>
        public LeafShape(Vector3 root, float direction, float reach, float rise, float width)
        {
            this.root = root;
            turn = Quaternion.Euler(0f, direction, 0f);
            this.reach = reach;
            this.rise = rise;
            this.width = width;
        }

        public void AddTo(MeshDraft draft, int slot, float patternSize)
        {
            AddSide(draft, slot, patternSize, isFront: true);
            AddSide(draft, slot, patternSize, isFront: false);
        }

        private void AddSide(MeshDraft draft, int slot, float patternSize, bool isFront)
        {
            var first = -1;
            for (var step = 0; step <= Steps; step++)
            {
                var t = (float)step / Steps;
                var middle = MiddleAt(t);
                var half = Vector3.right * (width / 2f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.08f, 1f, t)));
                var normal = Vector3.Cross(MiddleAt(t + 0.01f) - MiddleAt(t - 0.01f), Vector3.right).normalized * (isFront ? 1f : -1f);
                foreach (var side in new[] { -half, half })
                {
                    var index = draft.AddVertex(root + turn * (middle + side), turn * normal, new Vector2(side.x, t) / patternSize);
                    if (first < 0) first = index;
                }
            }

            for (var step = 0; step < Steps; step++)
            {
                var a = first + step * 2;
                if (isFront) draft.AddQuad(slot, a, a + 2, a + 3, a + 1);
                else draft.AddQuad(slot, a, a + 1, a + 3, a + 2);
            }
        }

        /// <summary>まず上へ伸び、先のほうで少し垂れる。</summary>
        private Vector3 MiddleAt(float t) => new Vector3(0f, rise * Mathf.Sin(t * Mathf.PI * 0.62f), reach * Mathf.Pow(Mathf.Max(t, 0f), 1.4f));
    }
}
