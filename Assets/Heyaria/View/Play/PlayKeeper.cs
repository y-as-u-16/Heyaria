using System;
using System.IO;
using Heyaria.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>
    /// 飾っている依頼とアルバムの写真を、端末の中のファイルに残す。読み書きに失敗しても例外を外へ出さない。
    /// </summary>
    public sealed class PlayKeeper
    {
        private const string RecordName = "play.json";
        private const string BrokenSuffix = ".broken";
        private const string AlbumFolder = "album";

        private readonly string recordPath;
        private readonly string albumPath;

        /// <param name="folder">保存する場所。</param>
        public PlayKeeper(string folder)
        {
            recordPath = Path.Combine(folder, RecordName);
            albumPath = Path.Combine(folder, AlbumFolder);
        }

        /// <summary>まだ一度も、どの部屋を飾るかを選んでいないか。依頼が無かった前の版から続けて遊ぶときも true。</summary>
        public bool IsFirstTime => !File.Exists(recordPath);

        /// <summary>記録を読む。壊れていれば、写真との対応を失わないように別の名前で残し、空の記録を返す。</summary>
        public PlayRecord Load(out bool isUnreadable)
        {
            isUnreadable = false;
            try
            {
                return IsFirstTime ? PlayRecord.Empty : PlayRecord.FromJson(File.ReadAllText(recordPath));
            }
            catch (Exception exception) when (exception is RoomDataException || SafeFile.IsFileError(exception))
            {
                Debug.LogWarning($"遊びの記録を読めませんでした: {exception.Message}");
                isUnreadable = true;
                Try(() => File.Copy(recordPath, recordPath + BrokenSuffix, true), "壊れた記録を残せませんでした");
                return PlayRecord.Empty;
            }
        }

        /// <returns>保存できたか。</returns>
        public bool Save(PlayRecord record) => Try(() => SafeFile.Write(recordPath, record.ToJson()), "遊びの記録を保存できませんでした");

        /// <returns>写真のファイル名。残せなければ null。</returns>
        public string SavePhoto(string requestId, byte[] jpg)
        {
            if (jpg == null || jpg.Length == 0) return null;

            var name = UnusedName(requestId);
            return Try(() =>
            {
                Directory.CreateDirectory(albumPath);
                File.WriteAllBytes(Path.Combine(albumPath, name), jpg);
            }, "写真を保存できませんでした") ? name : null;
        }

        /// <param name="entry">アルバムの記録。</param>
        /// <param name="width">横幅。たくさん並べるときは、小さくしてメモリを節約する。</param>
        /// <returns>写真。使い終わったら捨てる。読めなければ null。</returns>
        public Texture2D LoadPhoto(AlbumEntry entry, int width)
        {
            if (entry.Photo == null) return null;

            var full = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                var isRead = false;
                Try(() => isRead = full.LoadImage(File.ReadAllBytes(Path.Combine(albumPath, entry.Photo))), "写真を読めませんでした");
                return isRead ? Shrink(full, width) : null;
            }
            finally
            {
                // Destroy はフレームの終わりまで残すので、アルバムを開いたときに全件分の大きな写真がたまる
                Object.DestroyImmediate(full);
            }
        }

        private string UnusedName(string requestId)
        {
            for (var number = 1; ; number++)
            {
                var name = $"{requestId}-{number}.jpg";
                if (!File.Exists(Path.Combine(albumPath, name))) return name;
            }
        }

        private static Texture2D Shrink(Texture2D full, int width)
        {
            var size = new Vector2Int(width, Mathf.RoundToInt((float)width * full.height / full.width));
            var target = RenderTexture.GetTemporary(size.x, size.y);
            var active = RenderTexture.active;
            try
            {
                Graphics.Blit(full, target);
                RenderTexture.active = target;
                var small = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                small.ReadPixels(new Rect(Vector2.zero, size), 0, 0);
                small.Apply(false, true);
                return small;
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static bool Try(Action action, string failure)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception exception) when (SafeFile.IsFileError(exception))
            {
                Debug.LogWarning($"{failure}: {exception.Message}");
                return false;
            }
        }
    }
}
