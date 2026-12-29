using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class LicenseNoticeTests
    {
        private const int Year = 2030;

        // Unity と dotnet test で作業フォルダが違うため、このファイルの場所からたどる
        private static string ReadShipped([CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Data", "licenses.txt"));
        }

        [Test]
        public void 見出しごとに分けて一行を一段落として読む()
        {
            var notices = LicenseNotice.ReadAll("# A\n\nMIT\n\nCopyright (c) A\n\n# B\nBSD\n", Year);

            Assert.That(notices.Select(notice => notice.Title), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(notices[0].Paragraphs, Is.EqualTo(new[] { "MIT", "Copyright (c) A" }));
            Assert.That(notices[1].Paragraphs, Is.EqualTo(new[] { "BSD" }));
        }

        [Test]
        public void 改行がWindowsの形でも同じに読む()
        {
            var notices = LicenseNotice.ReadAll("# A\r\n\r\nMIT\r\n", Year);

            Assert.That(notices.Single().Title, Is.EqualTo("A"));
            Assert.That(notices.Single().Paragraphs, Is.EqualTo(new[] { "MIT" }));
        }

        [Test]
        public void 年の目印は今の年になる()
        {
            var notices = LicenseNotice.ReadAll("# A\n2005-{year}", Year);

            Assert.That(notices.Single().Paragraphs, Is.EqualTo(new[] { "2005-2030" }));
        }

        [Test]
        public void 見出しより前の文も捨てない()
        {
            var notices = LicenseNotice.ReadAll("before\n# A\nMIT", Year);

            Assert.That(notices.Select(notice => notice.Title), Is.EqualTo(new[] { "", "A" }));
            Assert.That(notices[0].Paragraphs, Is.EqualTo(new[] { "before" }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" \r\n\n")]
        public void 中身が無ければ空になる(string text)
        {
            Assert.That(LicenseNotice.ReadAll(text, Year), Is.Empty);
        }

        // 表示の義務がある文が、気づかないうちに消えるのを防ぐ
        [Test]
        public void アプリに入れる一覧の件数と段落の数が変わっていない()
        {
            var notices = LicenseNotice.ReadAll(ReadShipped(), Year);

            Assert.That(notices.Select(notice => (notice.Title, notice.Paragraphs.Count)), Is.EqualTo(new[]
            {
                ("Unity", 2),
                ("Unity packages", 11),
                ("Json.NET (Newtonsoft.Json)", 5),
                ("Json.Net.Unity3D", 5),
                ("Newtonsoft.Json-for-Unity", 5),
                ("com.newtonsoft.json", 5),
                ("FXAA3_11.h", 7),
                ("RadeonRays 4.1", 7),
                ("Bullet Physics SDK", 7),
                ("Sobol sampler", 6),
                ("Academy Color Encoding System (ACES)", 11),
                ("AMD FidelityFX Super Resolution", 9),
                ("MiniEngine (DirectX-Graphics-Samples)", 8),
                (".NET", 6),
                ("Mono", 8),
                ("IL2CPP StringUtils", 5),
                ("ICU (International Components for Unicode)", 6),
                ("Boehm-Demers-Weiser Garbage Collector", 10),
                ("libatomic_ops", 4),
                ("sparsehash", 8),
                ("xxHash", 7),
                ("Brotli", 11),
                ("libogg", 6),
                ("libvorbis", 6),
                ("Tremor", 6),
            }));
        }

        [Test]
        public void アプリに入れる一覧にJsonNETの著作権表示とMITの全文がある()
        {
            var notice = LicenseNotice.ReadAll(ReadShipped(), Year).Single(item => item.Title == "Json.NET (Newtonsoft.Json)");

            Assert.That(notice.Paragraphs[1], Is.EqualTo("Copyright (c) 2007 James Newton-King"));
            Assert.That(notice.Paragraphs[2], Does.StartWith("Permission is hereby granted").And.EndsWith("subject to the following conditions:"));
            Assert.That(notice.Paragraphs[3], Does.StartWith("The above copyright notice and this permission notice shall be included"));
            Assert.That(notice.Paragraphs[4], Does.StartWith("THE SOFTWARE IS PROVIDED \"AS IS\"").And.EndsWith("OTHER DEALINGS IN THE SOFTWARE."));
        }

        [Test]
        public void アプリに入れる一覧にUnityの規約で決まった表示がある()
        {
            var notice = LicenseNotice.ReadAll(ReadShipped(), Year).Single(item => item.Title == "Unity");

            Assert.That(notice.Paragraphs, Is.EqualTo(new[]
            {
                "Heyaria was made with Unity®. Unity is a trademark or registered trademark of Unity Technologies",
                "Copyright © 2005-2030 Unity Technologies. All rights reserved.",
            }));
        }
    }
}
