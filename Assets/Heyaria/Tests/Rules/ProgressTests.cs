using System.Collections.Generic;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class ProgressTests
    {
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 3);
        private static readonly Furniture Chair = new Furniture("chair", "いす", 1, 1, limit: 2);
        private static readonly ResidentRequest First = Request("first", Chair);
        private static readonly ResidentRequest Second = Request("second", null);
        private static readonly ResidentRequest Last = Request("last", Chair, "first", "second");
        private static readonly ResidentRequest[] All = { First, Second, Last };

        [Test]
        public void お礼の家具は引き渡した人の数だけ使える()
        {
            Assert.That(new Progress(All, new string[0]).LimitOf(Chair), Is.Zero);
            Assert.That(new Progress(All, new[] { "first" }).LimitOf(Chair), Is.EqualTo(1));
            Assert.That(new Progress(All, new[] { "first", "first" }).LimitOf(Chair), Is.EqualTo(1), "何度引き渡しても 1 回分");
            Assert.That(new Progress(All, new[] { "first", "second", "last" }).LimitOf(Chair), Is.EqualTo(2));
        }

        [Test]
        public void お礼でない小物は最初から上限まで使える()
        {
            Assert.That(new Progress(All, new string[0]).LimitOf(Plant), Is.EqualTo(3));
        }

        [Test]
        public void 待っている人をすべて引き渡すと依頼が開く()
        {
            Assert.That(new Progress(All, new string[0]).WaitingFor(First), Is.Empty, "条件の無い依頼は最初から開いている");
            Assert.That(new Progress(All, new string[0]).WaitingFor(Last), Is.EqualTo(new[] { First, Second }));
            Assert.That(new Progress(All, new[] { "second" }).WaitingFor(Last), Is.EqualTo(new[] { First }), "残っている人だけ");
            Assert.That(new Progress(All, new[] { "second", "first" }).WaitingFor(Last), Is.Empty);
        }

        [Test]
        public void 読み込めなかった依頼を待ち続けない()
        {
            Assert.That(new Progress(new[] { First, Last }, new[] { "first" }).WaitingFor(Last), Is.Empty);
        }

        private static ResidentRequest Request(string id, Furniture gift, params string[] opensAfter)
        {
            var thanks = new SpeechLines(new[] { ((IReadOnlyList<Condition>)new Condition[0], "どうも") });
            var wish = new Wish("wish", "箱が窓のそば", "近づける", true, new[] { new NearCondition(Place.Of(Box), Place.AnyWindow, 1) }, thanks);
            return new ResidentRequest(id, id, "部屋", "手紙", new[] { wish }, "どうも", "ぜんぶ", thanks, "では", gift == null ? null : new Gift(gift, "どうぞ"), opensAfter);
        }
    }
}
