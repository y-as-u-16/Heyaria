using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class UiTouchFilterTests
    {
        private const float PanelTop = 100f;

        private UiTouchFilter filter;

        [SetUp]
        public void SetUp() => filter = new UiTouchFilter(position => position.y < PanelTop);

        [Test]
        public void パネルで始まった指は外へ出ても離れるまで部屋に渡さない()
        {
            Assert.That(Read(At(1, 50f)), Is.Empty);
            Assert.That(Read(At(1, 300f)), Is.Empty);
            Assert.That(Read(At(1, 300f, FingerPhase.Lifted)), Is.Empty);
        }

        [Test]
        public void 部屋で始まった指はパネルの上に来ても渡し続ける()
        {
            Assert.That(Read(At(1, 300f)), Is.EqualTo(new[] { 1 }));
            Assert.That(Read(At(1, 50f)), Is.EqualTo(new[] { 1 }));
            Assert.That(Read(At(1, 50f, FingerPhase.Lifted)), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void パネルと部屋の指を分ける()
        {
            Assert.That(Read(At(1, 300f), At(2, 50f)), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void 離れたあとに同じ番号の指が部屋に触れたら渡す()
        {
            Read(At(1, 50f, FingerPhase.Lifted));
            Read();

            Assert.That(Read(At(1, 300f)), Is.EqualTo(new[] { 1 }));
        }

        private static Finger At(int id, float y, FingerPhase phase = FingerPhase.Touching) => new Finger(id, new Vector2(50f, y), phase);

        private IEnumerable<int> Read(params Finger[] fingers)
        {
            var list = fingers.ToList();
            filter.RemoveUiTouches(list);
            return list.Select(finger => finger.Id).ToList();
        }
    }
}
