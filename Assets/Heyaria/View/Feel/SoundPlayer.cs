using System.Collections;
using System.Linq;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Heyaria.View
{
    /// <summary>効果音と曲を鳴らす。消音のときに黙り、ほかのアプリの音楽を止めないのは、iOS 側の設定（Mute Other Audio Sources を切る）による。</summary>
    internal sealed class SoundPlayer : MonoBehaviour, ISounds
    {
        // 長い響きを、次の操作の音で途切れさせない数
        private const int VoiceCount = 8;
        private const float MusicVolume = 0.5f;
        private const float FadeSeconds = 1.5f;
        private const float OtherAudioCheckSeconds = 1f;
        private const float PitchWobble = 0.03f;

        private readonly SoundQueue queue = new SoundQueue();
        private SoundSet sounds;
        private FeelSettings settings;
        private AudioSource[] voices;
        private AudioSource music;
        private int nextVoice;
        private bool hasStartedLoading;
        private bool isOtherAudioPlaying;
        private float nextOtherAudioCheck;

        internal bool IsWaiting => !queue.IsEmpty;

        public static SoundPlayer Create(GameObject owner, SoundSet sounds, FeelSettings settings)
        {
            var player = owner.AddComponent<SoundPlayer>();
            player.sounds = sounds;
            player.settings = settings;
            player.voices = Enumerable.Range(0, VoiceCount).Select(_ => player.AddSource()).ToArray();
            player.music = player.AddSource();
            player.music.loop = true;
            player.music.volume = 0f;
            settings.Changed += player.OnSettingsChanged;
            return player;
        }

        public void Play(SoundKind kind, float pitch = 1f, float delay = 0f) => queue.Add(kind, pitch, Time.unscaledTime + delay);

        // 起動を待たせないように、部屋が見えてから読む
        private IEnumerator Start()
        {
            yield return null;
            yield return null;
            Load();
        }

        internal void Load()
        {
            hasStartedLoading = true;
            foreach (SoundKind kind in System.Enum.GetValues(typeof(SoundKind))) sounds.Find(kind).LoadAudioData();
        }

        internal static bool IsMusicWanted(FeelSettings settings, bool isOtherAudioPlaying) => settings.IsOn(Feel.Music) && !isOtherAudioPlaying;

        private void Update()
        {
            if (!hasStartedLoading) return;

            if (!queue.IsEmpty)
            {
                foreach (var sound in queue.TakeDue(Time.unscaledTime, IsLoaded)) Sound(sound);
            }

            FollowMusic();
        }

        private void OnDestroy()
        {
            if (settings != null) settings.Changed -= OnSettingsChanged;
        }

        private void OnSettingsChanged()
        {
            if (settings.IsOn(Feel.Sound)) return;

            queue.Clear();
            foreach (var voice in voices) voice.Stop();
        }

        private bool IsLoaded(SoundKind kind) => sounds.Find(kind).loadState == AudioDataLoadState.Loaded;

        private void Sound(QueuedSound sound)
        {
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.clip = sounds.Find(sound.Kind);
            // 同じ音がまったく同じ高さで続くと、機械的で耳につく
            voice.pitch = sound.Pitch * (sound.Kind.IsMelody() ? 1f : 1f + Random.Range(-PitchWobble, PitchWobble));
            voice.Play();
        }

        private void FollowMusic()
        {
            if (Time.unscaledTime >= nextOtherAudioCheck)
            {
                nextOtherAudioCheck = Time.unscaledTime + OtherAudioCheckSeconds;
                isOtherAudioPlaying = IsOtherAudioPlaying();
            }

            var isWanted = IsMusicWanted(settings, isOtherAudioPlaying);
            if (isWanted && !music.isPlaying && !TryStartMusic()) return;

            music.volume = Mathf.MoveTowards(music.volume, isWanted ? MusicVolume : 0f, MusicVolume / FadeSeconds * Time.unscaledDeltaTime);
            if (!isWanted && music.isPlaying && music.volume <= 0f) music.Stop();
        }

        private bool TryStartMusic()
        {
            var clip = sounds.Music;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            if (clip.loadState != AudioDataLoadState.Loaded) return false;

            music.clip = clip;
            music.Play();
            return true;
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

#if UNITY_IOS && !UNITY_EDITOR
        private static bool IsOtherAudioPlaying() => HeyariaIsOtherAudioPlaying() != 0;

        [DllImport("__Internal")]
        private static extern int HeyariaIsOtherAudioPlaying();
#else
        private static bool IsOtherAudioPlaying() => false;
#endif
    }
}
