using System;
using System.Linq;

namespace Heyaria.Rules.Tests
{
    /// <summary>条件を満たす置き方を、家具をでたらめに置き直しながら探す（焼きなまし法）。種が同じなら、いつも同じ順に試す。</summary>
    internal static class LayoutSearch
    {
        private const int StepsPerTry = 4000;
        private const double StartHeat = 1.5;
        private const double EndHeat = 0.05;

        /// <param name="initial">始めの配置。</param>
        /// <param name="countLeft">まだ満たしていない条件の数。</param>
        /// <param name="tries">始めからやり直す回数の上限。</param>
        /// <param name="seed">乱数の種。</param>
        /// <returns>重ならず、通り道をふさがず、条件をすべて満たす置き方。見つからなければ null。</returns>
        public static RoomLayout Find(RoomLayout initial, Func<RoomLayout, int> countLeft, int tries, int seed = 1)
        {
            var random = new Random(seed);
            return Enumerable.Range(0, tries).Select(_ => Try(initial, countLeft, random)).FirstOrDefault(found => found != null);
        }

        /// <summary>1 つを置き直す。選んだ色は残す。</summary>
        public static RoomLayout Replace(RoomLayout layout, PlacedFurniture changed)
        {
            var replaced = new RoomLayout(layout.Room, layout.Placements.Select(item => item.Id == changed.Id ? changed : item), layout.Style);
            var before = layout.Get(changed.Id);
            return before.IsPainted && !changed.IsPainted ? replaced.Paint(before.Id, before.Color.Id) : replaced;
        }

        private static RoomLayout Try(RoomLayout initial, Func<RoomLayout, int> countLeft, Random random)
        {
            var layout = initial;
            var cost = CostOf(layout, countLeft);
            for (var step = 0; step < StepsPerTry && cost > 0; step++)
            {
                var candidate = Shuffled(layout, random);
                var candidateCost = CostOf(candidate, countLeft);
                var heat = StartHeat * (1.0 - (double)step / StepsPerTry) + EndHeat;
                if (candidateCost > cost && random.NextDouble() >= Math.Exp((cost - candidateCost) / heat)) continue;

                layout = candidate;
                cost = candidateCost;
            }

            return cost == 0 ? layout : null;
        }

        private static RoomLayout Shuffled(RoomLayout layout, Random random)
        {
            var item = layout.Placements[random.Next(layout.Placements.Count)];
            var rotations = new[] { Rotation.Deg0, Rotation.Deg90, Rotation.Deg180, Rotation.Deg270 };
            var turned = new PlacedFurniture(item.Id, item.Furniture, item.Position, rotations[random.Next(rotations.Length)]);
            var map = layout.Room.Map;
            var position = new GridPoint(random.Next(map.Width - turned.Footprint.Width + 1), random.Next(map.Depth - turned.Footprint.Depth + 1));
            return Replace(layout, new PlacedFurniture(item.Id, item.Furniture, position, turned.Rotation));
        }

        private static int CostOf(RoomLayout layout, Func<RoomLayout, int> countLeft)
        {
            var report = PlacementRules.InspectAll(layout);
            return report.Overlaps.Count + report.BlockedGoals.Count + countLeft(layout);
        }
    }
}
