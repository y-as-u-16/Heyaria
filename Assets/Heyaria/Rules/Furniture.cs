using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>家具の種類。大きさは回していないときのマス数。</summary>
    public sealed class Furniture
    {
        public const int MaxSize = 100;
        public const int MaxLimit = 99;

        public Furniture(string id, string name, int width, int depth, bool isTall = false, bool isFlat = false, bool isWalkable = false,
            int? limit = null, IEnumerable<FurnitureColor> colors = null, bool isSoft = false)
        {
            RequireSize("width", width);
            RequireSize("depth", depth);
            if (limit != null) RequireLimit(limit.Value);
            Id = id;
            Name = name;
            Width = width;
            Depth = depth;
            IsTall = isTall;
            IsFlat = isFlat;
            IsWalkable = isWalkable;
            IsSoft = isSoft;
            Limit = limit ?? 0;
            Colors = (colors ?? Enumerable.Empty<FurnitureColor>()).ToList().AsReadOnly();
            UniqueIds.ToDictionary(Colors, color => color.Id, "colors");
        }

        public string Id { get; }

        public string Name { get; }

        public int Width { get; }

        public int Depth { get; }

        /// <summary>背が高く、梁の下に置けない。</summary>
        public bool IsTall { get; }

        /// <summary>ラグのように、ほかの家具の下に敷ける。</summary>
        public bool IsFlat { get; }

        /// <summary>またいで歩けるので、通り道をふさがない。</summary>
        public bool IsWalkable { get; }

        /// <summary>布でできていて、置いた音がやわらかい。</summary>
        public bool IsSoft { get; }

        /// <summary>遊ぶ人が足せる数。足したりしまったりできない家具は 0。</summary>
        public int Limit { get; }

        /// <summary>自由に足したりしまったりできる小物か。</summary>
        public bool IsAccessory => Limit > 0;

        /// <summary>選べる色。先頭が最初の色で、色を選べない家具は空。</summary>
        public IReadOnlyList<FurnitureColor> Colors { get; }

        private static void RequireLimit(int value)
        {
            if (value < 1 || value > MaxLimit) throw new RoomDataException($"limit は 1 以上 {MaxLimit} 以下にしてください（今の値: {value}）", "limit");
        }

        private static void RequireSize(string label, int value)
        {
            if (value < 1 || value > MaxSize)
            {
                throw new RoomDataException($"{label} は 1 以上 {MaxSize} 以下にしてください（今の値: {value}）", label);
            }
        }
    }
}
