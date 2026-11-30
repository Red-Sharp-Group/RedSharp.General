using System;
using System.Runtime.InteropServices;
using RedSharp.General.Unmanaged;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Enums;
using RedSharp.General.Unmanaged.Helpers;

namespace RedSharp.General.Unmanaged.Tests.Abstracts
{
    public class UnmanagedMemoryBaseTest
    {
        /// <summary>
        /// Opens protected methods of <see cref="UnmanagedMemoryBase"/>.
        /// </summary>
        private class TestMemory : UnmanagedMemoryBase
        {
            public TestMemory(ulong size) => Initialize(size);

            public TestMemory(IntPtr pointer, ulong size, bool makeCopy) => Initialize(pointer, size, makeCopy);

            public void Grow(ulong newSize) => ReInitialize(newSize);
        }

        private static void Fill(IntPtr pointer, int size, byte value)
        {
            for (var i = 0; i < size; i++)
                Marshal.WriteByte(pointer, i, value);
        }

        private static void AssertAll(IntPtr pointer, int offset, int size, byte value)
        {
            for (var i = offset; i < offset + size; i++)
                Assert.That(Marshal.ReadByte(pointer, i), Is.EqualTo(value), $"byte {i}");
        }

        [Test]
        public void Allocate_IsZeroedAndOwned()
        {
            using var memory = new TestMemory(4096);

            Assert.That(memory.IsHandleOwner, Is.True);
            Assert.That(memory.Size, Is.EqualTo(4096));
            AssertAll(memory.UnsafeHandle, 0, 4096, 0);
        }

        [Test]
        public void Dispose_ResetsHandle()
        {
            var memory = new TestMemory(16);

            memory.Dispose();

            Assert.That(memory.UnsafeHandle, Is.EqualTo(IntPtr.Zero));
            Assert.That(memory.Size, Is.EqualTo(0));
            Assert.That(memory.IsDisposed, Is.True);
        }

        [Test]
        public void ReInitialize_KeepsDataAndZeroesNewPart()
        {
            using var memory = new TestMemory(64);

            Fill(memory.UnsafeHandle, 64, 0xAB);

            memory.Grow(1024);

            Assert.That(memory.Size, Is.EqualTo(1024));
            AssertAll(memory.UnsafeHandle, 0, 64, 0xAB);
            AssertAll(memory.UnsafeHandle, 64, 1024 - 64, 0);
        }

        [Test]
        public void MakeCopy_True_CopiesAndOwns()
        {
            var source = Marshal.AllocHGlobal(32);

            try
            {
                Fill(source, 32, 7);

                using var memory = new TestMemory(source, 32, makeCopy: true);

                Fill(source, 32, 9);

                Assert.That(memory.IsHandleOwner, Is.True);
                Assert.That(memory.UnsafeHandle, Is.Not.EqualTo(source));
                AssertAll(memory.UnsafeHandle, 0, 32, 7);
            }
            finally
            {
                Marshal.FreeHGlobal(source);
            }
        }

        [Test]
        public void MakeCopy_False_SharesAndDoesNotOwn()
        {
            var source = Marshal.AllocHGlobal(32);

            try
            {
                var memory = new TestMemory(source, 32, makeCopy: false);

                Assert.That(memory.IsHandleOwner, Is.False);
                Assert.That(memory.UnsafeHandle, Is.EqualTo(source));
                Assert.Throws<InvalidOperationException>(() => memory.Grow(64));

                //has to leave the foreign memory alive, FreeHGlobal below would crash otherwise
                memory.Dispose();
            }
            finally
            {
                Marshal.FreeHGlobal(source);
            }
        }

        [Test]
        public void UnmanagedBuffer_IsZeroed()
        {
            using var buffer = new UnmanagedBuffer<long>(100);

            for (var i = 0; i < buffer.Length; i++)
                Assert.That(buffer[i], Is.EqualTo(0));
        }

        [Test]
        public void UnmanagedList_GrowsAndKeepsItems()
        {
            using var list = new UnmanagedList<int>(1);

            for (var i = 0; i < 1000; i++)
                list.Add(i);

            Assert.That(list.Count, Is.EqualTo(1000));

            for (var i = 0; i < 1000; i++)
                Assert.That(list[i], Is.EqualTo(i));
        }

        [Test]
        public void SharedMemoryBuffer_IsNotACopy()
        {
            var name = "rs_test_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            using var buffer = SharedMemory.CreateBuffer<int>(name, 16, out var creator);
            using var other = new SharedMemoryObject(name, 16 * sizeof(int), SharedMemoryMode.OpenExisting);
            using var mapping = new SharedMemoryMapping(other);

            buffer[3] = 42;

            Assert.That(Marshal.ReadInt32(mapping.UnsafeHandle, 3 * sizeof(int)), Is.EqualTo(42));

            creator.Dispose();
        }
    }
}
