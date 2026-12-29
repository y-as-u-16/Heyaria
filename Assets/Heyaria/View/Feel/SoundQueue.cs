using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.View
{
    /// <summary>これから鳴らす音の順番待ち。素早く操作したときに、同じ音が重なってうるさくなるのを防ぐ。</summary>
    internal sealed class SoundQueue
    {
        private const float ShortGap = 0.08f;
        private const float MelodyGap = 0.5f;

        // 起動してすぐは、まだ音を読み込んでいることがある
        private const float Patience = 2f;

        private readonly List<QueuedSound> waiting = new List<QueuedSound>();
        private readonly Dictionary<SoundKind, float> lastTimes = new Dictionary<SoundKind, float>();

        /// <param name="kind">鳴らす音。</param>
        /// <param name="pitch">音の高さ。</param>
        /// <param name="time">鳴らす時刻（秒）。</param>
        public void Add(SoundKind kind, float pitch, float time)
        {
            if (lastTimes.TryGetValue(kind, out var last) && time - last < GapOf(kind)) return;

            lastTimes[kind] = time;
            waiting.Add(new QueuedSound(kind, pitch, time));
        }

        /// <param name="now">今の時刻（秒）。</param>
        /// <param name="isReady">鳴らせるか。まだなら、しばらく待たせる。</param>
        public IReadOnlyList<QueuedSound> TakeDue(float now, Func<SoundKind, bool> isReady)
        {
            if (waiting.Count == 0) return Array.Empty<QueuedSound>();

            waiting.RemoveAll(sound => now - sound.Time > Patience);
            var due = waiting.Where(sound => sound.Time <= now && isReady(sound.Kind)).ToList();
            waiting.RemoveAll(due.Contains);
            return due;
        }

        public void Clear() => waiting.Clear();

        private static float GapOf(SoundKind kind) => kind.IsMelody() ? MelodyGap : ShortGap;
    }

    internal readonly struct QueuedSound
    {
        public QueuedSound(SoundKind kind, float pitch, float time)
        {
            Kind = kind;
            Pitch = pitch;
            Time = time;
        }

        public SoundKind Kind { get; }

        public float Pitch { get; }

        public float Time { get; }
    }

    internal static class SoundKinds
    {
        /// <summary>音程のある、響きの長い音か。</summary>
        public static bool IsMelody(this SoundKind kind) => kind == SoundKind.Wish || kind == SoundKind.HandOver || kind == SoundKind.Gift || kind == SoundKind.Opened;
    }
}
