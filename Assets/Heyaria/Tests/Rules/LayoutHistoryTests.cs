using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class LayoutHistoryTests
    {
        private static readonly RoomLayout Start = Layout(Walled(40, 5), Place("a", Box, 1, 1));

        [Test]
        public void 始めは戻せずやり直せず押しても変わらない()
        {
            var history = new LayoutHistory(Start);

            Assert.That(history.CanUndo || history.CanRedo, Is.False);
            Assert.That(history.Undone(), Is.SameAs(history));
            Assert.That(history.Redone(), Is.SameAs(history));
        }

        [Test]
        public void 続けて30回戻せて30回やり直せる()
        {
            var layouts = Enumerable.Range(1, 30).Select(step => Start.Move("a", new GridPoint(1 + step, 1))).ToList();
            var history = layouts.Aggregate(new LayoutHistory(Start), (each, layout) => each.Changed(layout, "a"));

            foreach (var layout in layouts.AsEnumerable().Reverse().Skip(1).Append(Start))
            {
                history = history.Undone();
                Assert.That(history.Current.Layout, Is.SameAs(layout));
            }

            Assert.That(history.CanUndo, Is.False);
            foreach (var layout in layouts)
            {
                history = history.Redone();
                Assert.That(history.Current.Layout, Is.SameAs(layout));
                Assert.That(history.Current.MovedId, Is.EqualTo("a"));
            }

            Assert.That(history.CanRedo, Is.False);
        }

        [Test]
        public void 戻したあとに別の操作をするとやり直せない()
        {
            var moved = Start.Move("a", new GridPoint(5, 1));
            var history = new LayoutHistory(Start).Changed(moved, "a").Undone();

            var other = history.Changed(Start.Move("a", new GridPoint(9, 1)), "a");

            Assert.That(history.CanRedo, Is.True, "元の履歴は変わらない");
            Assert.That(other.CanRedo, Is.False);
            Assert.That(other.Undone().Current.Layout, Is.SameAs(Start));
        }

        [Test]
        public void 見た目の同じ変更は回数に数えずやり直せる分も残す()
        {
            var history = new LayoutHistory(Start).Changed(Start.Move("a", new GridPoint(5, 1)), "a").Undone();
            var same = Start.Move("a", new GridPoint(5, 1)).Move("a", new GridPoint(1, 1));

            var after = history.Changed(same, "a");

            Assert.That(after.CanUndo, Is.False);
            Assert.That(after.CanRedo, Is.True);
            Assert.That(after.Current.Layout, Is.SameAs(same));
        }

        [Test]
        public void 上限を超えると古いものから忘れる()
        {
            var history = Enumerable.Range(0, LayoutHistory.MaxSteps + 5)
                .Aggregate(new LayoutHistory(Start), (each, step) => each.Changed(Start.Move("a", new GridPoint(2 + step % 2, 1)), "a"));
            var count = 0;
            for (; history.CanUndo; history = history.Undone()) count++;

            Assert.That(count, Is.EqualTo(LayoutHistory.MaxSteps));
        }
    }
}
