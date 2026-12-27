using System;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using UnityEngine;
#endif

namespace Heyaria.View
{
    /// <summary>iPhone の共有の画面。エディタでは開かず、画像の場所をログに出す。</summary>
    internal sealed class DeviceShareSheet : IShareSheet
    {
#if UNITY_IOS && !UNITY_EDITOR
        private static Action<ShareResult> finished;

        private delegate void NativeCallback(int result);

        public void Open(string imagePath, Action<ShareResult> onFinished)
        {
            finished = onFinished;
            HeyariaOpenShareSheet(imagePath, OnFinished);
        }

        [DllImport("__Internal")]
        private static extern void HeyariaOpenShareSheet(string imagePath, NativeCallback callback);

        // IL2CPP では、ネイティブから呼ばれるメソッドは static にして印を付ける
        [AOT.MonoPInvokeCallback(typeof(NativeCallback))]
        private static void OnFinished(int result) => finished?.Invoke((ShareResult)result);
#else
        public void Open(string imagePath, Action<ShareResult> onFinished)
        {
            Debug.Log($"共有する画像: {imagePath}");
            onFinished(ShareResult.Shared);
        }
#endif
    }
}
