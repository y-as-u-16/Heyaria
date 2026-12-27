using System;

namespace Heyaria.Rules
{
    /// <summary>部屋や家具のデータがおかしいときのエラー。JSON から読んだときは、メッセージに場所と理由が入る。</summary>
    public sealed class RoomDataException : Exception
    {
        public RoomDataException(string message, Exception innerException = null)
            : this(message, "", innerException)
        {
        }

        internal RoomDataException(string message, string field, Exception innerException = null)
            : base(message, innerException)
        {
            Field = field;
        }

        /// <summary>おかしな値の項目。組み立てていた値から見た JSON の場所（例: goals[0].cells[1]）で、分からなければ空。</summary>
        internal string Field { get; }
    }
}
