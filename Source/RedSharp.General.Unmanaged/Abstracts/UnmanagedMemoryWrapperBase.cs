using System;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Interfaces;

namespace RedSharp.General.Unmanaged.Abstracts
{
    /// <summary>
    /// The base for objects that are created from another <see cref="IUnmanagedMemory"/>:
    /// either as a copy of its piece or as a view to it (without copying).
    /// </summary>
    /// <remarks>
    /// Without copying the wrapper has some limitations, see <see cref="Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)"/>.
    /// </remarks>
    public abstract unsafe class UnmanagedMemoryWrapperBase : UnmanagedMemoryBase
    {
        /// <summary>
        /// The basic structure, set only if the wrapper is created without copying.
        /// </summary>
        /// <remarks>
        /// Also keeps the basic structure alive, so its finalizer cannot free the memory used by the wrapper.
        /// </remarks>
        private IUnmanagedMemory _basicStructure;

        /// <summary>
        /// If false, the basic structure is disposed together with the wrapper.
        /// </summary>
        private bool _leaveOpen;

        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <remarks>
        /// If the wrapper is created from other <see cref="IUnmanagedMemory"/> without copying
        /// then <see cref="IsDisposed"/> will be connected to the basic <see cref="IUnmanagedMemory"/>.
        /// </remarks>
        public override bool IsDisposed
        {
            get
            {
                if (_basicStructure == null)
                    return base.IsDisposed;
                else
                    return base.IsDisposed || _basicStructure.IsDisposed;
            }
        }

        /// <summary>
        /// Sets/Copies a piece of memory based on the input native structure with desired offset and size.
        /// </summary>
        /// <remarks>
        /// Without copying (<paramref name="makeCopy"/> is false):
        /// <list type="bullet">
        /// <item>
        /// The wrapper remembers the ABSOLUTE address of the piece (<see cref="IUnmanagedHandle.UnsafeHandle"/> + <paramref name="offset"/>).
        /// If the basic structure reallocates its memory (for example <see cref="UnmanagedList{TItem}"/> grows),
        /// the wrapper keeps pointing to the old, already freed memory. Do not wrap resizable structures without copying.
        /// </item>
        /// <item>
        /// The wrapper is NOT thread safe relative to <see cref="IDisposable.Dispose"/> of the basic structure:
        /// the basic structure can be disposed by another thread right after the <see cref="IsDisposed"/> check
        /// and before the memory is accessed.
        /// </item>
        /// </list>
        /// </remarks>
        /// <param name="basic">The basic structure.</param>
        /// <param name="offset">The offset of the piece in the basic structure, in bytes.</param>
        /// <param name="size">The size of the piece, in bytes.</param>
        /// <param name="makeCopy">If true, the piece is copied to the new memory owned by the wrapper.</param>
        /// <param name="leaveOpen">
        /// Is used only without copying.
        /// <br/>If false, the basic structure is disposed by <see cref="IDisposable.Dispose"/> of the wrapper (but not by its finalizer).
        /// </param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If size is zero or new structure is outside of the basic structure.</exception>
        protected virtual void Initialize(IUnmanagedMemory basic, ulong offset, ulong size, bool makeCopy = true, bool leaveOpen = true)
        {
            ArgumentsGuard.ThrowIfNull(basic, nameof(basic));
            ArgumentsGuard.ThrowIfDisposed(basic, nameof(basic));

            //compares offsets instead of addresses, so nothing can overflow
            if (offset > basic.Size)
                throw new ArgumentOutOfRangeException(nameof(offset));

            if (size > basic.Size - offset)
                throw new ArgumentOutOfRangeException(nameof(size));

            var targetPointer = new IntPtr((byte*)basic.UnsafeHandle.ToPointer() + offset);

            Initialize(targetPointer, size, makeCopy);

            if (!makeCopy)
            {
                _basicStructure = basic;
                _leaveOpen = leaveOpen;
            }
        }

        protected override void InternalDispose(bool manual)
        {
            //the finalizer does not touch the basic structure: it has its own finalizer
            if (manual && !_leaveOpen)
                _basicStructure?.Dispose();

            _basicStructure = null;

            base.InternalDispose(manual);
        }
    }
}
