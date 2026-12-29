using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>アプリに入っている音の素材。</summary>
    public class SoundSetTests
    {
        private static SoundSet Set => AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/Heyaria/Sounds/Sounds.asset");

        private static IEnumerable<AudioClip> Clips => Kinds.Select(Set.Find).Append(Set.Music);

        private static IEnumerable<SoundKind> Kinds => Enum.GetValues(typeof(SoundKind)).Cast<SoundKind>();

        [Test]
        public void すべての場面に別々の音がある()
        {
            Assert.That(Clips, Is.All.Not.Null);
            Assert.That(Clips.Distinct().Count(), Is.EqualTo(Kinds.Count() + 1));
        }

        [Test]
        public void 起動を待たせないように音は起動したあとに裏で読む()
        {
            foreach (var clip in Clips)
            {
                Assert.That(clip.preloadAudioData, Is.False, clip.name);
                Assert.That(clip.loadInBackground, Is.True, clip.name);
            }

            Assert.That(Set.Music.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory), "広げて持つと、長い曲がメモリを使いすぎる");
        }

        [Test]
        public void 操作の音は短く曲は長い()
        {
            foreach (var kind in new[] { SoundKind.Lift, SoundKind.PlaceWood, SoundKind.PlaceCloth, SoundKind.Turn, SoundKind.Refuse })
            {
                Assert.That(Set.Find(kind).length, Is.LessThan(0.5f), kind.ToString());
            }

            Assert.That(Set.Music.length, Is.GreaterThan(40f));
        }

        [Test]
        public void ほかのアプリの音楽を止めない設定になっている() => Assert.That(PlayerSettings.muteOtherAudioSources, Is.False);
    }
}
