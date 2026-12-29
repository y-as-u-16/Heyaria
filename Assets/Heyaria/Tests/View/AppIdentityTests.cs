using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Heyaria.View.Tests
{
    /// <summary>TestFlight に送るときに弾かれる設定の抜けを、書き出す前に見つける。</summary>
    public class AppIdentityTests
    {
        private const int IconPixels = 1024;
        private const int WidthOffset = 16;
        private const int HeightOffset = 20;
        private const int ColorTypeOffset = 25;
        private const byte OpaqueColor = 2;

        [Test]
        public void アプリの名前とBundleIDが登録するものと同じ()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Heyaria"));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS), Is.EqualTo("com.egi-engineer.Heyaria"));
        }

        // 切れていると、Unity の Player の設定画面を開いただけで Bundle ID が既定の名前に戻る
        [Test]
        public void BundleIDを既定の名前に戻さない設定になっている()
        {
            Assert.That(File.ReadAllText("ProjectSettings/ProjectSettings.asset"), Does.Contain("overrideDefaultApplicationIdentifier: 1"));
        }

        [Test]
        public void アイコンは1024ピクセル四方で透過を持たない()
        {
            var icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.That(icons, Has.Length.EqualTo(1));
            Assert.That(icons[0], Is.Not.Null);

            var png = File.ReadAllBytes(AssetDatabase.GetAssetPath(icons[0]));
            Assert.That(ReadBigEndian(png, WidthOffset), Is.EqualTo(IconPixels));
            Assert.That(ReadBigEndian(png, HeightOffset), Is.EqualTo(IconPixels));
            Assert.That(png[ColorTypeOffset], Is.EqualTo(OpaqueColor));
        }

        private static int ReadBigEndian(byte[] bytes, int offset) =>
            BitConverter.ToInt32(new[] { bytes[offset + 3], bytes[offset + 2], bytes[offset + 1], bytes[offset] }, 0);
    }
}
