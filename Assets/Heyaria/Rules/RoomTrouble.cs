using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>引き渡せない所 1 つ。何が起きていて、どれを動かせばよいか。</summary>
    public sealed class RoomTrouble
    {
        private RoomTrouble(bool isOverlap, string text, IEnumerable<string> placementIds)
        {
            IsOverlap = isOverlap;
            Text = text;
            PlacementIds = placementIds.ToList().AsReadOnly();
        }

        /// <summary>重なりか。false なら、通れない所がある。</summary>
        public bool IsOverlap { get; }

        /// <summary>画面に出す文。</summary>
        public string Text { get; }

        /// <summary>動かすとよい家具の配置 ID。先頭がいちばんのおすすめ。</summary>
        public IReadOnlyList<string> PlacementIds { get; }

        /// <summary>先に直すとよい所。重なりを先に、その中では最後に動かした家具のものを選ぶ。無ければ null。</summary>
        /// <param name="layout">調べた配置。</param>
        /// <param name="report">部屋全体を調べた結果。</param>
        /// <param name="blockers">通り道をふさいだ家具。</param>
        /// <param name="lastMovedId">最後に動かした家具。</param>
        public static RoomTrouble FindFirst(RoomLayout layout, PlacementReport report, IReadOnlyList<string> blockers, string lastMovedId)
        {
            var overlap = report.Overlaps.OrderByDescending(item => item.PlacementId == lastMovedId).FirstOrDefault();
            if (overlap != null) return new RoomTrouble(true, TextOf(layout, overlap), new[] { overlap.PlacementId });

            if (report.IsPassable) return null;

            // 玄関に乗った家具をどけないと、ほかを動かしても通れない
            var onEntrance = blockers.Where(id => layout.Get(id).Footprint.Contains(layout.Room.Entrance)).ToList();
            var suspects = (onEntrance.Count > 0 ? onEntrance : blockers).OrderByDescending(id => id == lastMovedId).ToList();
            return new RoomTrouble(false, TextOf(layout, report.BlockedGoals, suspects, onEntrance.Count > 0), suspects);
        }

        private static string TextOf(RoomLayout layout, Overlap overlap)
        {
            var name = NameOf(layout, overlap.PlacementId);
            switch (overlap.Kind)
            {
                case OverlapKind.OutsideRoom: return $"{name}が部屋の外に出ています。部屋の中へ動かしてください";
                case OverlapKind.Wall: return $"{name}が壁に重なっています。壁から離してください";
                case OverlapKind.Beam: return $"{name}は背が高いので、梁の下（少し暗い床）には置けません。ほかの床へ動かしてください";
                default: return TextOf(name, NameOf(layout, overlap.OtherPlacementId));
            }
        }

        private static string TextOf(string name, string other)
        {
            return name == other ? $"{name}どうしが重なっています。離してください" : $"{name}と{other}が重なっています。離してください";
        }

        private static string TextOf(RoomLayout layout, IReadOnlyList<PassageGoal> goals, IReadOnlyList<string> blockers, bool isEntranceCovered)
        {
            var names = string.Join("と", blockers.Select(id => NameOf(layout, id)).Distinct());
            return isEntranceCovered
                ? $"玄関がふさがっています。{names}を動かしてください"
                : $"{string.Join("と", goals.Select(goal => goal.Name))}まで歩いて行けません。{names}を動かして、道を空けてください";
        }

        private static string NameOf(RoomLayout layout, string placementId) => layout.Get(placementId).Furniture.Name;
    }
}
