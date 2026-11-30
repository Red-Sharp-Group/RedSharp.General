using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RedSharp.General.Unmanaged.Tests
{
    public class UnmanagedStreamWrapperTest
    {
        [Test]
        public void WriteAndRead_RoundTrip()
        {
            using var memory = new UnmanagedBuffer<byte>(16);
            using var stream = new UnmanagedStreamWrapper(memory);

            var data = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();

            stream.Write(data, 0, data.Length);
            stream.Position = 0;

            var result = new byte[16];

            Assert.That(stream.Read(result, 0, result.Length), Is.EqualTo(16));
            Assert.That(result, Is.EqualTo(data));
            Assert.That(stream.Read(result, 0, result.Length), Is.EqualTo(0));
        }

        [Test]
        public void Write_DoesNotFit_ThrowsAndWritesNothing()
        {
            using var memory = new UnmanagedBuffer<byte>(8);
            using var stream = new UnmanagedStreamWrapper(memory);

            stream.Position = 4;

            Assert.Throws<NotSupportedException>(() => stream.Write(new byte[] { 1, 2, 3, 4, 5 }, 0, 5));
            Assert.That(stream.Position, Is.EqualTo(4));
            Assert.That(memory.ToArray(), Is.All.EqualTo(0));
        }

        [Test]
        public void Position_AtAndBeyondEnd()
        {
            using var memory = new UnmanagedBuffer<byte>(8);
            using var stream = new UnmanagedStreamWrapper(memory);

            stream.Position = 8;

            Assert.That(stream.ReadByte(), Is.EqualTo(-1));

            stream.Position = 100;

            Assert.That(stream.Read(new byte[4], 0, 4), Is.EqualTo(0));
            Assert.Throws<NotSupportedException>(() => stream.WriteByte(1));
        }

        [Test]
        public void Seek_Works()
        {
            using var memory = new UnmanagedBuffer<byte>(8);
            using var stream = new UnmanagedStreamWrapper(memory);

            Assert.That(stream.CanSeek, Is.True);
            Assert.That(stream.Seek(-2, SeekOrigin.End), Is.EqualTo(6));
            Assert.That(stream.Seek(1, SeekOrigin.Current), Is.EqualTo(7));
            Assert.That(stream.Seek(3, SeekOrigin.Begin), Is.EqualTo(3));
            Assert.Throws<IOException>(() => stream.Seek(-4, SeekOrigin.Current));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Seek(long.MaxValue, SeekOrigin.End));
        }

        [Test]
        public void ByteAndSpan_Overloads()
        {
            using var memory = new UnmanagedBuffer<byte>(4);
            using var stream = new UnmanagedStreamWrapper(memory);

            stream.WriteByte(10);
            stream.Write(new ReadOnlySpan<byte>(new byte[] { 20, 30 }));
            stream.Position = 0;

            Span<byte> result = stackalloc byte[3];

            Assert.That(stream.ReadByte(), Is.EqualTo(10));
            Assert.That(stream.Read(result), Is.EqualTo(3));
            Assert.That(result.ToArray(), Is.EqualTo(new byte[] { 20, 30, 0 }));
        }

        [Test]
        public void InvalidBuffer_Throws()
        {
            using var memory = new UnmanagedBuffer<byte>(4);
            using var stream = new UnmanagedStreamWrapper(memory);

            Assert.Throws<ArgumentNullException>(() => stream.Read(null!, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Read(new byte[16], 10, int.MaxValue));
        }

        [Test]
        public void Dispose_LeaveOpen()
        {
            var kept = new UnmanagedBuffer<byte>(4);
            var owned = new UnmanagedBuffer<byte>(4);

            var keeping = new UnmanagedStreamWrapper(kept, leaveOpen: true);
            var owning = new UnmanagedStreamWrapper(owned, leaveOpen: false);

            keeping.Dispose();
            owning.Dispose();
            owning.Dispose();

            Assert.That(kept.IsDisposed, Is.False);
            Assert.That(owned.IsDisposed, Is.True);
            Assert.That(owning.CanRead, Is.False);
            Assert.Throws<ObjectDisposedException>(() => _ = owning.Position);

            kept.Dispose();
        }

        [Test]
        public void Dispose_Concurrent_DisposesMemoryOnce()
        {
            var memory = new UnmanagedBuffer<byte>(4);
            var stream = new UnmanagedStreamWrapper(memory, leaveOpen: false);

            Parallel.For(0, 64, _ => stream.Dispose());

            Assert.That(stream.IsDisposed, Is.True);
            Assert.That(memory.IsDisposed, Is.True);
        }
    }
}
