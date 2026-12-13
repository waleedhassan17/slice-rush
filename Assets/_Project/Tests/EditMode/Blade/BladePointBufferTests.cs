using System;
using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class BladePointBufferTests
    {
        [Test]
        public void NewestPointComesFirst()
        {
            BladePointBuffer buffer = Filled(3);
            Assert.That(buffer.Count, Is.EqualTo(3));
            Assert.That(buffer[0].Time, Is.EqualTo(2d));
            Assert.That(buffer[2].Time, Is.EqualTo(0d));
        }

        [TestCase(32)]
        [TestCase(33)]
        [TestCase(40)]
        [TestCase(100)]
        public void AFullBufferKeepsTheLast32Points(int added)
        {
            BladePointBuffer buffer = Filled(added);
            Assert.That(buffer.Count, Is.EqualTo(32));
            for (int age = 0; age < buffer.Count; age++)
            {
                Assert.That(buffer[age].Time, Is.EqualTo((double)(added - 1 - age)), $"Age {age}");
            }
        }

        [Test]
        public void ReadingPastTheEndThrows()
        {
            BladePointBuffer buffer = Filled(3);
            Assert.That(() => buffer[3], Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => buffer[-1], Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ClearingEmptiesTheBufferAndItCanBeReused()
        {
            BladePointBuffer buffer = Filled(40);
            buffer.Clear();
            Assert.That(buffer.Count, Is.Zero);

            buffer.Add(new BladePoint(Vector2.one, 7d, 1));
            Assert.That(buffer.Count, Is.EqualTo(1));
            Assert.That(buffer[0].Time, Is.EqualTo(7d));
        }

        private static BladePointBuffer Filled(int count)
        {
            var buffer = new BladePointBuffer();
            for (int i = 0; i < count; i++)
            {
                buffer.Add(new BladePoint(new Vector2(i, 0f), i, 1));
            }

            return buffer;
        }
    }
}
