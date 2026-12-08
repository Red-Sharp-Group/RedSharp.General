using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RedSharp.General.Abstracts;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Helpers;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged.Abstracts
{
    public abstract unsafe class UnmanagedMemoryBase : DisposableBase, IUnmanagedMemory
    {
        /// <inheritdoc/>
        public ulong Size { get; private set; }

        /// <inheritdoc/>
        public bool IsHandleOwner { get; private set; }

        /// <inheritdoc/>
        public IntPtr UnsafeHandle { get; private set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfInitialized()
        {
            if (UnsafeHandle != IntPtr.Zero)
                throw new Exception(Resource.Exception_IsAlreadyAllocated);
        }

        /// <summary>
        /// Copies <paramref name="size"/> bytes from <paramref name="source"/> to <paramref name="destination"/>.
        /// </summary>
        /// <remarks>
        /// The memory blocks can overlap.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected static void Copy(void* destination, void* source, ulong size)
        {
#if NETCOREAPP
            //memmove, the size is already checked by ThrowIfSizeIsTooBig, so it fits nuint
            NativeMemory.Copy(source, destination, (nuint)size);
#else
            var destinationBytes = (byte*)destination;
            var sourceBytes = (byte*)source;

            //Span length is int, so big blocks are copied by parts
            while (size > 0)
            {
                var block = (int)Math.Min(size, int.MaxValue);

                new Span<byte>(sourceBytes, block).CopyTo(new Span<byte>(destinationBytes, block));

                destinationBytes += block;
                sourceBytes += block;
                size -= (ulong)block;
            }
#endif
        }

        /// <summary>
        /// Fills <paramref name="size"/> bytes with zeros.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected static void Clear(void* pointer, ulong size)
        {
#if NETCOREAPP
            NativeMemory.Clear(pointer, (nuint)size);
#else
            var bytes = (byte*)pointer;

            //Span length is int, so big blocks are cleared by parts
            while (size > 0)
            {
                var block = (int)Math.Min(size, int.MaxValue);

                new Span<byte>(bytes, block).Clear();

                bytes += block;
                size -= (ulong)block;
            }
#endif
        }

        /// <summary>
        /// Allocates a new zeroed piece of memory by given size.
        /// </summary>
        /// <remarks>
        /// <see cref="IsHandleOwner"/> will be true.
        /// </remarks>
        /// <exception cref="Exception">In case when you try to allocate memory twice.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less of equal zero.</exception>
        /// <exception cref="Exception">If <see cref="Allocate(ulong)"/> returns an unexpected value.</exception>
        /// <exception cref="ObjectDisposedException">If object is disposed.</exception>
        protected virtual void Initialize(ulong size)
        {
            ThrowIfDisposed();
            ThrowIfInitialized();

            NumericGuard.ThrowIfLessOrEqualZero(size, nameof(size));
            UnmanagedGuard.ThrowIfSizeIsTooBig(size, nameof(size));

            UnsafeHandle = Allocate(size);

            if (UnsafeHandle == IntPtr.Zero)
                throw new Exception(Resource.Exception_AllocationFailed);

            Size = size;
            IsHandleOwner = true;
        }

        /// <summary>
        /// Copies or Sets memory pointer.
        /// </summary>
        /// <remarks>
        /// This method is quite UNSAFE. Thinks twice before using it.
        /// </remarks>
        /// <exception cref="Exception">In case when you try to set pointer twice.</exception>
        /// <exception cref="ArgumentNullException">If input pointer is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less of equal zero.</exception>
        /// <exception cref="ObjectDisposedException">If object is disposed.</exception>
        /// <exception cref="Exception">If <see cref="Allocate(ulong)"/> returns an unexpected value.</exception>
        protected virtual void Initialize(IntPtr pointer, ulong size, bool makeCopy = true)
        {
            ThrowIfDisposed();
            ThrowIfInitialized();

            UnmanagedGuard.ThrowIfNull(pointer, nameof(pointer));
            NumericGuard.ThrowIfLessOrEqualZero(size, nameof(size));
            UnmanagedGuard.ThrowIfSizeIsTooBig(size, nameof(size));

            if (makeCopy)
            {
                UnsafeHandle = Allocate(size);

                if (UnsafeHandle == IntPtr.Zero)
                    throw new Exception(Resource.Exception_AllocationFailed);

                Copy(UnsafeHandle.ToPointer(), pointer.ToPointer(), size);

                IsHandleOwner = true;
            }
            else
            {
                UnsafeHandle = pointer;
                IsHandleOwner = false;

                GC.SuppressFinalize(this);
            }

            Size = size;
        }

        /// <summary>
        /// Reallocates the piece of memory to the new size, the data is kept.
        /// </summary>
        /// <remarks>
        /// If the memory grows, the new part is filled with zeros.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">If input size is less of equal zero.</exception>
        /// <exception cref="ObjectDisposedException">If object is disposed.</exception>
        /// <exception cref="Exception">If <see cref="Reallocate(IntPtr, ulong)"/> returns an unexpected value.</exception>
        /// <exception cref="InvalidOperationException">If the object is not the owner of the memory.</exception>
        protected virtual void ReInitialize(ulong newSize)
        {
            ThrowIfDisposed();

            if (!IsHandleOwner)
                throw new InvalidOperationException(Resource.Exception_IsNotHandleOwner);

            NumericGuard.ThrowIfLessOrEqualZero(newSize, nameof(newSize));
            UnmanagedGuard.ThrowIfSizeIsTooBig(newSize, nameof(newSize));

            var newHandle = Reallocate(UnsafeHandle, newSize);

            if (newHandle == IntPtr.Zero)
                throw new Exception(Resource.Exception_AllocationFailed);

            //realloc does not clear the new part on any platform
            if (newSize > Size)
                Clear((byte*)newHandle + Size, newSize - Size);

            UnsafeHandle = newHandle;
            Size = newSize;
        }

        /// <summary>
        /// Has to allocate a new zeroed piece of memory for this object.
        /// </summary>
        /// <param name="size">Needed size.</param>
        /// <returns>Pointer to the allocated memory</returns>
        protected virtual IntPtr Allocate(ulong size)
        {
#if NETCOREAPP
            return new IntPtr(NativeMemory.AllocZeroed((nuint)size));
#else
            var pointer = Marshal.AllocHGlobal((IntPtr)size);

            Clear(pointer.ToPointer(), size);

            return pointer;
#endif
        }

        /// <summary>
        /// Reallocating existing piece of memory to desired size.
        /// </summary>
        /// <remarks>
        /// Algorithm guarantees that the pointer is valid. 
        /// </remarks>
        /// <param name="pointer">The pointer to the existing memory, it becomes invalid after the call.</param>
        /// <param name="size">New size.</param>
        /// <returns>Pointer to the allocated memory</returns>
        protected virtual IntPtr Reallocate(IntPtr pointer, ulong size)
        {
#if NETCOREAPP
            return new IntPtr(NativeMemory.Realloc(pointer.ToPointer(), (nuint)size));
#else
            return Marshal.ReAllocHGlobal(pointer, (IntPtr)size);
#endif
        }

        /// <summary>
        /// Frees allocated piece of memory.
        /// </summary>
        /// <remarks>
        /// Algorithm guarantees that the pointer is valid. 
        /// </remarks>
        protected virtual void Free(IntPtr pointer)
        {
#if NETCOREAPP
            NativeMemory.Free(pointer.ToPointer());
#else
            Marshal.FreeHGlobal(pointer);
#endif
        }

        protected override void InternalDispose(bool manual)
        {
            if (IsHandleOwner)
                Free(UnsafeHandle);

            UnsafeHandle = IntPtr.Zero;
            Size = 0;

            base.InternalDispose(manual);
        }
    }
}
