using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RedSharp.General.Collections.Tests
{
    public class EnumerableStreamWrapperTest
    {
        private class NonSeekableStream : MemoryStream
        {
            public NonSeekableStream(byte[] data) : base(data)
            { }

            public override bool CanSeek => false;
        }

        private static readonly byte[] _data = Enumerable.Range(0, 10).Select(x => (byte)x).ToArray();

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(10)]
        [TestCase(4096)]
        public void ReadsAllBytes_WithAnyBufferSize(int bufferSize)
        {
            using var wrapper = new EnumerableStreamWrapper(new MemoryStream(_data), bufferSize);

            Assert.That(wrapper.ToArray(), Is.EqualTo(_data));
        }

        [Test]
        public void EachEnumeration_StartsFromPositionAtCreation()
        {
            var stream = new MemoryStream(_data) { Position = 4 };

            using var wrapper = new EnumerableStreamWrapper(stream, 3);

            Assert.That(wrapper.ToArray(), Is.EqualTo(_data.Skip(4)));
            Assert.That(wrapper.ToArray(), Is.EqualTo(_data.Skip(4)));

            using var enumerator = wrapper.GetEnumerator();

            enumerator.MoveNext();
            enumerator.MoveNext();
            enumerator.Reset();

            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(4));
        }

        [Test]
        public void NonSeekableStream_IsEnumeratedOnlyOnce()
        {
            using var wrapper = new EnumerableStreamWrapper(new NonSeekableStream(_data), 3);

            using var enumerator = wrapper.GetEnumerator();

            Assert.Throws<NotSupportedException>(() => enumerator.Reset());
            Assert.Throws<NotSupportedException>(() => wrapper.GetEnumerator());
        }

        [Test]
        public void MoveNext_AfterEnd_DoesNotReadAgain()
        {
            var stream = new MemoryStream(_data);

            using var wrapper = new EnumerableStreamWrapper(stream, 4);
            using var enumerator = wrapper.GetEnumerator();

            while (enumerator.MoveNext())
            { }

            stream.Position = 0;

            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void Dispose_RespectsLeaveOpen()
        {
            var owned = new MemoryStream(_data);
            var notOwned = new MemoryStream(_data);

            new EnumerableStreamWrapper(owned).Dispose();
            new EnumerableStreamWrapper(notOwned, leaveOpen: true).Dispose();

            Assert.That(owned.CanRead, Is.False);
            Assert.That(notOwned.CanRead, Is.True);
        }

        [Test]
        public void Enumerator_AfterWrapperDispose_Throws()
        {
            var wrapper = new EnumerableStreamWrapper(new MemoryStream(_data), leaveOpen: true);
            var enumerator = wrapper.GetEnumerator();

            wrapper.Dispose();

            Assert.Throws<ObjectDisposedException>(() => enumerator.MoveNext());
            Assert.Throws<ObjectDisposedException>(() => wrapper.GetEnumerator());
        }

        [Test]
        public async Task Async_ReadsAllBytes()
        {
            using var wrapper = new EnumerableStreamWrapper(new MemoryStream(_data), 3);

            var result = new List<byte>();

            await foreach (var item in wrapper)
                result.Add(item);

            Assert.That(result, Is.EqualTo(_data));
        }

        [Test]
        public void Async_Cancelled_Throws()
        {
            using var wrapper = new EnumerableStreamWrapper(new MemoryStream(_data), 3);
            using var source = new CancellationTokenSource();

            source.Cancel();

            Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await foreach (var item in wrapper.WithCancellation(source.Token))
                { }
            });
        }
    }
}
