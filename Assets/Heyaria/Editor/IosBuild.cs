using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Heyaria.Editor
{
    /// <summary>iOS 向けの Xcode プロジェクトを書き出す。scripts/build-ios.sh から呼ぶ。</summary>
    public static class IosBuild
    {
        public static void ExportForDevice() => Export(iOSSdkVersion.DeviceSDK, "Builds/iOS-device");

        public static void ExportForSimulator() => Export(iOSSdkVersion.SimulatorSDK, "Builds/iOS-simulator");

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
