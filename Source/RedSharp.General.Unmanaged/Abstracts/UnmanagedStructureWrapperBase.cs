using System;
using System.Runtime.CompilerServices;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged.Abstracts
{
    /// <summary>
    /// The base for objects that place the <typeparamref name="TStructure"/> in the unmanaged memory.
    /// </summary>
    /// <remarks>
    /// The size of the memory is always equal or more than the size of the structure.
    /// <br/>If the wrapper is created from other <see cref="IUnmanagedMemory"/> with an offset,
    /// the structure can be placed by an UNALIGNED address. Simple reads and writes of its fields still work
    /// (a bit slower), but atomic operations (<see cref="System.Threading.Interlocked"/>) can fail on ARM64
    /// and become very slow on x64 (split lock). For such operations the offset has to be a multiple of the field size.
    /// </remarks>
    public abstract unsafe class UnmanagedStructureWrapperBase<TStructure> : UnmanagedMemoryWrapperBase where TStructure : unmanaged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfSizeIsLessThanStructure(ulong value, string name)
        {
            if (value < (ulong)sizeof(TStructure))
                throw new ArgumentOutOfRangeException(name, Resource.Exception_SizesAreNotCorrect);
        }

        /// <summary>
        /// Returns ref to the structure internally without any checks.
        /// </summary>
        /// <remarks>
        /// The ref points directly to the unmanaged memory, so it becomes INVALID
        /// after <see cref="IDisposable.Dispose"/> or <see cref="UnmanagedMemoryBase.ReInitialize(ulong)"/>
        /// (realloc can move the memory). Do not keep it longer than needed.
        /// </remarks>
        protected ref TStructure InternalValue
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref *(TStructure*)UnsafeHandle.ToPointer();
        }

        /// <summary>
        /// Allocates a zeroed piece of memory just in size of the structure.
        /// </summary>
        protected virtual void Initialize()
        {
            Initialize((ulong)sizeof(TStructure));
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less than structure size.</exception>
        protected override void Initialize(ulong size)
        {
            ThrowIfSizeIsLessThanStructure(size, nameof(size));

            base.Initialize(size);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less than structure size.</exception>
        protected override void Initialize(IntPtr pointer, ulong size, bool makeCopy = true)
        {
            ThrowIfSizeIsLessThanStructure(size, nameof(size));

            base.Initialize(pointer, size, makeCopy);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less than structure size.</exception>
        protected override void Initialize(IUnmanagedMemory basic, ulong offset, ulong size, bool makeCopy = true, bool leaveOpen = true)
        {
            ThrowIfSizeIsLessThanStructure(size, nameof(size));

            base.Initialize(basic, offset, size, makeCopy, leaveOpen);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less than structure size.</exception>
        protected override void ReInitialize(ulong newSize)
        {
            ThrowIfSizeIsLessThanStructure(newSize, nameof(newSize));

            base.ReInitialize(newSize);
        }
    }
}
