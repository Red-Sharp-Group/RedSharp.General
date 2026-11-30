using System;
using RedSharp.General.Unmanaged;

namespace RedSharp.General.Unmanaged.Tests.Helpers
{
    public class UnmanagedHelperTest
    {
        [Test]
        public void ToSpanOfItems_DefaultSize_GoesToTheEnd()
        {
            using var buffer = new UnmanagedBuffer<int>(10);

            buffer[5] = 42;

            var span = buffer.ToSpanOfItems(offset: 5);

            Assert.That(span.Length, Is.EqualTo(5));
            Assert.That(span[0], Is.EqualTo(42));
        }

        [TestCase(11, -1)]
        [TestCase(5, 6)]
        [TestCase(1, int.MaxValue)]
        public void ToSpanOfItems_OutOfRange_Throws(int offset, int size)
        {
            using var buffer = new UnmanagedBuffer<int>(10);

            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.ToSpanOfItems(offset, size));
        }

        [Test]
        public void ToSpanOfItems_ChangesInPlace()
        {
            using var buffer = new UnmanagedBuffer<int>(4);

            buffer.ToSpanOfItems().Fill(7);

            Assert.That(buffer[3], Is.EqualTo(7));
        }

        [Test]
        public void ToSpanOfBytes_DefaultSize_GoesToTheEnd()
        {
            using var buffer = new UnmanagedBuffer<byte>(64);

            Assert.That(buffer.ToSpanOfBytes(16).Length, Is.EqualTo(48));
            Assert.That(buffer.ToSpanOfBytes(64).Length, Is.EqualTo(0));
        }

        [TestCase(65ul, -1)]
        [TestCase(16ul, 49)]
        [TestCase(ulong.MaxValue, 1)]
        public void ToSpanOfBytes_OutOfRange_Throws(ulong offset, int size)
        {
            using var buffer = new UnmanagedBuffer<byte>(64);

            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.ToSpanOfBytes(offset, size));
        }
    }
}
