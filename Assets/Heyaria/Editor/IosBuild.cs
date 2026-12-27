using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>iOS 向けの Xcode プロジェクトを書き出す。scripts/build-ios.sh から呼ぶ。</summary>
    public static class IosBuild
    {
        public static void ExportForDevice() => ExportAndQuit(iOSSdkVersion.DeviceSDK, "Builds/iOS-device");

        public static void ExportForSimulator() => ExportAndQuit(iOSSdkVersion.SimulatorSDK, "Builds/iOS-simulator");

        /// <summary>画面を出して動かす Unity は、例外が出ても終わらない。成否を終了コードにして自分で閉じる。</summary>
        private static void ExportAndQuit(iOSSdkVersion sdk, string folder)
        {
            var exitCode = 0;
            try
            {
                Export(sdk, folder);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }

            EditorApplication.Exit(exitCode);
        }

        private static void Export(iOSSdkVersion sdk, string folder)
        {
            var originalSdk = PlayerSettings.iOS.sdkVersion;
            var originalArchitecture = PlayerSettings.iOS.simulatorSdkArchitecture;
            try
            {
                PlayerSettings.iOS.sdkVersion = sdk;
                // 既定の x86_64 では、Apple シリコンの Mac のシミュレータに入らない
                PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
                var report = BuildPipeline.BuildPlayer(scenes, folder, BuildTarget.iOS, BuildOptions.None);
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"iOS の書き出しに失敗しました: {report.summary.result}");
            }
            finally
            {
                PlayerSettings.iOS.sdkVersion = originalSdk;
                PlayerSettings.iOS.simulatorSdkArchitecture = originalArchitecture;
            }
        }
    }
}
