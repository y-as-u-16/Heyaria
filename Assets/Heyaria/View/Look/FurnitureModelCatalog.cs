using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具の種類の ID から見た目を引く一覧。Editor の FurnitureRecipe から作るので、手では直さない。</summary>
    public sealed class FurnitureModelCatalog : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string furnitureId;
            public FurnitureModel model;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public IEnumerable<string> FurnitureIds => entries.Select(entry => entry.furnitureId);

        /// <summary>まだ見た目の無い家具なら null を返す。</summary>
        public FurnitureModel Find(string furnitureId)
        {
            return entries.FirstOrDefault(entry => entry.furnitureId == furnitureId).model;
        }
    }
}
