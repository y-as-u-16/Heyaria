using System;
using System.Collections.Generic;
using System.IO;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>飾った部屋を、端末の中のファイルに残す。読み書きに失敗しても例外を外へ出さず、遊び続けられるようにする。</summary>
    public sealed class RoomKeeper
    {
        private readonly string path;
        private RoomLayout keptLayout;
        private bool isFailing;

        public RoomKeeper(string path)
        {
            this.path = path;
        }

        /// <summary>保存できなかった。続けて失敗しても、もう一度保存できるまでは 1 回だけ知らせる。</summary>
        public event Action Failed;

        /// <summary>この部屋に手を付けたことがあるか。</summary>
        public bool HasRoom => isFailing || File.Exists(path);

        /// <summary>保存した配置を読む。保存していないか、読めなければ、最初の配置を返す。保存できていない配置があれば、それを返す。</summary>
        /// <param name="initial">部屋の最初の配置。</param>
        /// <param name="catalog">今の家具の一覧。</param>
        /// <param name="styles">今の雰囲気の一覧。</param>
        /// <param name="isUnreadable">保存してあるのに読めなかったか。</param>
        public RoomLayout Load(RoomLayout initial, FurnitureCatalog catalog, IEnumerable<RoomStyle> styles, out bool isUnreadable)
        {
            isUnreadable = false;
            if (isFailing) return keptLayout;

            keptLayout = initial;
            try
            {
                if (File.Exists(path)) keptLayout = RoomSave.FromJson(File.ReadAllText(path), initial, catalog, styles);
            }
            catch (Exception exception) when (exception is RoomDataException || SafeFile.IsFileError(exception))
            {
                Debug.LogWarning($"保存した部屋を読めませんでした: {exception.Message}");
                isUnreadable = true;
            }

            return keptLayout;
        }

        /// <summary>前に保存したときから変わっていれば保存する。毎フレーム呼んでよい。</summary>
        public void Keep(RoomLayout layout)
        {
            if (ReferenceEquals(keptLayout, layout)) return;

            // 失敗しても覚える。次に配置が変わるまで、毎フレーム書き直さないため
            keptLayout = layout;
            Write();
        }

        /// <summary>保存できていない配置があれば、もう一度保存してみる。</summary>
        public void Retry()
        {
            if (isFailing) Write();
        }

        private void Write()
        {
            try
            {
                SafeFile.Write(path, RoomSave.ToJson(keptLayout));
                isFailing = false;
            }
            catch (Exception exception) when (SafeFile.IsFileError(exception))
            {
                Debug.LogWarning($"部屋を保存できませんでした: {exception.Message}");
                if (isFailing) return;

                isFailing = true;
                Failed?.Invoke();
            }
        }
    }
}
