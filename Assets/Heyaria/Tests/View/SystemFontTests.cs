using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    /// <summary>iPhone と同じフォントが Mac にもあるので、それで確かめる。iPhone での探し方は、ここでは確かめられない。</summary>
    public class SystemFontTests
    {
        private readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var each in made) Object.DestroyImmediate(each);
            made.Clear();
        }

        // Unity の中の名前に頼っているので、Unity を上げて名前が変わったらここで気づく
        [Test]
        public void 文字を描くときに全フォントを探さない()
        {
            var searched = typeof(TextSettings).GetProperty("fallbackOSFontAssets", BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(searched, Is.Not.Null);
            Assert.That(searched.GetValue(AppliedSettings()), Is.Empty);
        }

        [Test]
        public void 英数字のフォントに無い文字は日本語のフォントで出す()
        {
            var font = AppliedSettings().defaultFontAsset;

            Assert.That(font.faceInfo.familyName, Is.EqualTo("Arial"));
            Assert.That(font.HasCharacter('部', false, true), Is.False);
            Assert.That(font.HasCharacter('部', true, true), Is.True);
        }

        // 無い文字は四角で出る。文を足したときに気づけるようにする
        [Test]
        public void 画面に出す文字がすべてフォントにある()
        {
            var font = AppliedSettings().defaultFontAsset;
            var data = LettersIn(Lines("Assets/Heyaria/Data", "*.json").Concat(Lines("Assets/Heyaria/Data", "*.txt")));
            var code = LettersIn(Lines("Assets/Heyaria/View", "*.cs").Concat(Lines("Assets/Heyaria/Rules", "*.cs")).Where(line => !line.TrimStart().StartsWith("//")));

            Assert.That(data, Does.Contain('部'));
            Assert.That(code, Does.Contain('＜'), "文字を 1 つだけ書いた所も集める");
            Assert.That(data.Union(code).Where(letter => !font.HasCharacter(letter, true, true)), Is.Empty);
        }

        [Test]
        public void フォントが一つでも見つからなければパネルの設定を変えない()
        {
            var panel = Keep(ScriptableObject.CreateInstance<PanelSettings>());

            SystemFont.Apply(panel, name => name == SystemFont.Names[0] ? MacFont(name) : null);

            Assert.That(panel.textSettings, Is.Null);
        }

        private static IEnumerable<string> Lines(string folder, string pattern) =>
            Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).SelectMany(File.ReadLines);

        private static ISet<char> LettersIn(IEnumerable<string> lines) => lines.SelectMany(line => line).Where(letter => !char.IsControl(letter)).ToHashSet();

        private PanelTextSettings AppliedSettings()
        {
            var panel = Keep(ScriptableObject.CreateInstance<PanelSettings>());
            SystemFont.Apply(panel, MacFont);
            return Keep(panel.textSettings);
        }

        private FontAsset MacFont(string name) => Keep(name switch
        {
            "ArialMT" => FontAsset.CreateFontAsset("Arial", "Regular"),
            "HiraKakuProN-W3" => FontAsset.CreateFontAsset("Hiragino Kaku Gothic ProN", "W3"),
            _ => null,
        });

        private T Keep<T>(T each) where T : Object
        {
            Assert.That(each, Is.Not.Null);
            made.Add(each);
            return each;
        }
    }
}
