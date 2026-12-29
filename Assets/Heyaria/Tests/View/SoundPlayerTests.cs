using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View.Tests
{
    public class SoundPlayerTests
    {
        private static readonly SoundKind[] Kinds = Enum.GetValues(typeof(SoundKind)).Cast<SoundKind>().ToArray();

        private GameObject owner;
        private FeelSettings settings;
        private SoundSet sounds;
        private SoundPlayer player;

        [SetUp]
        public void SetUp()
        {
            settings = new FeelSettings(nameof(SoundPlayerTests));
            settings.Forget();
            sounds = AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/Heyaria/Sounds/Sounds.asset");
            foreach (var clip in Clips()) clip.UnloadAudioData();
            owner = new GameObject("Sounds");
            player = SoundPlayer.Create(owner, sounds, settings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(owner);
            settings.Forget();
        }

        [Test]
        public void 効果音をすべて読み込む()
        {
            Assume.That(Clips().Select(clip => clip.loadState), Is.All.EqualTo(AudioDataLoadState.Unloaded));

            player.Load();

            Assert.That(Clips().Select(clip => clip.loadState), Is.All.Not.EqualTo(AudioDataLoadState.Unloaded));
        }

        [Test]
        public void 効果音を切ると待っている音も鳴らさない()
        {
            player.Play(SoundKind.Gift, 1f, 1f);

            settings.Set(Feel.Music, false);
            Assert.That(player.IsWaiting, Is.True, "曲だけを切ったときは残す");

            settings.Set(Feel.Sound, false);
            Assert.That(player.IsWaiting, Is.False);
        }

        [TestCase(true, false, true)]
        [TestCase(true, true, false)]
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        public void 曲は入れてあってほかのアプリが鳴らしていないときだけ流す(bool isOn, bool isOtherAudioPlaying, bool expected)
        {
            settings.Set(Feel.Music, isOn);

            Assert.That(SoundPlayer.IsMusicWanted(settings, isOtherAudioPlaying), Is.EqualTo(expected));
        }

        private IEnumerable<AudioClip> Clips() => Kinds.Select(sounds.Find);
    }
}
