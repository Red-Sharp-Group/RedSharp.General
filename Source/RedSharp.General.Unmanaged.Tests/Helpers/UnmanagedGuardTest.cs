using System;
using RedSharp.General.Unmanaged;
using RedSharp.General.Unmanaged.Helpers;

namespace RedSharp.General.Unmanaged.Tests.Helpers
{
    public class UnmanagedGuardTest
    {
        private static readonly IntPtr Base = new IntPtr(0x1000);

        [TestCase(0x1000, 64ul)]
        [TestCase(0x1010, 48ul)]
        [TestCase(0x1040, 0ul)]
        public void PointerInRange_DoesNotThrow(long pointer, ulong size)
        {
            Assert.DoesNotThrow(() => UnmanagedGuard.ThrowIfPointerIsOutOfRange(Base, 64, new IntPtr(pointer), size, "pointer"));
        }

        [TestCase(0x0FFF, 1ul)]
        [TestCase(0x1010, 49ul)]
        [TestCase(0x1041, 0ul)]
        public void PointerOutOfRange_Throws(long pointer, ulong size)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => UnmanagedGuard.ThrowIfPointerIsOutOfRange(Base, 64, new IntPtr(pointer), size, "pointer"));
        }

        [Test]
        public void HugeSize_DoesNotWrapAround()
        {
            //0x1000 + size wraps to 0xA, the old check passed it
            var size = ulong.MaxValue - 0x1000 + 1 + 0xA;

            Assert.Throws<ArgumentOutOfRangeException>(() => UnmanagedGuard.ThrowIfPointerIsOutOfRange(Base, 64, Base, size, "pointer"));
        }

        [Test]
        public void Wrapper_LengthOverflowingInt_Throws()
        {
            using var basic = new UnmanagedBuffer<byte>(64);

            //0x2000_0001 * 8 was 8 in int arithmetic, so 536 870 913 items were "placed" into 8 bytes
            Assert.Throws<ArgumentOutOfRangeException>(() => new UnmanagedBuffer<long>(basic, 0, 0x2000_0001, makeCopy: false));
        }

        [Test]
        public void Wrapper_HugeOffset_Throws()
        {
            using var basic = new UnmanagedBuffer<byte>(64);

            Assert.Throws<ArgumentOutOfRangeException>(() => new UnmanagedBuffer<byte>(basic, ulong.MaxValue, 1, makeCopy: false));
        }
    }
}
