using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heyaria.View.Tests
{
    public class PhotoSharingTests
    {
        private static readonly byte[] Png = { 1, 2, 3 };

        private string path;
        private FakeSheet sheet;
        private PhotoSharing sharing;
        private List<string> notices;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Application.temporaryCachePath, "PhotoSharingTests.png");
            sheet = new FakeSheet();
            Use(path);
        }

        [TearDown]
        public void TearDown() => File.Delete(path);

        [Test]
        public void 画像をファイルに書いて共有の画面を開く()
        {
            Assert.That(sharing.TryBegin(), Is.True);
            sharing.Send(Png);

            Assert.That(sheet.OpenedPaths, Is.EqualTo(new[] { path }));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(Png));
        }

        [Test]
        public void 終わるまでは続けて始められない()
        {
            Assert.That(sharing.TryBegin(), Is.True);
            Assert.That(sharing.TryBegin(), Is.False, "画像を作っている間");
            sharing.Send(Png);
            Assert.That(sharing.TryBegin(), Is.False, "共有の画面が開いている間");

            sheet.Finish(ShareResult.Shared);
            Assert.That(sharing.TryBegin(), Is.True);
        }

        [TestCase(ShareResult.Cancelled, "")]
        [TestCase(ShareResult.Shared, "")]
        [TestCase(ShareResult.SavedToPhotos, "写真に保存しました")]
        [TestCase(ShareResult.PhotosFailed, "許可")]
        [TestCase(ShareResult.Failed, "共有できませんでした")]
        public void 結果に合わせて知らせまた共有できる(ShareResult result, string expected)
        {
            sharing.TryBegin();
            sharing.Send(Png);

            sheet.Finish(result);

            Assert.That(string.Concat(notices), expected.Length == 0 ? Is.Empty : Does.Contain(expected));
            Assert.That(sharing.IsBusy, Is.False);
        }

        [Test]
        public void 画像を作れなければ共有の画面を開かずに知らせまた共有できる()
        {
            sharing.TryBegin();

            sharing.Send(null);

            AssertFailedBeforeOpening();
        }

        [Test]
        public void 画像を書けなければ共有の画面を開かずに知らせまた共有できる()
        {
            Use(Path.Combine(Application.temporaryCachePath, "無いフォルダ", "photo.png"));
            LogAssert.Expect(LogType.Warning, new Regex("書き出せませんでした"));
            sharing.TryBegin();

            sharing.Send(Png);

            AssertFailedBeforeOpening();
        }

        private void AssertFailedBeforeOpening()
        {
            Assert.That(sheet.OpenedPaths, Is.Empty);
            Assert.That(notices, Has.Count.EqualTo(1));
            Assert.That(sharing.TryBegin(), Is.True);
        }

        private void Use(string imagePath)
        {
            notices = new List<string>();
            sharing = new PhotoSharing(sheet, imagePath);
            sharing.Noticed += notices.Add;
        }

        private sealed class FakeSheet : IShareSheet
        {
            private Action<ShareResult> finished;

            public List<string> OpenedPaths { get; } = new List<string>();

            public void Open(string imagePath, Action<ShareResult> onFinished)
            {
                OpenedPaths.Add(imagePath);
                finished = onFinished;
            }

            public void Finish(ShareResult result) => finished(result);
        }
    }
}
