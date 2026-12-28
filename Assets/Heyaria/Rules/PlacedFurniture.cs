using System;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>部屋に置いた家具 1 つ。同じ種類を 2 つ置けるので、家具の種類とは別の ID を持つ。</summary>
    public sealed class PlacedFurniture
    {
        public PlacedFurniture(string id, Furniture furniture, GridPoint position, Rotation rotation)
            : this(id, furniture, position, rotation, furniture.Colors.FirstOrDefault(), false)
        {
        }

        private PlacedFurniture(string id, Furniture furniture, GridPoint position, Rotation rotation, FurnitureColor color, bool isPainted)
        {
            Id = id;
            Furniture = furniture;
            Position = position;
            Rotation = rotation;
            Color = color;
            IsPainted = isPainted;
        }

        public string Id { get; }

        public Furniture Furniture { get; }

        /// <summary>回したあとの範囲の左上のマス。</summary>
        public GridPoint Position { get; }

        public Rotation Rotation { get; }

        /// <summary>今の色。色を選べない家具は null。</summary>
        public FurnitureColor Color { get; }

        /// <summary>遊ぶ人が色を選んだか。選んでいなければ、雰囲気に合わせて色が変わる。</summary>
        public bool IsPainted { get; }

        public CellRect Footprint => Rotation.IsSideways()
            ? new CellRect(Position, Furniture.Depth, Furniture.Width)
            : new CellRect(Position, Furniture.Width, Furniture.Depth);

        internal PlacedFurniture MovedTo(GridPoint position) => new PlacedFurniture(Id, Furniture, position, Rotation, Color, IsPainted);

        /// <exception cref="ArgumentException">その家具では選べない色。</exception>
        internal PlacedFurniture Painted(string colorId)
        {
            var color = Furniture.Colors.FirstOrDefault(item => item.Id == colorId);
            return color != null
                ? new PlacedFurniture(Id, Furniture, Position, Rotation, color, true)
                : throw new ArgumentException($"家具 \"{Furniture.Id}\" に色 \"{colorId}\" はありません");
        }

        /// <summary>色を選んでいなければ、雰囲気に合う色にする。</summary>
        internal PlacedFurniture DressedFor(RoomStyle style)
        {
            var color = style.ColorOf(Furniture);
            return IsPainted || color == Color ? this : new PlacedFurniture(Id, Furniture, Position, Rotation, color, false);
        }

        /// <summary>中心を保って 90 度回す。ずらす量の端数は切り捨てるので、4 回まわすと元の位置に戻る。</summary>
        internal PlacedFurniture Turned(TurnDirection direction)
        {
            var before = Footprint;
            var position = Position.Offset((before.Width - before.Depth) / 2, (before.Depth - before.Width) / 2);
            return new PlacedFurniture(Id, Furniture, position, Rotation.Turned(direction), Color, IsPainted);
        }
    }
}
