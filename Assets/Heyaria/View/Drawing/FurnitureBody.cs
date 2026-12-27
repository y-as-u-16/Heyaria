using UnityEngine;

namespace Heyaria.View
{
    /// <summary>画面に出した家具 1 つの本体と、足元の影。</summary>
    internal sealed class FurnitureBody
    {
        // 床や、床の印と同じ高さにすると、重なった面がちらつく
        private const float ShadowHeight = 0.03f;

        private readonly Renderer body;
        private readonly Transform shadow;
        private readonly Material[] normal;
        private readonly Material[] problem;

        public FurnitureBody(Renderer body, Transform shadow, ProblemMaterials problems)
        {
            this.body = body;
            this.shadow = shadow;
            normal = body.sharedMaterials;
            problem = problems.Redden(normal);
        }

        public void ShowProblem(bool hasProblem) => body.sharedMaterials = hasProblem ? problem : normal;

        /// <summary>持ち上げても、影は床に残す。</summary>
        public void KeepShadowOnFloor(float bodyHeight) => shadow.localPosition = Vector3.up * (ShadowHeight - bodyHeight);
    }
}
