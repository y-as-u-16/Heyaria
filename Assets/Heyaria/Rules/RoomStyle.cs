using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>部屋の雰囲気。お題と、色を選んでいない家具の色が決まる。</summary>
    public sealed class RoomStyle
    {
        private readonly Dictionary<string, FurnitureColor> colorByFurniture;

        /// <param name="id">ID。</param>
        /// <param name="name">選ぶときに出す名前。</param>
        /// <param name="theme">お題。</param>
        /// <param name="colors">家具の種類の ID ごとの、最初の色。省いた家具は <see cref="Furniture.Colors"/> の先頭になる。</param>
        public RoomStyle(string id, string name, Theme theme, IReadOnlyDictionary<string, FurnitureColor> colors)
        {
            Id = id;
            Name = name;
            Theme = theme;
            colorByFurniture = colors.ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        public string Id { get; }

        public string Name { get; }

        public Theme Theme { get; }

        /// <summary>色を選んでいない家具の色。色を選べない家具は null。</summary>
        public FurnitureColor ColorOf(Furniture furniture)
        {
            return colorByFurniture.TryGetValue(furniture.Id, out var color) ? color : furniture.Colors.FirstOrDefault();
        }
    }
}
