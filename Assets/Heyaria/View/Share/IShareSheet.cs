using System;

namespace Heyaria.View
{
    public enum ShareResult
    {
        Cancelled,
        Shared,
        SavedToPhotos,
        Failed,

        /// <summary>写真への追加が許可されていないなどで、写真に保存できなかった。</summary>
        PhotosFailed,
    }

    /// <summary>端末の共有の画面。</summary>
    public interface IShareSheet
    {
        /// <param name="imagePath">共有する画像のファイル。</param>
        /// <param name="onFinished">閉じたら呼ぶ。開けなかったときも <see cref="ShareResult.Failed"/> で呼ぶ。</param>
        void Open(string imagePath, Action<ShareResult> onFinished);
    }
}
