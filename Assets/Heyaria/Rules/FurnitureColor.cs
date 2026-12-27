using System;
using System.Text.RegularExpressions;

namespace Heyaria.Rules
{
    /// <summary>家具に選べる色。</summary>
    public sealed class FurnitureColor
    {
        private static readonly Regex HexPattern = new Regex(@"\A#[0-9A-Fa-f]{6}\z");

        public FurnitureColor(string id, string name, string hex)
        {
            if (!HexPattern.IsMatch(hex)) throw new RoomDataException($"色は #D8CDBC のように、# と 6 桁で書いてください（今の値: {hex}）", "hex");

            Id = id;
            Name = name;
            Red = ByteAt(hex, 1);
            Green = ByteAt(hex, 3);
            Blue = ByteAt(hex, 5);
        }

        public string Id { get; }

        public string Name { get; }

        public byte Red { get; }

        public byte Green { get; }

        public byte Blue { get; }

        private static byte ByteAt(string hex, int start) => Convert.ToByte(hex.Substring(start, 2), 16);
    }
}
