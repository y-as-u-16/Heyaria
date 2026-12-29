#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Heyaria.Editor
{
    /// <summary>書き出した Xcode プロジェクトの Info.plist に、Unity の設定画面に無い項目を足す。</summary>
    internal static class IosInfoPlist
    {
        private const string Language = "ja";

        [PostProcessBuild]
        private static void Complete(BuildTarget target, string folder)
        {
            if (target != BuildTarget.iOS) return;

            var path = Path.Combine(folder, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            // 無いと、共有の画面で「画像を保存」を選んだときに iOS がアプリを終わらせる
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "飾った部屋の画像を、写真に保存するために使います。");
            // 指定しないと、iOS が出す共有の画面が英語になる
            plist.root.SetString("CFBundleDevelopmentRegion", Language);
            plist.root.CreateArray("CFBundleLocalizations").AddString(Language);
            // 通信も独自の暗号も使わない。無いと、TestFlight がビルドごとに輸出の申告を待って止まる
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(path);
        }
    }
}
#endif
