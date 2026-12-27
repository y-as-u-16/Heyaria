using System;
using System.IO;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>画像を共有の画面に渡す流れ。終わるまで次の共有を始めず、失敗しても例外を外へ出さない。</summary>
    public sealed class PhotoSharing
    {
        private readonly IShareSheet sheet;
        private readonly string path;

        /// <param name="sheet">端末の共有の画面。</param>
        /// <param name="path">画像を置く場所。共有のたびに上書きする。</param>
        public PhotoSharing(IShareSheet sheet, string path)
        {
            this.sheet = sheet;
            this.path = path;
        }

        /// <summary>結果を画面で知らせる。引数は文。</summary>
        public event Action<string> Noticed;

        public bool IsBusy { get; private set; }

        /// <summary>共有を始める。前の共有が終わっていなければ false。始めたら、必ず <see cref="Send"/> を呼ぶ。</summary>
        public bool TryBegin()
        {
            if (IsBusy) return false;

            IsBusy = true;
            return true;
        }

        /// <param name="png">書き出した画像。作れなかったら null。</param>
        public void Send(byte[] png)
        {
            if (png == null || png.Length == 0)
            {
                Fail();
                return;
            }

            try
            {
                File.WriteAllBytes(path, png);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"画像を書き出せませんでした: {exception.Message}");
                Fail();
                return;
            }

            sheet.Open(path, Finish);
        }

        private void Fail()
        {
            IsBusy = false;
            Noticed?.Invoke("画像を作れませんでした。もう一度お試しください");
        }

        private void Finish(ShareResult result)
        {
            IsBusy = false;
            switch (result)
            {
                case ShareResult.SavedToPhotos:
                    Noticed?.Invoke("写真に保存しました");
                    break;
                case ShareResult.PhotosFailed:
                    Noticed?.Invoke("写真に保存できませんでした。設定アプリで、Heyaria に写真への追加を許可してください");
                    break;
                case ShareResult.Failed:
                    Noticed?.Invoke("共有できませんでした。もう一度お試しください");
                    break;
            }
        }
    }
}
