using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Heyaria.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>アイコンを押してから部屋が出るまでの画面の設定。</summary>
    public class LaunchScreenTests
    {
        private const string ProjectSettingsPath = "ProjectSettings/ProjectSettings.asset";
        private const float ColorTolerance = 0.001f;

        [Test]
        public void Unityのロゴを出さない()
        {
            Assert.That(PlayerSettings.SplashScreen.show, Is.False);
        }

        // 起動画面の色は 1 つしか選べない。初めて遊ぶときの雰囲気に合わせ、部屋が出るときのちらつきを抑える
        [TestCase("iOSLaunchScreen")]
        [TestCase("iOSLaunchScreeniPad")]
        public void 起動画面は初めの雰囲気の背景と同じ色(string setting)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(ProjectSettingsPath).First());
            var firstLook = SampleRoom.Looks.Single(look => look.StyleId == LookStyle.All().First().Id);
            var room = new SerializedObject(firstLook).FindProperty("background").colorValue;

            Assert.That(settings.FindProperty(setting + "Type").intValue, Is.EqualTo((int)iOSLaunchScreenType.CustomStoryboard));
            var launch = BackgroundOf(settings.FindProperty(setting + "CustomStoryboardPath").stringValue);
            Assert.That(launch.r, Is.EqualTo(room.r).Within(ColorTolerance));
            Assert.That(launch.g, Is.EqualTo(room.g).Within(ColorTolerance));
            Assert.That(launch.b, Is.EqualTo(room.b).Within(ColorTolerance));
        }

        private static Color BackgroundOf(string storyboard)
        {
            var color = XDocument.Load(storyboard).Descendants("color").Single(found => (string)found.Attribute("key") == "backgroundColor");
            float Channel(string name) => float.Parse(color.Attribute(name)!.Value, CultureInfo.InvariantCulture);
            return new Color(Channel("red"), Channel("green"), Channel("blue"));
        }
    }
}
