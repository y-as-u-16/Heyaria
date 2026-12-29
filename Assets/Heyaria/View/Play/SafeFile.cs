using System;
using System.IO;

namespace Heyaria.View
{
    /// <summary>端末の中のファイルの読み書き。</summary>
    internal static class SafeFile
    {
        /// <summary>書いている途中でアプリが終わっても前の中身が残るように、別のファイルに書いてから入れ替える。</summary>
        public static void Write(string path, string text)
        {
            var draft = path + ".new";
            File.WriteAllText(draft, text);
            if (File.Exists(path)) File.Replace(draft, path, null);
            else File.Move(draft, path);
        }

        /// <summary>空きが無い、許可が無いなど、アプリの不具合ではない失敗か。</summary>
        public static bool IsFileError(Exception exception) => exception is IOException || exception is UnauthorizedAccessException;
    }
}
