using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>部屋の配置の、戻せる分とやり直せる分。変えると新しい履歴を返す。</summary>
    public sealed class LayoutHistory
    {
        /// <summary>続けて戻せる回数。</summary>
        public const int MaxSteps = 100;

        private readonly IReadOnlyList<LayoutStep> past;
        private readonly IReadOnlyList<LayoutStep> future;

        /// <param name="layout">始まりの配置。これより前には戻せない。</param>
        /// <param name="movedId">最後に動かした家具の配置 ID。無ければ null。</param>
        public LayoutHistory(RoomLayout layout, string movedId = null) : this(new LayoutStep[0], new LayoutStep(layout, movedId), new LayoutStep[0])
        {
        }

        private LayoutHistory(IReadOnlyList<LayoutStep> past, LayoutStep current, IReadOnlyList<LayoutStep> future)
        {
            this.past = past;
            this.future = future;
            Current = current;
        }

        /// <summary>今の配置。</summary>
        public LayoutStep Current { get; }

        /// <summary>戻せる分が残っているか。</summary>
        public bool CanUndo => past.Count > 0;

        /// <summary>戻した分が残っていて、やり直せるか。</summary>
        public bool CanRedo => future.Count > 0;

        /// <summary>1 つ変えたあとの履歴。やり直せる分は消える。見た目が同じなら、戻す回数には数えない。</summary>
        public LayoutHistory Changed(RoomLayout layout, string movedId)
        {
            var next = new LayoutStep(layout, movedId);
            if (LooksSame(Current.Layout, layout)) return new LayoutHistory(past, next, future);

            return new LayoutHistory(past.Append(Current).Skip(past.Count + 1 - MaxSteps).ToList(), next, new LayoutStep[0]);
        }

        /// <summary>1 つ戻す。戻せなければ、そのまま返す。</summary>
        public LayoutHistory Undone()
        {
            return CanUndo ? new LayoutHistory(past.Take(past.Count - 1).ToList(), past[past.Count - 1], future.Prepend(Current).ToList()) : this;
        }

        /// <summary>戻した分を 1 つやり直す。やり直せなければ、そのまま返す。</summary>
        public LayoutHistory Redone()
        {
            return CanRedo ? new LayoutHistory(past.Append(Current).ToList(), future[0], future.Skip(1).ToList()) : this;
        }

        private static bool LooksSame(RoomLayout one, RoomLayout other)
        {
            return one.Style == other.Style && one.Placements.Count == other.Placements.Count && one.Placements.Zip(other.Placements, LooksSame).All(isSame => isSame);
        }

        private static bool LooksSame(PlacedFurniture one, PlacedFurniture other)
        {
            return one.Id == other.Id && one.Position.Equals(other.Position) && one.Rotation == other.Rotation && one.Color == other.Color;
        }
    }

    /// <summary>履歴に残す配置 1 つ。</summary>
    public sealed class LayoutStep
    {
        internal LayoutStep(RoomLayout layout, string movedId)
        {
            Layout = layout;
            MovedId = movedId;
        }

        /// <summary>そのときの配置。</summary>
        public RoomLayout Layout { get; }

        /// <summary>最後に動かした家具の配置 ID。通り道をふさいだ家具を選ぶのに使う。無ければ null。</summary>
        public string MovedId { get; }
    }
}
