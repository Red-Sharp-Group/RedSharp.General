using System;
using System.Collections;
using System.Collections.Generic;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Interfaces;

namespace RedSharp.General.Unmanaged
{
    /// <summary>
    /// The fixed size array of <typeparamref name="TItem"/> in the unmanaged memory.
    /// </summary>
    /// <remarks>
    /// The enumeration (and <see cref="IReadOnlyList{T}"/>) returns COPIES of items,
    /// use the indexer or <see cref="UnmanagedHelper.ToSpanOfItems{TItem}(UnmanagedBuffer{TItem}, int, int)"/> to change them in place.
    /// <br/>If the buffer is created from other <see cref="IUnmanagedMemory"/> with an offset that is not a multiple of the item size,
    /// items are placed by UNALIGNED addresses, see <see cref="UnmanagedStructureWrapperBase{TStructure}"/>.
    /// </remarks>
    public unsafe class UnmanagedBuffer<TItem> : UnmanagedMemoryWrapperBase, IReadOnlyList<TItem> where TItem : unmanaged
    {
        /// <summary>
        /// Just to have an ability to LINQ this thing.
        /// </summary>
        private class UnmanagedBufferEnumerator : IEnumerator<TItem>
        {
            private UnmanagedBuffer<TItem> _buffer;
            private int _index;

            public UnmanagedBufferEnumerator(UnmanagedBuffer<TItem> owner)
            {
                _buffer = owner;

                Reset();
            }

            public TItem Current => _buffer[_index];

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                _index++;

                return _index < _buffer.Length;
            }

            public void Reset()
            {
                _index = -1;
            }

            public void Dispose()
            {
                Reset();
                _buffer = null;
            }
        }

        /// <summary>
        /// Allocates a zeroed buffer with desired length.
        /// </summary>
        /// <remarks>
        /// This is stupid remark but the LENGTH is not a SIZE.
        /// </remarks>
        /// <param name="length">The number of items.</param>
        /// <exception cref="ArgumentOutOfRangeException">If length is less or equal zero.</exception>
        public UnmanagedBuffer(int length)
        {
            NumericGuard.ThrowIfLessOrEqualZero(length, nameof(length));

            Initialize((ulong)length * (ulong)sizeof(TItem));

            Length = length;
        }

        /// <summary>
        /// Initialize a buffer from the input pointer with desired length.
        /// </summary>
        /// <remarks>
        /// This is stupid remark but the LENGTH is not a SIZE.
        /// <br/> This is a pretty UNSAFE constructor. Think twice before using it.
        /// </remarks>
        /// <param name="pointer">The pointer to the first item.</param>
        /// <param name="length">The number of items.</param>
        /// <param name="makeCopy">If true, the items are copied to the new memory owned by the buffer.</param>
        /// <exception cref="ArgumentNullException">If pointer is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If length is less or equal zero.</exception>
        public UnmanagedBuffer(IntPtr pointer, int length, bool makeCopy = true)
        {
            NumericGuard.ThrowIfLessOrEqualZero(length, nameof(length));

            Initialize(pointer, (ulong)length * (ulong)sizeof(TItem), makeCopy);

            Length = length;
        }

        /// <summary>
        /// Creates a new buffer based on the input native structure with zero offset and input length.
        /// </summary>
        /// <remarks>
        /// This is stupid remark but the LENGTH is not a SIZE.
        /// <br/><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/remarks/node()"/>
        /// </remarks>
        /// <param name="basic"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='basic']/node()"/></param>
        /// <param name="length">The number of items.</param>
        /// <param name="makeCopy"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='makeCopy']/node()"/></param>
        /// <param name="leaveOpen"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='leaveOpen']/node()"/></param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If length is less or equal zero or a new buffer is bigger than the basic structure.</exception>
        public UnmanagedBuffer(IUnmanagedMemory basic, int length, bool makeCopy = true, bool leaveOpen = true)
            : this(basic, 0, length, makeCopy, leaveOpen)
        { }

        /// <summary>
        /// Creates a new buffer based on the input native structure with desired offset and input length.
        /// </summary>
        /// <remarks>
        /// This is stupid remark but the LENGTH is not a SIZE: <paramref name="length"/> is the number of items,
        /// while <paramref name="offset"/> is in bytes.
        /// <br/><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/remarks/node()"/>
        /// </remarks>
        /// <param name="basic"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='basic']/node()"/></param>
        /// <param name="offset"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='offset']/node()"/></param>
        /// <param name="length">The number of items.</param>
        /// <param name="makeCopy"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='makeCopy']/node()"/></param>
        /// <param name="leaveOpen"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='leaveOpen']/node()"/></param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If length is less or equal zero or a new buffer is outside of the basic structure.</exception>
        public UnmanagedBuffer(IUnmanagedMemory basic, ulong offset, int length, bool makeCopy = true, bool leaveOpen = true)
        {
            NumericGuard.ThrowIfLessOrEqualZero(length, nameof(length));

            Initialize(basic, offset, (ulong)length * (ulong)sizeof(TItem), makeCopy, leaveOpen);

            Length = length;
        }

        /// <summary>
        /// Gets item by index.
        /// </summary>
        /// <remarks>
        /// Still have no idea how it works, but it works.
        /// <br/>The ref points directly to the unmanaged memory and becomes INVALID after <see cref="IDisposable.Dispose"/>:
        /// the disposed check happens only when the ref is taken, so do not keep it longer than needed.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the index is outside of the buffer.</exception>
        public ref TItem this[int index]
        {
            get
            {
                ThrowIfDisposed();

                if (index < 0 || index >= Length)
                    throw new ArgumentOutOfRangeException(nameof(index));

                return ref *(((TItem*)UnsafeHandle.ToPointer()) + index);
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Returns a COPY of the item.
        /// </remarks>
        TItem IReadOnlyList<TItem>.this[int index] => this[index];

        /// <summary>
        /// Returns number of elements stored in buffer.
        /// </summary>
        /// <remarks>
        /// Do not confuse with size.
        /// </remarks>
        public int Length { get; private set; }

        /// <inheritdoc/>
        /// <remarks>
        /// The same as <see cref="Length"/>.
        /// </remarks>
        int IReadOnlyCollection<TItem>.Count => Length;

        /// <inheritdoc/>
        /// <remarks>
        /// The enumerator returns COPIES of items.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        public IEnumerator<TItem> GetEnumerator()
        {
            ThrowIfDisposed();

            return new UnmanagedBufferEnumerator(this);
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        protected override void InternalDispose(bool manual)
        {
            Length = 0;

            base.InternalDispose(manual);
        }
    }
}
