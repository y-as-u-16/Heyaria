using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>棚に立てたり、机に重ねたりする本。同じ種なら、いつも同じ並びになる。</summary>
    internal static class BookRow
    {
        private const float ThinnestBook = 0.055f;
        private const float ThickestBook = 0.11f;
        private const float LowestBook = 0.68f;
        private const float Gap = 0.004f;
        private const float CoverThickness = 0.012f;

        /// <summary>左端から詰めて立てる。</summary>
        /// <param name="recipe">足す先。</param>
        /// <param name="coverSlots">表紙のマテリアルの番号。</param>
        /// <param name="start">いちばん左の本の、左下の手前の角。</param>
        /// <param name="room">並べる幅・いちばん高い本の高さ・奥行き。</param>
        /// <param name="seed">並び方の種。</param>
        public static void Stand(FurnitureRecipe recipe, int[] coverSlots, Vector3 start, Vector3 room, int seed)
        {
            var random = new System.Random(seed);
            float Between(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

            var left = start.x;
            while (true)
            {
                var size = new Vector3(Between(ThinnestBook, ThickestBook), room.y * Between(LowestBook, 1f), room.z * Between(0.8f, 1f));
                if (left + size.x > start.x + room.x) return;

                recipe.FlatBox(coverSlots[random.Next(coverSlots.Length)], new Vector3(left + size.x / 2f, start.y + size.y / 2f, start.z + room.z - size.z / 2f), size);
                left += size.x + Gap;
            }
        }

        /// <summary>横に寝かせて重ねる。下から順に、少しずつ小さくする。</summary>
        /// <param name="recipe">足す先。</param>
        /// <param name="coverSlots">下から順の、表紙のマテリアルの番号。</param>
        /// <param name="pageSlot">紙のマテリアルの番号。</param>
        /// <param name="foot">いちばん下の本の、底の中央。</param>
        /// <param name="size">いちばん下の本の大きさ。</param>
        public static void Stack(FurnitureRecipe recipe, int[] coverSlots, int pageSlot, Vector3 foot, Vector3 size)
        {
            for (var i = 0; i < coverSlots.Length; i++)
            {
                var shrink = 1f - 0.12f * i;
                var book = new Vector3(size.x * shrink, size.y, size.z * shrink);
                var bottom = foot + Vector3.up * (size.y * i);
                recipe.FlatBox(pageSlot, bottom + Vector3.up * (size.y / 2f), new Vector3(book.x - 0.03f, size.y - CoverThickness, book.z - 0.03f));
                foreach (var height in new[] { CoverThickness / 2f, size.y - CoverThickness / 2f })
                {
                    recipe.FlatBox(coverSlots[i], bottom + Vector3.up * height, new Vector3(book.x, CoverThickness, book.z));
                }
            }
        }
    }
}
