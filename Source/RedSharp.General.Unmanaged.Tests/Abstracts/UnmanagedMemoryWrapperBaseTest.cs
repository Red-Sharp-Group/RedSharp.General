using System;
using RedSharp.General.Unmanaged;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Interfaces;

namespace RedSharp.General.Unmanaged.Tests.Abstracts
{
    public class UnmanagedMemoryWrapperBaseTest
    {
        /// <summary>
        /// Opens protected methods of <see cref="UnmanagedMemoryWrapperBase"/>.
        /// </summary>
        private class TestWrapper : UnmanagedMemoryWrapperBase
        {
            public TestWrapper(IUnmanagedMemory basic, ulong offset, ulong size, bool makeCopy, bool leaveOpen)
                => Initialize(basic, offset, size, makeCopy, leaveOpen);
        }

        [Test]
        public void NoCopy_LeaveOpen_KeepsBasicAlive()
        {
            using var basic = new UnmanagedBuffer<byte>(64);

            var wrapper = new TestWrapper(basic, 16, 16, makeCopy: false, leaveOpen: true);

            Assert.That(wrapper.UnsafeHandle, Is.EqualTo(basic.UnsafeHandle + 16));

            wrapper.Dispose();

            Assert.That(basic.IsDisposed, Is.False);
        }

        [Test]
        public void NoCopy_NotLeaveOpen_DisposesBasic()
        {
            var basic = new UnmanagedBuffer<byte>(64);

            var wrapper = new TestWrapper(basic, 0, 64, makeCopy: false, leaveOpen: false);

            wrapper.Dispose();

            Assert.That(basic.IsDisposed, Is.True);
        }

        [Test]
        public void Copy_IgnoresLeaveOpen()
        {
            using var basic = new UnmanagedBuffer<byte>(64);

            var wrapper = new TestWrapper(basic, 0, 64, makeCopy: true, leaveOpen: false);

            wrapper.Dispose();

            Assert.That(basic.IsDisposed, Is.False);
        }

        [Test]
        public void NoCopy_IsDisposedFollowsBasic()
        {
            var basic = new UnmanagedBuffer<byte>(64);

            using var wrapper = new TestWrapper(basic, 0, 64, makeCopy: false, leaveOpen: true);

            basic.Dispose();

            Assert.That(wrapper.IsDisposed, Is.True);
        }

        [Test]
        public void OutOfRange_Throws()
        {
            using var basic = new UnmanagedBuffer<byte>(64);

            Assert.Throws<ArgumentOutOfRangeException>(() => new TestWrapper(basic, 60, 8, makeCopy: false, leaveOpen: true));
        }
    }
}
