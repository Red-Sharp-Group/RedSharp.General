using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using RedSharp.General.Unmanaged.Enums;
using RedSharp.General.Unmanaged.Helpers;

namespace RedSharp.General.Unmanaged.Tests.Helpers
{
    public class SharedMemoryTest
    {
        private struct Counter
        {
            public int Value;
        }

        private static string CreateName() => "rs_test_" + Guid.NewGuid().ToString("N").Substring(0, 8);

        [Test]
        public void StructureWrapper_IsNotACopy()
        {
            var name = CreateName();

            using var wrapper = SharedMemory.CreateStructureWrapper<Counter>(name, out var creator);
            using var other = new SharedMemoryObject(name, (uint)Marshal.SizeOf<Counter>(), SharedMemoryMode.OpenExisting);
            using var mapping = new SharedMemoryMapping(other);

            wrapper.Value.Value = 42;

            Assert.That(Marshal.ReadInt32(mapping.UnsafeHandle), Is.EqualTo(42));

            creator.Dispose();
        }

        [Test]
        public void Buffer_Dispose_UnmapsView()
        {
            var name = CreateName();

            var buffer = SharedMemory.CreateBuffer<int>(name, 16, out var creator);

            //the view keeps the object alive on Windows, so the object disappears only if the view is unmapped
            buffer.Dispose();
            creator.Dispose();

            Assert.Throws<Win32Exception>(() => new SharedMemoryObject(name, 16 * sizeof(int), SharedMemoryMode.OpenExisting));
        }

        [Test]
        public void StructureWrapper_Dispose_UnmapsView()
        {
            var name = CreateName();

            var wrapper = SharedMemory.CreateStructureWrapper<Counter>(name, out var creator);

            wrapper.Dispose();
            creator.Dispose();

            Assert.Throws<Win32Exception>(() => new SharedMemoryObject(name, (uint)Marshal.SizeOf<Counter>(), SharedMemoryMode.OpenExisting));
        }
    }
}
