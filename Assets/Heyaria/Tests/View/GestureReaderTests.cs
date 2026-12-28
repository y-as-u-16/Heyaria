using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class GestureReaderTests
    {
        private const float TapSlop = 10f;

        private Recorder recorder;
        private GestureReader reader;

        [SetUp]
        public void SetUp()
        {
            recorder = new Recorder();
            reader = new GestureReader(recorder, TapSlop);
        }

        [Test]
        public void 家具に触れてすぐ離すとタップになる()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Lifted(1, 100, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "tap" }));
        }

        [Test]
        public void 指が少しずれてもタップになる()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 106, 100) });
            reader.Read(new[] { Lifted(1, 106, 108) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "tap" }));
        }

        [Test]
        public void 触れている指を離すまで待つと残った指では何も起きない()
        {
            recorder.IsFurnitureUnderFinger = true;
            reader.Read(new[] { Touching(1, 100, 100) });

            reader.WaitForRelease();
            reader.Read(new[] { Touching(1, 160, 100) });
            reader.Read(new[] { Lifted(1, 160, 100) });
            Assert.That(recorder.Log, Is.EqualTo(new[] { "press" }));

            reader.Read(new[] { Touching(2, 100, 100) });
            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "press" }));
        }

        [Test]
        public void 家具の無い所のタップは家具のタップと区別する()
        {
            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Lifted(1, 100, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "tap empty" }));
        }

        [Test]
        public void 視点を回したあとに離しても空のタップにならない()
        {
            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Lifted(1, 120, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press" }));
        }

        [Test]
        public void すばやくなぞって離したり打ち切られたりしても空のタップにならない()
        {
            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Lifted(1, 160, 100) });
            reader.Read(new[] { Touching(2, 100, 100) });
            reader.Read(new[] { new Finger(2, new Vector2(100, 100), FingerPhase.Canceled) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "press" }));
        }

        [Test]
        public void 家具に触れて動かすとドラッグになり離すと置く()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Touching(1, 140, 100) });
            reader.Read(new[] { Lifted(1, 150, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 120", "drag 140", "drag 150", "drop" }));
        }

        [Test]
        public void ドラッグを始めてから元の場所で離してもタップにならない()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Lifted(1, 100, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 120", "drag 100", "drop" }));
        }

        [Test]
        public void 触れた次のフレームで離れた位置へ払ってもその場所に置く()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Lifted(1, 160, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 160", "drop" }));
        }

        [Test]
        public void 家具の無い所を動かすと視点が回る()
        {
            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Touching(1, 125, 100) });
            reader.Read(new[] { Lifted(1, 125, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "orbit 5" }));
        }

        [Test]
        public void 二本指で拡大縮小になる()
        {
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(1, 90, 100), Touching(2, 210, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "pinch 100>120" }));
        }

        [Test]
        public void 指の並び順が入れ替わっても同じ指を追う()
        {
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(2, 210, 100), Touching(1, 90, 100) });

            Assert.That(recorder.LastPinch.First.x, Is.EqualTo(90f));
            Assert.That(recorder.LastPinch.Second.x, Is.EqualTo(210f));
        }

        [Test]
        public void 三本目の指は拡大縮小に影響しない()
        {
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(1, 90, 100), Touching(2, 210, 100), Touching(3, 500, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "pinch 100>120" }));
        }

        [Test]
        public void 家具を動かし始める前に二本目が触れると拡大縮小になり家具は回らない()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 220, 100) });
            reader.Read(new[] { Lifted(1, 100, 100), Lifted(2, 220, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "pinch 100>120" }));
        }

        [Test]
        public void 家具を動かしている間の二本目の指は無視する()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Touching(1, 130, 100), Touching(2, 300, 100) });
            reader.Read(new[] { Touching(2, 400, 100), Touching(1, 140, 100) });
            reader.Read(new[] { Lifted(1, 140, 100), Touching(2, 400, 100) });
            reader.Read(new[] { Touching(2, 450, 100) });
            reader.Read(new[] { Lifted(2, 450, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 120", "drag 130", "drag 140", "drag 140", "drop" }));
        }

        [Test]
        public void 視点を回している途中で二本目が触れると拡大縮小に切り替わる()
        {
            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { Touching(1, 120, 100), Touching(2, 220, 100) });
            reader.Read(new[] { Touching(1, 120, 100), Touching(2, 240, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "pinch 100>120" }));
        }

        [Test]
        public void 拡大縮小のあとに残った指では何も動かない()
        {
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Lifted(2, 200, 100) });
            reader.Read(new[] { Touching(1, 300, 100) });
            reader.Read(new[] { Lifted(1, 300, 100) });

            Assert.That(recorder.Log, Is.Empty);
        }

        [Test]
        public void 一本を残して触れ直すとまた拡大縮小できる()
        {
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Lifted(2, 200, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Touching(3, 150, 100) });
            reader.Read(new[] { Touching(1, 100, 100), Touching(3, 160, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "pinch 50>60" }));
        }

        [Test]
        public void すべての指を離せば次の操作ができる()
        {
            recorder.IsFurnitureUnderFinger = true;
            reader.Read(new[] { Touching(1, 100, 100), Touching(2, 200, 100) });
            reader.Read(new[] { Lifted(1, 100, 100), Lifted(2, 200, 100) });

            reader.Read(new[] { Touching(3, 100, 100) });
            reader.Read(new[] { Lifted(3, 100, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "tap" }));
        }

        [Test]
        public void タップの途中で打ち切られたら回さない()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { new Finger(1, new Vector2(100, 100), FingerPhase.Canceled) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press" }));
        }

        [Test]
        public void ドラッグの途中で打ち切られたら取り消す()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new[] { new Finger(1, new Vector2(120, 100), FingerPhase.Canceled) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 120", "cancel" }));
        }

        [Test]
        public void 知らせが無いまま指が消えてもドラッグを取り消して次の操作ができる()
        {
            recorder.IsFurnitureUnderFinger = true;

            reader.Read(new[] { Touching(1, 100, 100) });
            reader.Read(new[] { Touching(1, 120, 100) });
            reader.Read(new Finger[0]);
            reader.Read(new[] { Touching(2, 50, 100) });

            Assert.That(recorder.Log, Is.EqualTo(new[] { "press", "drag 120", "cancel", "press" }));
        }

        private static Finger Touching(int id, float x, float y) => new Finger(id, new Vector2(x, y));

        private static Finger Lifted(int id, float x, float y) => new Finger(id, new Vector2(x, y), FingerPhase.Lifted);

        private sealed class Recorder : IGestureTarget
        {
            public bool IsFurnitureUnderFinger { get; set; }

            public List<string> Log { get; } = new List<string>();

            public FingerPair LastPinch { get; private set; }

            public bool Press(Vector2 position)
            {
                Log.Add("press");
                return IsFurnitureUnderFinger;
            }

            public void Tap() => Log.Add("tap");

            public void TapEmpty() => Log.Add("tap empty");

            public void DragTo(Vector2 position) => Log.Add($"drag {position.x}");

            public void Drop() => Log.Add("drop");

            public void CancelDrag() => Log.Add("cancel");

            public void Orbit(Vector2 movement) => Log.Add($"orbit {movement.x}");

            public void Pinch(FingerPair before, FingerPair after)
            {
                LastPinch = after;
                Log.Add($"pinch {before.Span}>{after.Span}");
            }
        }
    }
}
