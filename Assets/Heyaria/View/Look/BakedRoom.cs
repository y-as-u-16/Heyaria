using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>光を焼き込んだ部屋。メニューの Heyaria > 部屋の見た目を作り直す が、部屋の JSON から作ってシーンに置く。</summary>
    public sealed class BakedRoom : MonoBehaviour, IRoomShell
    {
        [Serializable]
        private struct TallWall
        {
            public Transform root;
            public Vector3 outward;
        }

        [Serializable]
        private struct GoalMark
        {
            public string goalId;
            public Renderer renderer;
        }

        private const float RiseSpeed = 9f;

        // 0 にすると、つぶれた面が低い壁の上でちらつく
        private const float HiddenHeight = 0.001f;

        [SerializeField] private string fingerprint = "";
        [SerializeField] private TallWall[] tallWalls = Array.Empty<TallWall>();
        [SerializeField] private GoalMark[] goalMarks = Array.Empty<GoalMark>();
        [SerializeField] private Renderer[] surfaces = Array.Empty<Renderer>();

        /// <summary>この部屋から作ったものか。JSON を直したあとに作り直していなければ false。</summary>
        public bool IsMadeFrom(Room room) => fingerprint == FingerprintOf(room);

        /// <summary>この部屋に使えれば表示し、使えなければ隠して false を返す。</summary>
        public bool TryUse(Room room)
        {
            var canUse = IsMadeFrom(room);
            gameObject.SetActive(canUse);
            return canUse;
        }

        public static string FingerprintOf(Room room)
        {
            var map = room.Map;
            var rows = Enumerable.Range(0, map.Depth)
                .Select(y => string.Concat(Enumerable.Range(0, map.Width).Select(x => (int)map.KindAt(new GridPoint(x, y)))));
            var goals = room.Goals.Select(goal => $"{goal.Id}:{string.Join(" ", goal.Cells)}");
            return string.Join("/", rows) + $"|{room.Entrance} {room.PassageWidth}|" + string.Join("/", goals);
        }

        /// <summary>雰囲気に合わせて見た目が変わる部分。</summary>
        internal IReadOnlyList<Renderer> Surfaces => surfaces;

        /// <summary>床や壁の見た目を、雰囲気に合わせて入れ替える。</summary>
        public void Wear(RoomLook look) => look.Dress(surfaces);

        public void Show(RoomProblems problems)
        {
            foreach (var mark in goalMarks) mark.renderer.enabled = problems.HasGoal(mark.goalId);
        }

        public void Follow(Quaternion cameraRotation, float deltaTime)
        {
            var follow = 1f - Mathf.Exp(-RiseSpeed * deltaTime);
            foreach (var wall in tallWalls)
            {
                var wanted = IsBehindRoom(wall.outward, cameraRotation) ? 1f : HiddenHeight;
                var height = Mathf.Lerp(wall.root.localScale.y, wanted, follow);
                wall.root.localScale = new Vector3(1f, height, 1f);
                wall.root.gameObject.SetActive(height > HiddenHeight * 10f || wanted == 1f);
            }
        }

        public IEnumerable<Bounds> VisibleParts() => GetComponentsInChildren<Renderer>().Where(part => part.enabled).Select(part => part.bounds);

        /// <summary>カメラから見て部屋の奥にある壁か。手前や真横の壁は、家具を隠すので高くしない。</summary>
        public static bool IsBehindRoom(Vector3 outward, Quaternion cameraRotation)
        {
            const float clearlyBehind = 0.35f;
            // 真下を向いても向きが決まるように、前ではなく右の向きから求める
            var forward = Vector3.Cross(cameraRotation * Vector3.right, Vector3.up);
            return Vector3.Dot(forward, outward) > clearlyBehind;
        }
    }
}
