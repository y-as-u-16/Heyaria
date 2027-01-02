using System.Linq;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    /// <summary>色の条件の、正しい例・惜しい例・境目の例。</summary>
    public class ColorConditionTests
    {
        private static readonly RoomLayout Room = RequestSamples.WithAccessories(RequestSamples.Initial, RequestSamples.NearCenter, "plant", "cushion", "chair");

        private static Furniture Kind(string id) => RequestSamples.Catalog.Furniture.First(item => item.Id == id);

        private static RoomLayout Paint(RoomLayout layout, string furniture, string color) => layout.Paint(layout.Placements.First(item => item.Furniture.Id == furniture).Id, color);

        private static FurnitureColor Blue => Kind("sofa").Colors.First(color => color.Id == "blue");

        [Test]
        public void 決めた色の数は_ちょうどでかない_1つ足りないと惜しい()
        {
            var condition = new ColoredCondition(Blue, 3);
            var two = Paint(Paint(Room, "sofa", "blue"), "bed", "blue");

            Assert.That(condition.IsMet(two), Is.False);
            Assert.That(condition.IsMet(Paint(two, "plant", "blue")), Is.True);
            Assert.That(condition.IsMet(Paint(Paint(two, "plant", "blue"), "chair", "blue")), Is.True);
        }

        [Test]
        public void 決めた色に塗れる家具だけに目印を付ける()
        {
            var painted = Paint(Room, "sofa", "blue");
            var marks = new ColoredCondition(Blue, 3).MarksIn(painted);

            Assert.That(marks.IsToAvoid, Is.False);
            Assert.That(Marked(painted, marks), Is.EquivalentTo(new[] { "bed", "fridge", "plant", "cushion", "chair" }));
        }

        [Test]
        public void 色合わせは_全部の種類に同じ色があるとかなう()
        {
            var condition = new MatchingCondition(new[] { Kind("sofa"), Kind("cushion"), Kind("chair") });
            var two = Paint(Paint(Room, "sofa", "blue"), "cushion", "blue");

            Assert.That(condition.IsMet(two), Is.False);
            Assert.That(condition.IsMet(Paint(two, "chair", "blue")), Is.True);
        }

        [Test]
        public void 色合わせは_そろえる家具が部屋に無いとかなわない()
        {
            var condition = new MatchingCondition(new[] { Kind("sofa"), Kind("rug") });

            Assert.That(condition.IsMet(Room), Is.False);
            Assert.That(Marked(Room, condition.MarksIn(Room)), Is.EquivalentTo(new[] { "sofa" }));
        }

        [Test]
        public void 目印は_家具に隠れないようにまわりの床にも付き_壁には付かない()
        {
            var marks = new MatchingCondition(new[] { Kind("sofa"), Kind("cushion") }).MarksIn(RequestSamples.Initial);
            var sofa = RequestSamples.Initial.Placements.Single(item => item.Furniture.Id == "sofa").Footprint;

            Assert.That(marks.Cells, Has.Member(sofa.TopLeft.Offset(-1, 0)));
            Assert.That(marks.Cells.All(RequestSamples.Initial.Room.Map.IsFloorAt), Is.True);
            Assert.That(marks.Cells, Is.Unique);
        }

        [Test]
        public void 色合わせは_同じ種類のうち1つが合えばかなう()
        {
            var condition = new MatchingCondition(new[] { Kind("sofa"), Kind("cushion") });
            var twoCushions = RequestSamples.WithAccessories(Paint(Paint(Room, "sofa", "blue"), "cushion", "blue"), RequestSamples.NearCenter, "cushion");

            Assert.That(condition.IsMet(twoCushions), Is.True);
        }

        [Test]
        public void 色の数は_上限ちょうどでかない_1つ多いと惜しい()
        {
            var kinds = new[] { Kind("bed"), Kind("sofa"), Kind("chair"), Kind("rug") };
            var two = Paint(Paint(Paint(Room, "bed", "blue"), "sofa", "blue"), "chair", "sage");

            Assert.That(new PaletteCondition(kinds, 2).IsMet(two), Is.True);
            Assert.That(new PaletteCondition(kinds, 1).IsMet(two), Is.False);
            Assert.That(new PaletteCondition(kinds, 1).IsMet(Paint(two, "chair", "blue")), Is.True);
        }

        [Test]
        public void 必ず要る種類は_部屋に無いとかなわない()
        {
            var kinds = new[] { Kind("bed"), Kind("sofa"), Kind("rug") };
            var condition = new PaletteCondition(kinds, 1, Kind("rug"));
            var twoBlue = Paint(Paint(Room, "bed", "blue"), "sofa", "blue");
            var withRug = RequestSamples.WithAccessories(twoBlue, RequestSamples.NearCenter, "rug");

            Assert.That(condition.IsMet(twoBlue), Is.False);
            Assert.That(condition.IsMet(withRug), Is.False, "ラグはまだベージュ");
            Assert.That(condition.IsMet(Paint(withRug, "rug", "blue")), Is.True);
        }

        [Test]
        public void 塗っていない家具は_雰囲気の色で確かめる()
        {
            var style = new RoomStyle("sea", "海", new Theme("sea", "海の部屋"), new[] { "bed", "sofa", "chair" }.ToDictionary(id => id, id => Blue));
            var condition = new ColoredCondition(Blue, 3);

            Assert.That(condition.IsMet(Room), Is.False);
            Assert.That(condition.IsMet(Room.WithStyle(style)), Is.True);
            Assert.That(condition.IsMet(Paint(Room.WithStyle(style), "bed", "sage")), Is.False);
        }

        private static string[] Marked(RoomLayout layout, HintMarks marks)
        {
            return layout.Placements.Where(item => item.Footprint.Cells().All(marks.Cells.Contains)).Select(item => item.Furniture.Id).ToArray();
        }
    }
}
