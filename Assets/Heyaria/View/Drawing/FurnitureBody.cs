using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>画面に出した家具 1 つの本体と、足元の影。</summary>
    internal sealed class FurnitureBody
    {
        private readonly Renderer body;
        private readonly FloorShadow shadow;
        private readonly PaintMaterials paints;
        private readonly Color patternAverage;
        private readonly Material[] original;
        private readonly Material[] problem;
        private Material[] normal;
        private bool hasProblem;

        /// <param name="body">家具の本体。先頭のマテリアルが、色替えで変える部分。</param>
        /// <param name="patternAverage">先頭のマテリアルの、模様の平均の色。</param>
        /// <param name="shadow">足元の影。</param>
        /// <param name="problems">赤いマテリアル。</param>
        /// <param name="paints">色替えしたマテリアル。</param>
        public FurnitureBody(Renderer body, Color patternAverage, FloorShadow shadow, ProblemMaterials problems, PaintMaterials paints)
        {
            this.body = body;
            this.patternAverage = patternAverage;
            this.shadow = shadow;
            this.paints = paints;
            original = body.sharedMaterials;
            normal = original;
            problem = problems.Redden(original);
        }

        public void Paint(Color color)
        {
            normal = original.Skip(1).Prepend(paints.Paint(original[0], PatternTint.For(color, patternAverage))).ToArray();
            ShowProblem(hasProblem);
        }

        public void ShowProblem(bool isProblem)
        {
            hasProblem = isProblem;
            body.sharedMaterials = isProblem ? problem : normal;
        }

        public void ShowSelected(bool isSelected) => shadow.Glow(isSelected);

        /// <summary>持ち上げても、影は床に残す。</summary>
        public void KeepShadowOnFloor(float bodyHeight) => shadow.KeepOnFloor(bodyHeight);
    }
}
