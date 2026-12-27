using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>使える家具の一覧。</summary>
    public sealed class FurnitureCatalog
    {
        private readonly Dictionary<string, Furniture> byId;

        public FurnitureCatalog(IEnumerable<Furniture> furniture)
        {
            Furniture = furniture.ToList().AsReadOnly();
            byId = UniqueIds.ToDictionary(Furniture, item => item.Id, "furniture");
        }

        public IReadOnlyList<Furniture> Furniture { get; }

        public bool TryGet(string id, out Furniture furniture) => byId.TryGetValue(id, out furniture);
    }
}
