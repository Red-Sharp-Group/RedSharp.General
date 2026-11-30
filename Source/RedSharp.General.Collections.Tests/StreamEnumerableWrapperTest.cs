using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RedSharp.General.Collections.Tests
{
    public class StreamEnumerableWrapperTest
    {
        private static readonly byte[] _data = Enumerable.Range(0, 100).Select(x => (byte)x).ToArray();

        [Test]
        public void CopyTo_Ends_AndCopiesExactBytes()
        {
            //the old Read never returned 0 and added one junk byte, so CopyTo never ended
            using var stream = new StreamEnumerableWrapper(_data);
            using var result = new MemoryStream();

            stream.CopyTo(result, 7);

            Assert.That(result.ToArray(), Is.EqualTo(_data));
            Assert.That(stream.Position, Is.EqualTo(_data.Length));
        }

        [Test]
        public void Read_UsesOffsetAndCount()
        {
            using var stream = new StreamEnumerableWrapper(_data);

            var buffer = new byte[50];

            Assert.That(stream.Read(buffer, 10, 20), Is.EqualTo(20));
            Assert.That(buffer.Skip(10).Take(20), Is.EqualTo(_data.Take(20)));
            Assert.That(buffer.Take(10), Is.All.EqualTo(0));
            Assert.That(buffer.Skip(30), Is.All.EqualTo(0));

            //a small count in a big buffer was rejected by the old check
            Assert.That(stream.Read(buffer, 0, 5), Is.EqualTo(5));
            Assert.That(buffer.Take(5), Is.EqualTo(_data.Skip(20).Take(5)));
        }

        [Test]
        public void Read_AtEnd_ReturnsZero()
        {
            using var stream = new StreamEnumerableWrapper(new byte[] { 1, 2, 3 });

            var buffer = new byte[10];

            Assert.That(stream.Read(buffer, 0, 10), Is.EqualTo(3));
            Assert.That(stream.Read(buffer, 0, 10), Is.EqualTo(0));
            Assert.That(stream.ReadByte(), Is.EqualTo(-1));
        }

        [Test]
        public void EmptySequence_ReturnsZero()
        {
            using var stream = new StreamEnumerableWrapper(Array.Empty<byte>());

            Assert.That(stream.Read(new byte[4], 0, 4), Is.EqualTo(0));
        }

        [Test]
        public void ReadByte_ReturnsBytesInOrder()
        {
            using var stream = new StreamEnumerableWrapper(new byte[] { 200, 0, 7 });

            Assert.That(stream.ReadByte(), Is.EqualTo(200));
            Assert.That(stream.ReadByte(), Is.EqualTo(0));
            Assert.That(stream.ReadByte(), Is.EqualTo(7));
            Assert.That(stream.ReadByte(), Is.EqualTo(-1));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            using var stream = new StreamEnumerableWrapper(_data);

            var buffer = new byte[10];

            Assert.Throws<ArgumentNullException>(() => stream.Read(null, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Read(buffer, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Read(buffer, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Read(buffer, 5, 6));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Read(buffer, 11, 0));
            Assert.Throws<NotSupportedException>(() => _ = stream.Length);
            Assert.Throws<NotSupportedException>(() => stream.Position = 0);
        }

        [Test]
        public void Dispose_DisposesEnumerator()
        {
            var isFinished = false;

            IEnumerable<byte> Sequence()
            {
                try
                {
                    yield return 1;
                    yield return 2;
                }
                finally
                {
                    isFinished = true;
                }
            }

            var stream = new StreamEnumerableWrapper(Sequence());

            stream.ReadByte();
            stream.Dispose();

            Assert.That(isFinished, Is.True);
            Assert.That(stream.IsDisposed, Is.True);
            Assert.That(stream.CanRead, Is.False);
            Assert.Throws<ObjectDisposedException>(() => stream.ReadByte());
            Assert.Throws<ObjectDisposedException>(() => stream.Read(new byte[1], 0, 1));
        }
    }
}
