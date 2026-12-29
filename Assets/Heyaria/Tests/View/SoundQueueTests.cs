using System.Linq;
using NUnit.Framework;

namespace Heyaria.View.Tests
{
    public class SoundQueueTests
    {
        private SoundQueue queue;

        [SetUp]
        public void SetUp() => queue = new SoundQueue();

        [Test]
        public void 時間が来た音だけを一度ずつ渡す()
        {
            queue.Add(SoundKind.PlaceWood, 1f, 10f);
            queue.Add(SoundKind.Wish, 1f, 10.2f);

            Assert.That(Due(10f), Is.EqualTo(new[] { SoundKind.PlaceWood }));
            Assert.That(Due(10.1f), Is.Empty);
            Assert.That(Due(10.21f), Is.EqualTo(new[] { SoundKind.Wish }));
            Assert.That(Due(10.3f), Is.Empty);
        }

        [Test]
        public void 同じ音を続けざまに頼まれたら重ねない()
        {
            for (var i = 0; i < 10; i++) queue.Add(SoundKind.PlaceWood, 1f, 5f + i * 0.02f);
            queue.Add(SoundKind.Turn, 1f, 5f);

            var kinds = Due(6f);

            Assert.That(kinds.Count(kind => kind == SoundKind.PlaceWood), Is.LessThanOrEqualTo(3));
            Assert.That(kinds, Does.Contain(SoundKind.Turn), "別の音は止めない");
        }

        [Test]
        public void 同じ音でも少し間を空ければまた鳴る()
        {
            queue.Add(SoundKind.PlaceWood, 1f, 1f);
            queue.Add(SoundKind.PlaceWood, 1f, 1.2f);

            Assert.That(Due(1.2f), Has.Length.EqualTo(2));
        }

        [Test]
        public void 響きの長い音は前の音から間を空ける()
        {
            queue.Add(SoundKind.Wish, 1f, 1f);
            queue.Add(SoundKind.Wish, 1f, 1.3f);
            queue.Add(SoundKind.Wish, 1f, 2f);

            Assert.That(Due(2f), Has.Length.EqualTo(2));
        }

        [Test]
        public void 準備のできていない音は待ち遅れすぎたら鳴らさない()
        {
            queue.Add(SoundKind.Gift, 1f, 1f);

            Assert.That(queue.TakeDue(1.5f, _ => false), Is.Empty);
            Assert.That(Due(1.6f), Is.EqualTo(new[] { SoundKind.Gift }), "読み込めたら鳴らす");

            queue.Add(SoundKind.PlaceWood, 1f, 3f);
            Assert.That(Due(60f), Is.Empty, "アプリを離れて戻ったあとに、前の音を鳴らさない");
        }

        [Test]
        public void 消すと待っている音も鳴らさない()
        {
            queue.Add(SoundKind.Gift, 1f, 1f);
            queue.Clear();

            Assert.That(Due(1f), Is.Empty);
        }

        private SoundKind[] Due(float now) => queue.TakeDue(now, _ => true).Select(sound => sound.Kind).ToArray();
    }
}
