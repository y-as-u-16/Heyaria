using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>希望の条件の、正しい例・惜しい例・境目の例。</summary>
    public class ConditionTests
    {
        private static readonly Furniture Lamp = new Furniture("lamp", "ランプ", 1, 1, isTall: true, limit: 3);

        // 床は 9 x 9。入口は左上の (1, 1)、窓は右下の (9, 9)
        private static readonly Room Open = Walled(9, 9);

        // 左右 4 x 5 の部屋を、下の 1 マスだけ開いた壁で分ける
        private static readonly Room Divided = FromMap(new GridPoint(1, 1), new GridPoint(9, 1), 1,
            "###########",
            "#....#....#",
            "#....#....#",
            "#....#....#",
            "#....#....#",
            "#.........#",
            "###########");

        [TestCase(7, true, TestName = "近さ_隣どうしは間が0マス")]
        [TestCase(5, true, TestName = "近さ_間がちょうど2マス")]
        [TestCase(4, false, TestName = "近さ_間が3マスだと惜しい")]
        public void 窓までの近さ(int x, bool expected)
        {
            var condition = new NearCondition(Place.Of(Box), Place.AnyWindow, within: 2);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, x + 1, 9))), Is.EqualTo(expected));
        }

        [Test]
        public void 近さは斜めにも測る()
        {
            var condition = new NearCondition(Place.Of(Box), Place.AnyWindow, within: 1);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 7, 7))), Is.True);
            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 7, 6))), Is.False);
        }

        [Test]
        public void 壁の裏どうしは近くても近いとみなさない()
        {
            var near = new NearCondition(Place.Of(Box), Place.Of(Sofa), within: 1);
            var far = new FarCondition(Place.Of(Box), Place.Of(Sofa), atLeast: 2);
            var acrossWall = Layout(Divided, Place("a", Box, 4, 1), Place("b", Sofa, 6, 1));
            var sameRoom = Layout(Divided, Place("a", Box, 9, 1), Place("b", Sofa, 6, 1));

            Assert.That(near.IsMet(acrossWall), Is.False);
            Assert.That(far.IsMet(acrossWall), Is.True);
            Assert.That(near.IsMet(sameRoom), Is.True);
            Assert.That(far.IsMet(sameRoom), Is.False);
        }

        [TestCase(6, false)]
        [TestCase(5, true)]
        public void 離す条件は間のマス数がちょうどでかなう(int x, bool expected)
        {
            var condition = new FarCondition(Place.Of(Box), Place.AnyWindow, atLeast: 3);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, x, 9))), Is.EqualTo(expected));
        }

        [Test]
        public void 数の条件は同じ1つの窓のそばにそろってかなう()
        {
            var goals = new[] { new PassageGoal("left", "左の窓", new[] { new GridPoint(1, 9) }), new PassageGoal("right", "右の窓", new[] { new GridPoint(9, 9) }) };
            var room = new Room("two", "窓が2つ", Open.Map, 1, new GridPoint(1, 1), goals);
            var condition = new NearCondition(Place.Of(Box), Place.AnyWindow, within: 1, count: 2);

            Assert.That(condition.IsMet(Layout(room, Place("a", Box, 8, 9), Place("b", Box, 9, 8))), Is.True);
            Assert.That(condition.IsMet(Layout(room, Place("a", Box, 8, 9), Place("b", Box, 2, 9))), Is.False);
        }

        [Test]
        public void 置いていない家具は近くも遠くもない()
        {
            var empty = Layout(Open);

            Assert.That(new NearCondition(Place.Of(Box), Place.AnyWindow, 9).IsMet(empty), Is.False);
            Assert.That(new FarCondition(Place.Of(Box), Place.AnyWindow, 1).IsMet(empty), Is.False, "何もしないうちに印が付かない");
            Assert.That(new FarCondition(Place.AnyWindow, Place.Of(Box), 1).IsMet(empty), Is.False, "どちらの家具が無くても同じ");
        }

        [TestCase(Rotation.Deg0, true, TestName = "ソファの向き_手前を向くと手前の窓が見える")]
        [TestCase(Rotation.Deg180, false, TestName = "ソファの向き_背を向けると見えない")]
        public void ソファは正面だけが見える(Rotation rotation, bool expected)
        {
            var condition = new ViewCondition(Place.Of(Sofa), Place.AnyWindow, isVisible: true);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Sofa, 7, 5, rotation))), Is.EqualTo(expected));
        }

        [TestCase(6, 7, true, TestName = "見える範囲_ちょうど斜め45度")]
        [TestCase(6, 8, false, TestName = "見える範囲_45度より横だと惜しい")]
        public void 正面の斜め45度までが見える(int x, int y, bool expected)
        {
            // 幅 3 のソファの真ん中は x + 1
            var condition = new ViewCondition(Place.Of(Sofa), Place.AnyWindow, isVisible: true);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Sofa, x, y))), Is.EqualTo(expected));
        }

        [TestCase(Rotation.Deg0, 0, 1)]
        [TestCase(Rotation.Deg90, -1, 0)]
        [TestCase(Rotation.Deg180, 0, -1)]
        [TestCase(Rotation.Deg270, 1, 0)]
        public void 家具の正面は時計回りに変わる(Rotation rotation, int dx, int dy)
        {
            var condition = new ViewCondition(Place.Of(Box), Place.Of(Fridge), isVisible: true);
            var fridge = Place("b", Fridge, 5 + dx * 3, 5 + dy * 3);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 5, 5, rotation), fridge)), Is.True);
            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 5, 5, rotation.Turned(TurnDirection.Clockwise)), fridge)), Is.False);
        }

        [Test]
        public void 壁の向こうは見えず開いた所からは見える()
        {
            var condition = new ViewCondition(Place.Entrance, Place.Of(Box), isVisible: false);

            Assert.That(condition.IsMet(Layout(Divided, Place("a", Box, 6, 1))), Is.True, "壁の裏");
            Assert.That(condition.IsMet(Layout(Divided, Place("a", Box, 4, 1))), Is.False, "同じ部屋");
            Assert.That(condition.IsMet(Layout(Divided, Place("a", Box, 5, 5))), Is.False, "壁の下の開いた所");
        }

        [Test]
        public void 背の高い家具はついたてになるが低い家具と細いランプはならない()
        {
            var hidden = new ViewCondition(Place.Entrance, Place.Of(Box), isVisible: false);
            var target = Place("a", Box, 5, 1);

            Assert.That(hidden.IsMet(Layout(Open, target, Place("b", Fridge, 3, 1))), Is.True, "冷蔵庫");
            Assert.That(hidden.IsMet(Layout(Open, target, Place("b", Sofa, 2, 1))), Is.False, "ソファ");
            Assert.That(hidden.IsMet(Layout(Open, target, Place("b", Lamp, 3, 1))), Is.False, "ランプ");
        }

        [Test]
        public void ついたてになる家具そのものは見える()
        {
            var condition = new ViewCondition(Place.Entrance, Place.Of(Fridge), isVisible: true);

            Assert.That(condition.IsMet(Layout(Open, Place("a", Fridge, 5, 5))), Is.True);
        }

        [Test]
        public void 窓の前に冷蔵庫を置くと窓は見えない()
        {
            var condition = new ViewCondition(Place.Entrance, Place.AnyWindow, isVisible: true);

            Assert.That(condition.IsMet(Layout(Open)), Is.True);
            Assert.That(condition.IsMet(Layout(Open, Place("a", Fridge, 8, 8))), Is.False);
        }

        [Test]
        public void 薄くて幅のある本棚もついたてになる()
        {
            var shelf = new Furniture("shelf", "本棚", 4, 1, isTall: true);
            var hidden = new ViewCondition(Place.Entrance, Place.Of(Box), isVisible: false);
            var target = Place("a", Box, 5, 1);

            Assert.That(hidden.IsMet(Layout(Open, target, Place("b", shelf, 3, 1, Rotation.Deg90))), Is.True);
            Assert.That(hidden.IsMet(Layout(Open, target, Place("b", shelf, 3, 2, Rotation.Deg90))), Is.False, "1 マスずれると見える");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 置いていない家具は見えるも見えないもかなわない(bool isVisible)
        {
            var withBox = Layout(Open, Place("a", Box, 5, 5));

            Assert.That(new ViewCondition(Place.Of(Sofa), Place.Of(Box), isVisible).IsMet(withBox), Is.False, "見る家具が無い");
            Assert.That(new ViewCondition(Place.Of(Box), Place.Of(Sofa), isVisible).IsMet(withBox), Is.False, "見られる家具が無い");
        }

        [TestCase(5, 6, Rotation.Deg0, true, TestName = "向かう_すぐ前にある")]
        [TestCase(3, 6, Rotation.Deg0, true, TestName = "向かう_相手の端でもよい")]
        [TestCase(6, 6, Rotation.Deg0, false, TestName = "向かう_斜め前だと惜しい")]
        [TestCase(5, 7, Rotation.Deg0, false, TestName = "向かう_1マス空くと惜しい")]
        [TestCase(5, 6, Rotation.Deg180, false, TestName = "向かう_背を向けている")]
        [TestCase(2, 5, Rotation.Deg90, true, TestName = "向かう_左向き")]
        [TestCase(5, 4, Rotation.Deg180, true, TestName = "向かう_奥向き")]
        [TestCase(6, 5, Rotation.Deg270, true, TestName = "向かう_右向き")]
        public void すぐ前にある家具に向かっている(int x, int y, Rotation rotation, bool expected)
        {
            // 箱は (5, 5)、相手は幅 3 のソファ
            var condition = new FacingCondition(Place.Of(Box), Place.Of(Sofa));

            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 5, 5, rotation), Place("b", Sofa, x, y))), Is.EqualTo(expected));
        }

        [Test]
        public void 向かう先の目印はすぐ前の床()
        {
            var layout = Layout(Open, Place("a", Box, 5, 5, Rotation.Deg180), Place("b", Box, 1, 9));

            var marks = new FacingCondition(Place.Of(Box), Place.Of(Sofa)).MarksIn(layout);

            Assert.That(marks.IsToAvoid, Is.False);
            Assert.That(marks.Cells, Is.EqualTo(new[] { new GridPoint(5, 4) }), "壁の中には付けない");
        }

        [Test]
        public void 数を書くとその数だけ同じ家具に向かっている()
        {
            var two = new FacingCondition(Place.Of(Box), Place.Of(Sofa), count: 2);
            var sofa = Place("s", Sofa, 4, 5);
            var facing = Place("a", Box, 4, 4);

            Assert.That(two.IsMet(Layout(Open, sofa, facing)), Is.False, "1 つだけ");
            Assert.That(two.IsMet(Layout(Open, sofa, facing, Place("b", Box, 5, 4, Rotation.Deg180))), Is.False, "片方は背を向けている");
            Assert.That(two.IsMet(Layout(Open, sofa, facing, Place("b", Box, 5, 6, Rotation.Deg180))), Is.True, "向かい合わせ");
        }

        [Test]
        public void 二つの家具に一つずつ向かっていても同じ家具に二つとは数えない()
        {
            var two = new FacingCondition(Place.Of(Box), Place.Of(Sofa), count: 2);

            Assert.That(two.IsMet(Layout(Open, Place("s", Sofa, 1, 2), Place("t", Sofa, 6, 2), Place("a", Box, 1, 1), Place("b", Box, 6, 1))), Is.False);
        }

        [TestCase(9, 9, true, TestName = "空き_部屋いっぱい")]
        [TestCase(10, 9, false, TestName = "空き_壁までの長さより1マス長い")]
        public void 空きは床の広さまで(int width, int depth, bool expected)
        {
            Assert.That(new OpenFloorCondition(width, depth).IsMet(Layout(Open)), Is.EqualTo(expected));
        }

        [TestCase(5, true)]
        [TestCase(4, false)]
        public void 家具を1マスずらすと空く(int y, bool expected)
        {
            // 幅いっぱいの棚の手前に、奥行き 4 の空きを作る
            var shelf = new Furniture("shelf", "棚", 9, 1);

            Assert.That(new OpenFloorCondition(9, 4).IsMet(Layout(Walled(9, 7), Place("a", shelf, 1, y))), Is.EqualTo(expected));
        }

        [Test]
        public void 空きは縦横どちら向きでもよい()
        {
            var room = Walled(3, 6);

            Assert.That(new OpenFloorCondition(6, 3).IsMet(Layout(room)), Is.True);
            Assert.That(new OpenFloorCondition(4, 4).IsMet(Layout(room)), Is.False);
        }

        [Test]
        public void ラグは敷いてあってもよいがクッションはどかす()
        {
            var condition = new OpenFloorCondition(3, 3);
            var room = Walled(3, 3);

            Assert.That(condition.IsMet(Layout(room, Place("a", Rug, 1, 1))), Is.True);
            Assert.That(condition.IsMet(Layout(room, Place("a", Cushion, 2, 2))), Is.False);
        }

        [Test]
        public void 窓に面した空きは窓の前まで空ける()
        {
            var condition = new OpenFloorCondition(4, 4, Place.AnyWindow);

            Assert.That(condition.IsMet(Layout(Open)), Is.True);
            Assert.That(condition.IsMet(Layout(Open, Place("a", Box, 9, 9))), Is.False, "ほかの所は空いている");
        }

        [TestCase(5, 5, true, TestName = "家具のとなりの空き_となり")]
        [TestCase(4, 5, false, TestName = "家具のとなりの空き_間に1マスある")]
        [TestCase(5, 3, false, TestName = "家具のとなりの空き_ななめに触れるだけ")]
        public void 家具に面した空きはすぐとなりから始まる(int x, int y, bool expected)
        {
            // 4×4 マスは、右下の (6, 4) から (9, 9) の中だけで空く
            var shelf = new Furniture("shelf", "棚", 4, 1);
            var half = new Furniture("half", "幅 5 の箱", 5, 4);
            var layout = Layout(Open, Place("s", shelf, 1, 3), Place("t", shelf, 6, 3), Place("h", half, 1, 6), Place("a", Box, x, y));

            Assert.That(new OpenFloorCondition(4, 4, Place.Of(Box)).IsMet(layout), Is.EqualTo(expected));
        }

        [Test]
        public void 家具に面した空きはその家具を置いていなければかなわない()
        {
            var condition = new OpenFloorCondition(2, 2, Place.Of(Box));

            Assert.That(condition.IsMet(Layout(Open)), Is.False);
            Assert.That(condition.MarksIn(Layout(Open)).Cells, Is.Empty);
        }

        [Test]
        public void 家具に面した空きの目印はその家具を含まない()
        {
            var marks = new OpenFloorCondition(9, 8, Place.Of(Box)).MarksIn(Layout(Open, Place("a", Box, 1, 9))).Cells;

            Assert.That(marks.Count, Is.EqualTo(72));
            Assert.That(marks, Has.No.Member(new GridPoint(1, 9)));
        }

        [Test]
        public void 目印は見える所と近い所と空けやすい所を指す()
        {
            var room = Walled(5, 1);
            var fridge = Place("a", new Furniture("fridge", "冷蔵庫", 2, 1, isTall: true), 4, 1);

            var hidden = new ViewCondition(Place.Entrance, Place.Of(Box), isVisible: false).MarksIn(Layout(room));
            Assert.That(hidden.IsToAvoid, Is.True);
            Assert.That(hidden.Cells.Count, Is.EqualTo(5));

            var near = new NearCondition(Place.Of(Box), Place.AnyWindow, within: 1).MarksIn(Layout(room));
            Assert.That(near.IsToAvoid, Is.False);
            Assert.That(near.Cells.Select(cell => cell.X), Is.EqualTo(new[] { 3, 4, 5 }));

            var far = new FarCondition(Place.Of(Box), Place.AnyWindow, atLeast: 2).MarksIn(Layout(room));
            Assert.That(far.IsToAvoid, Is.True);
            Assert.That(far.Cells, Is.EqualTo(near.Cells));

            var open = new OpenFloorCondition(4, 1).MarksIn(Layout(room, fridge));
            Assert.That(open.Cells.Select(cell => cell.X), Is.EqualTo(new[] { 1, 2, 3, 4 }), "1 マスだけふさがっている");
        }
    }
}
