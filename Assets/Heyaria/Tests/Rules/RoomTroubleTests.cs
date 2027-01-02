using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>引き渡せない理由の文と、動かすとよい家具、行けない床。</summary>
    public class RoomTroubleTests
    {
        private static readonly Furniture Chair = new Furniture("chair", "いす", 1, 1);

        [Test]
        public void 困った所が無ければ何も返さない()
        {
            var layout = Layout(Walled(4, 3), Place("a", Box, 2, 2));

            Assert.That(PlacementRules.FindTrouble(layout), Is.Null);
            Assert.That(PlacementRules.FindCutOffFloor(layout), Is.Empty);
            Assert.That(PlacementRules.WithoutOverlapping(layout), Is.SameAs(layout));
        }

        [Test]
        public void 家具が重なると両方の名前と最後に動かした方を伝える()
        {
            var layout = Layout(Walled(6, 6), Place("sofa", Sofa, 2, 3), Place("box", Box, 3, 3));

            var trouble = PlacementRules.FindTrouble(layout, "box");

            Assert.That(trouble.IsOverlap, Is.True);
            Assert.That(trouble.Text, Does.StartWith("箱とソファが重なっています"));
            Assert.That(trouble.PlacementIds, Is.EqualTo(new[] { "box" }));
        }

        [Test]
        public void 同じ種類が重なるとどうしと伝える()
        {
            var layout = Layout(Walled(6, 6), Place("a", Box, 3, 3), Place("b", Box, 3, 3));

            Assert.That(PlacementRules.FindTrouble(layout).Text, Does.StartWith("箱どうしが重なっています"));
        }

        [Test]
        public void 壁と梁と部屋の外を言い分ける()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(3, 1), 1, "#####  ", "#....  ", "#bb..  ", "#bb..  ");

            Assert.That(PlacementRules.FindTrouble(Layout(room, Place("a", Box, 0, 2))).Text, Does.Contain("壁に重なっています"));
            Assert.That(PlacementRules.FindTrouble(Layout(room, Place("a", Box, 5, 2))).Text, Does.Contain("部屋の外に出ています"));
            Assert.That(PlacementRules.FindTrouble(Layout(room, Place("a", Fridge, 1, 2))).Text, Does.Contain("梁の下"));
        }

        [Test]
        public void 通れないときは行き先とふさいだ家具を伝える()
        {
            var layout = Layout(Walled(4, 1), Place("a", Box, 3, 1));

            var trouble = PlacementRules.FindTrouble(layout);

            Assert.That(trouble.IsOverlap, Is.False);
            Assert.That(trouble.Text, Is.EqualTo("窓まで歩いて行けません。箱を動かして、道を空けてください"));
            Assert.That(trouble.PlacementIds, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void 玄関に置くと玄関がふさがったと伝える()
        {
            var layout = Layout(Walled(4, 2), Place("a", Box, 1, 1));

            Assert.That(PlacementRules.FindTrouble(layout).Text, Is.EqualTo("玄関がふさがっています。箱を動かしてください"));
        }

        [Test]
        public void 重なりと通り道の両方があれば重なりを先に伝える()
        {
            var layout = Layout(Walled(4, 1), Place("a", Box, 3, 1), Place("b", Box, 3, 1));

            Assert.That(PlacementRules.FindTrouble(layout).IsOverlap, Is.True);
        }

        [Test]
        public void 行けない床は行き先につながる所だけを返す()
        {
            var layout = Layout(Walled(5, 1), Place("a", Box, 3, 1));

            Assert.That(PlacementRules.FindCutOffFloor(layout), Is.EquivalentTo(new[] { new GridPoint(4, 1), new GridPoint(5, 1) }));
        }

        [Test]
        public void 行き先につながらない床は返さない()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(5, 1), 1, "#######", "#.....#", "###.###", "###.###", "#######");
            var layout = Layout(room, Place("a", Box, 2, 1), Place("b", Box, 3, 2));

            Assert.That(PlacementRules.FindCutOffFloor(layout), Is.EquivalentTo(new[] { new GridPoint(3, 1), new GridPoint(4, 1), new GridPoint(5, 1) }));
        }

        [Test]
        public void 通り道では最後に動かした家具を先に示す([Values("a", "b")] string lastMovedId)
        {
            var layout = Layout(Walled(5, 1), Place("a", Box, 3, 1), Place("b", Chair, 4, 1));

            var trouble = PlacementRules.FindTrouble(layout, lastMovedId);

            Assert.That(trouble.PlacementIds[0], Is.EqualTo(lastMovedId));
        }

        [Test]
        public void 玄関がふさがったら玄関に乗った家具だけを示す()
        {
            var layout = Layout(Walled(5, 1), Place("a", Box, 3, 1), Place("b", Chair, 1, 1));

            var trouble = PlacementRules.FindTrouble(layout, "a");

            Assert.That(trouble.Text, Is.EqualTo("玄関がふさがっています。いすを動かしてください"));
            Assert.That(trouble.PlacementIds, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void 行き先が家具の下なら行けない床は無い()
        {
            var layout = Layout(Walled(4, 2), Place("a", Box, 4, 2));

            Assert.That(PlacementRules.FindTrouble(layout).IsOverlap, Is.False);
            Assert.That(PlacementRules.FindCutOffFloor(layout), Is.Empty);
        }
    }
}
