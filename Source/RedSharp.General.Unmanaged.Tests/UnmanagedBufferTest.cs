using System;
using System.Collections.Generic;
using System.Linq;
using RedSharp.General.Unmanaged;

namespace RedSharp.General.Unmanaged.Tests
{
    public class UnmanagedBufferTest
    {
        [Test]
        public void ZeroLength_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new UnmanagedBuffer<int>(0));

            Assert.That(exception!.ParamName, Is.EqualTo("length"));
        }

        [Test]
        public void ReadOnlyList_MatchesBuffer()
        {
            using var buffer = new UnmanagedBuffer<int>(10);

            for (var i = 0; i < buffer.Length; i++)
                buffer[i] = i * i;

            IReadOnlyList<int> list = buffer;

            Assert.That(list.Count, Is.EqualTo(10));
            Assert.That(list[3], Is.EqualTo(9));
            Assert.That(buffer.ElementAt(4), Is.EqualTo(16));
            Assert.That(buffer.ToArray(), Is.EqualTo(Enumerable.Range(0, 10).Select(i => i * i)));
        }

        [Test]
        public void Indexer_OutOfRange_Throws()
        {
            using var buffer = new UnmanagedBuffer<int>(4);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = buffer[4]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = buffer[-1]);
        }

        [Test]
        public void NotLeaveOpen_DisposesBasic()
        {
            var basic = new UnmanagedBuffer<byte>(64);

            var buffer = new UnmanagedBuffer<int>(basic, 4, makeCopy: false, leaveOpen: false);

            buffer.Dispose();

            Assert.That(basic.IsDisposed, Is.True);
        }
    }
}
