using System;
using System.Linq;

namespace RedSharp.General.Collections.Tests
{
    public class BinaryArrayTest
    {
        [TestCase(1, 10, 2)]
        [TestCase(2, 4, 1)]
        [TestCase(2, 5, 2)]
        [TestCase(4, 3, 2)]
        [TestCase(8, 3, 3)]
        [TestCase(8, 0, 0)]
        public void Capacity_IsRoundedUp(int bitCount, int length, int expected)
        {
            Assert.That(new BinaryArray(bitCount, length).Capacity, Is.EqualTo(expected));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(8)]
        public void SetAndGet_AllValues(int bitCount)
        {
            var max = (1 << bitCount) - 1;
            var array = new BinaryArray(bitCount, 37);

            for (var i = 0; i < array.Length; i++)
                array[i] = (byte)(i * 7 % (max + 1));

            for (var i = 0; i < array.Length; i++)
                Assert.That(array[i], Is.EqualTo((byte)(i * 7 % (max + 1))), $"index {i}");
        }

        [Test]
        public void BitOrder_FromLowestBits()
        {
            var array = new BinaryArray(2, 4);

            array[0] = 0;
            array[1] = 1;
            array[2] = 2;
            array[3] = 3;

            Assert.That(array.ToSpan()[0], Is.EqualTo(0b_11_10_01_00));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            var array = new BinaryArray(2, 4);

            Assert.Throws<ArgumentOutOfRangeException>(() => new BinaryArray(3, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = array[4]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = array[-1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => array[0] = 4);
        }

        [Test]
        public void BigLength_DoesNotOverflow()
        {
            //8 * 268 435 456 overflows int (the smallest such length), the old code threw OverflowException
            var array = new BinaryArray(8, 268_435_456);

            array[268_435_455] = 42;

            Assert.That(array.Capacity, Is.EqualTo(268_435_456));
            Assert.That(array[268_435_455], Is.EqualTo(42));
        }

        [Test]
        public void ReadOnlyList_AndEnumeration()
        {
            var array = new BinaryArray(4, 3);

            array[1] = 15;

            Assert.That(array.Count(), Is.EqualTo(3));
            Assert.That(array.ToArray(), Is.EqualTo(new byte[] { 0, 15, 0 }));

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var item in array)
                    array[0] = 1;
            });
        }
    }
}
