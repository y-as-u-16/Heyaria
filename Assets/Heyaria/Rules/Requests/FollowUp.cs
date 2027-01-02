using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>前に引き渡した部屋から始まる、つづきの依頼であること。</summary>
    public sealed class FollowUp
    {
        private readonly IReadOnlyList<Memory> memories;

        /// <param name="requestId">前の依頼の ID。その部屋から始まる。</param>
        /// <param name="memories">前から残した所と変えた所に気づいて言うセリフ。先に書いたものを優先する。</param>
        public FollowUp(string requestId, IEnumerable<Memory> memories)
        {
            RequestId = requestId;
            this.memories = memories.ToList();
        }

        /// <summary>前の依頼の ID。</summary>
        public string RequestId { get; }

        /// <summary>残した所と変えた所のセリフを、あれば 1 つずつ返す。</summary>
        internal IEnumerable<string> WordsFor(RoomLayout layout, RoomLayout before)
        {
            return new[] { true, false }
                .Select(isKept => memories.FirstOrDefault(memory => memory.IsKept == isKept && IsSamePlace(layout, before, memory.Furniture) == isKept))
                .Where(memory => memory != null)
                .Select(memory => memory.Words);
        }

        private static bool IsSamePlace(RoomLayout layout, RoomLayout before, Furniture furniture)
        {
            return SpotsOf(layout, furniture).SetEquals(SpotsOf(before, furniture));
        }

        private static HashSet<(GridPoint, int, int)> SpotsOf(RoomLayout layout, Furniture furniture)
        {
            return new HashSet<(GridPoint, int, int)>(layout.Placements.Where(item => item.Furniture.Id == furniture.Id).Select(item => (item.Position, item.Footprint.Width, item.Footprint.Depth)));
        }
    }

    /// <summary>前の部屋と比べて言うセリフ 1 つ。</summary>
    public sealed class Memory
    {
        /// <param name="furniture">比べる家具。しまえる小物は、数が変わるので使えない。</param>
        /// <param name="isKept">前と同じマスにあるときに言うか。false なら、変わったときに言う。</param>
        /// <param name="words">セリフ。</param>
        public Memory(Furniture furniture, bool isKept, string words)
        {
            if (furniture.IsAccessory) throw new RoomDataException($"比べられるのは limit の無い家具だけです（今の値: {furniture.Id}）", "furniture");

            Furniture = furniture;
            IsKept = isKept;
            Words = words;
        }

        public Furniture Furniture { get; }

        public bool IsKept { get; }

        public string Words { get; }
    }
}
