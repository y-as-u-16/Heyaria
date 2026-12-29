using NUnit.Framework;

namespace Heyaria.View.Tests
{
    public class FeelSettingsTests
    {
        private FeelSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = new FeelSettings(nameof(FeelSettingsTests));
            settings.Forget();
        }

        [TearDown]
        public void TearDown() => settings.Forget();

        [Test]
        public void 初めはすべて入っている([Values] Feel feel) => Assert.That(settings.IsOn(feel), Is.True);

        [Test]
        public void 切ったものだけが開き直しても切れたまま残る([Values] Feel turnedOff)
        {
            settings.Set(turnedOff, false);

            var reopened = new FeelSettings(nameof(FeelSettingsTests));
            foreach (var feel in new[] { Feel.Sound, Feel.Music, Feel.Haptics }) Assert.That(reopened.IsOn(feel), Is.EqualTo(feel != turnedOff), feel.ToString());

            reopened.Set(turnedOff, true);
            Assert.That(new FeelSettings(nameof(FeelSettingsTests)).IsOn(turnedOff), Is.True);
        }

        [Test]
        public void 変わったときだけ知らせる()
        {
            var count = 0;
            settings.Changed += () => count++;

            settings.Set(Feel.Music, true);
            Assert.That(count, Is.Zero);
            settings.Set(Feel.Music, false);
            Assert.That(count, Is.EqualTo(1));
        }
    }
}
