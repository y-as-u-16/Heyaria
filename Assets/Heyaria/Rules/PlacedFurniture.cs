namespace Heyaria.Rules
{
    /// <summary>部屋に置いた家具 1 つ。同じ種類を 2 つ置けるので、家具の種類とは別の ID を持つ。</summary>
    public sealed class PlacedFurniture
    {
        public PlacedFurniture(string id, Furniture furniture, GridPoint position, Rotation rotation)
        {
            Id = id;
            Furniture = furniture;
            Position = position;
            Rotation = rotation;
        }

        public string Id { get; }

        public Furniture Furniture { get; }

        /// <summary>回したあとの範囲の左上のマス。</summary>
        public GridPoint Position { get; }

        public Rotation Rotation { get; }

        public CellRect Footprint => Rotation.IsSideways()
            ? new CellRect(Position, Furniture.Depth, Furniture.Width)
            : new CellRect(Position, Furniture.Width, Furniture.Depth);

        internal PlacedFurniture MovedTo(GridPoint position) => new PlacedFurniture(Id, Furniture, position, Rotation);

        /// <summary>中心を保って 90 度回す。ずらす量の端数は切り捨てるので、4 回まわすと元の位置に戻る。</summary>
        internal PlacedFurniture Turned(TurnDirection direction)
        {
            var before = Footprint;
            var position = Position.Offset((before.Width - before.Depth) / 2, (before.Depth - before.Width) / 2);
            return new PlacedFurniture(Id, Furniture, position, Rotation.Turned(direction));
        }
    }
}
