namespace Heyaria.Rules
{
    /// <summary>家具の種類。大きさは回していないときのマス数。</summary>
    public sealed class Furniture
    {
        public const int MaxSize = 100;

        public Furniture(string id, string name, int width, int depth, bool isTall = false, bool isFlat = false, bool isWalkable = false)
        {
            RequireSize("width", width);
            RequireSize("depth", depth);
            Id = id;
            Name = name;
            Width = width;
            Depth = depth;
            IsTall = isTall;
            IsFlat = isFlat;
            IsWalkable = isWalkable;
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

        private static void RequireSize(string label, int value)
        {
            if (value < 1 || value > MaxSize)
            {
                throw new RoomDataException($"{label} は 1 以上 {MaxSize} 以下にしてください（今の値: {value}）", label);
            }
        }
    }
}
