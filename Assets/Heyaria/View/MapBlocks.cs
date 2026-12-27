using System.Collections.Generic;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>同じ種類のマスが横に続く範囲。</summary>
    public readonly struct MapBlock
    {
        public MapBlock(CellKind kind, CellRect cells)
        {
            Kind = kind;
            Cells = cells;
        }

        public CellKind Kind { get; }

        public CellRect Cells { get; }
    }

    public static class MapBlocks
    {
        /// <summary>間取りを、描く数が少なくて済むように横長の範囲に分ける。建物の外は含めない。</summary>
        public static IEnumerable<MapBlock> Split(RoomMap map)
        {
            for (var y = 0; y < map.Depth; y++)
            {
                var start = 0;
                for (var x = 1; x <= map.Width; x++)
                {
                    var kind = map.KindAt(new GridPoint(start, y));
                    if (x < map.Width && map.KindAt(new GridPoint(x, y)) == kind) continue;

                    if (kind != CellKind.Outside) yield return new MapBlock(kind, new CellRect(new GridPoint(start, y), x - start, 1));
                    start = x;
                }
            }
        }
    }
}
