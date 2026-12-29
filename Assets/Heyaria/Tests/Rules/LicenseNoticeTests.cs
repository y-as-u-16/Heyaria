using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class LicenseNoticeTests
    {
        private const int Year = 2030;
        private const string PlayerTitle = "Unity Player third-party software";
        private const string LicenseTitle = "Unity Player license: ";

        // Unity と dotnet test で作業フォルダが違うため、このファイルの場所からたどる
        private static string ReadShipped([CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Data", "licenses.txt"));
        }

        private static string ReadProjectFile(string folder, string name, [CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "..", "..", folder, name));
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
                ("Unity packages", 12),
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
                ("LLVM (Burst)", 8),
                ("BakingLab (ACES.hlsl)", 5),
                ("Unity built-in shaders", 6),
                ("Unity Player third-party software (iOS, IL2CPP, 6000.7.1f1)", 190),
                ("Unity Player license: Apache-2.0", 32),
                ("Unity Player license: Boehm-GC", 5),
                ("Unity Player license: BSD-2-Clause", 5),
                ("Unity Player license: BSD-2-Clause, Cyan4973/xxHash, 0.8.0", 6),
                ("Unity Player license: BSD-3-Clause", 7),
                ("Unity Player license: BSD-3-Clause, double-conversion, 2.0.1", 6),
                ("Unity Player license: BSD-3-Clause, google-sparsehash, 1.2", 7),
                ("Unity Player license: BSD-3-Clause, libjpeg-turbo, 2.1.2", 7),
                ("Unity Player license: BSD-3-Clause, tinyexr, v1.0.0", 9),
                ("Unity Player license: BSL-1.0", 5),
                ("Unity Player license: curl", 6),
                ("Unity Player license: fmt-exception", 3),
                ("Unity Player license: FTL", 36),
                ("Unity Player license: HarfBuzz Old-MIT License", 3),
                ("Unity Player license: ICU4C License", 15),
                ("Unity Player license: IJG", 24),
                ("Unity Player license: libpng-2.0", 11),
                ("Unity Player license: libvpx BSD-3-Clause License with Additional IP Rights Grant (Patents)", 8),
                ("Unity Player license: libwebm BSD-3-Clause License with Additional IP Rights Grant (Patents)", 8),
                ("Unity Player license: License for Creating efficient triangle strips", 1),
                ("Unity Player license: MIT", 5),
                ("Unity Player license: MIT, Box2D, v2.4.0", 3),
                ("Unity Player license: MIT, brotli, 1.0.9", 10),
                ("Unity Player license: MIT, DirectXTex texture processing library, feb2020", 5),
                ("Unity Player license: MIT, meshoptimizer, v0.9", 5),
                ("Unity Player license: MIT, musl, 1.1.22", 5),
                ("Unity Player license: MIT, rapidjson, version0.1", 4),
                ("Unity Player license: MIT, renderdoc, v0.26", 3),
                ("Unity Player license: MIT, UnitTest++, 1.4", 5),
                ("Unity Player license: MIT, yoga-layout, 1.8.0", 5),
                ("Unity Player license: Public Domain", 1),
                ("Unity Player license: SGI-B-2.0", 6),
                ("Unity Player license: Tetgen Proprietary License", 2),
                ("Unity Player license: XIPH License (BSD)", 7),
                ("Unity Player license: Zlib", 7),
            }));
        }

        [Test]
        public void Unity本体の部品はライセンスの文がすべてそろっている()
        {
            var notices = LicenseNotice.ReadAll(ReadShipped(), Year);
            var components = notices.Single(notice => notice.Title.StartsWith(PlayerTitle, StringComparison.Ordinal)).Paragraphs.Where(paragraph => paragraph.Contains(" | ")).ToList();
            var licenses = components.SelectMany(component => component.Split(new[] { " | " }, StringSplitOptions.None)[1].Split(new[] { " AND " }, StringSplitOptions.None));
            var titled = notices.Where(notice => notice.Title.StartsWith(LicenseTitle, StringComparison.Ordinal));

            Assert.That(components, Has.Count.EqualTo(63));
            Assert.That(licenses.Distinct(), Is.SubsetOf(titled.Select(notice => notice.Title.Substring(LicenseTitle.Length))));
        }

        // 本体の部品は Unity の版ごとに変わるので、版を上げたら公式の一覧も写し直す
        [Test]
        public void Unity本体の部品の一覧は使っているUnityの版のもの()
        {
            var title = LicenseNotice.ReadAll(ReadShipped(), Year).Single(notice => notice.Title.StartsWith(PlayerTitle, StringComparison.Ordinal)).Title;
            var version = ReadProjectFile("ProjectSettings", "ProjectVersion.txt").Split('\n')[0].Replace("m_EditorVersion:", "").Trim();

            Assert.That(title, Does.EndWith($", {version})"));
        }

        // このシェーダーには利用条件を確かめられないコードがある（README の「ライセンス」）。切ると書き出しのときに外れる
        [Test]
        public void 条件が分からないレンズフレアのシェーダーをアプリに入れない([Values("Mobile", "PC")] string quality)
        {
            Assert.That(ReadProjectFile("Assets", $"Settings/{quality}_RPAsset.asset"), Does.Contain("m_SupportDataDrivenLensFlare: 0"));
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
