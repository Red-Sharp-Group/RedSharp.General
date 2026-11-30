using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged
{
    /// <summary>
    /// The resizable list of <typeparamref name="TItem"/> in the unmanaged memory.
    /// </summary>
    /// <remarks>
    /// The capacity is always a power of two and is doubled when the list is full.
    /// <br/>Growing reallocates the memory, so the memory can be MOVED: pointers, spans
    /// and wrappers created without copying become INVALID after <see cref="Add"/> or <see cref="Insert"/>.
    /// <br/><see cref="IUnmanagedMemory.Size"/> is the capacity in bytes, not <see cref="Count"/>:
    /// wrappers over the list (for example, <see cref="UnmanagedStreamWrapper"/>) also see the unused tail.
    /// </remarks>
    public unsafe class UnmanagedList<TItem> : UnmanagedMemoryBase, IList<TItem> where TItem : unmanaged
    {
        /// <summary>
        /// Just to have an ability to LINQ this thing.
        /// </summary>
        private class UnmanagedListEnumerator : IEnumerator<TItem>
        {
            private UnmanagedList<TItem> _buffer;
            private int _index;
            private int _version;

            public UnmanagedListEnumerator(UnmanagedList<TItem> owner)
            {
                _buffer = owner;
                _version = owner._version;

                Reset();
            }

            public TItem Current => _buffer[_index];

            object IEnumerator.Current => Current;

            /// <exception cref="InvalidOperationException">If the list was modified during enumeration.</exception>
            public bool MoveNext()
            {
                if (_version != _buffer._version)
                    throw new InvalidOperationException(Resource.Exception_CollectionWasModified);

                _index++;

                return _index < _buffer.Count;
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

        private int _bufferLength;

        /// <summary>
        /// Is incremented on each modification, so the enumerator can detect it.
        /// </summary>
        private int _version;

        /// <summary>
        /// Creates an empty list.
        /// </summary>
        /// <param name="capacity">
        /// The initial number of items the list can contain without growing,
        /// it is rounded up to the nearest power of two.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">If the capacity is less or equal zero.</exception>
        /// <exception cref="OverflowException">If the rounded capacity is bigger than <see cref="int.MaxValue"/>.</exception>
        public UnmanagedList(int capacity = 1)
        {
            NumericGuard.ThrowIfLessOrEqualZero(capacity, nameof(capacity));

            _bufferLength = NearestPowerOfTwo(capacity);

            Initialize((ulong)_bufferLength * (ulong)sizeof(TItem));
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public TItem this[int index]
        {
            get
            {
                ThrowIfDisposed();

                if (index < 0 || index >= Count)
                    throw new ArgumentOutOfRangeException(nameof(index));

                return GetAt(index);
            }
            set
            {
                ThrowIfDisposed();

                if (index < 0 || index >= Count)
                    throw new ArgumentOutOfRangeException(nameof(index));

                SetAt(index, value);

                _version++;
            }
        }

        /// <inheritdoc/>
        public int Count { get; private set; }

        /// <summary>
        /// The number of items the list can contain without growing.
        /// </summary>
        public int Capacity => _bufferLength;

        /// <inheritdoc/>
        /// <remarks>
        /// Always false.
        /// </remarks>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="OverflowException">If the list cannot grow anymore.</exception>
        public void Add(TItem item)
        {
            ThrowIfDisposed();

            TryIncreaseBufferCapacity();

            SetAt(Count, item);

            Count++;
            _version++;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// <paramref name="index"/> equal to <see cref="Count"/> appends the item to the end.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the index is less than zero or greater than <see cref="Count"/>.</exception>
        /// <exception cref="OverflowException">If the list cannot grow anymore.</exception>
        public void Insert(int index, TItem item)
        {
            ThrowIfDisposed();

            if (index < 0 || index > Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            TryIncreaseBufferCapacity();

            //memmove of the tail [index, Count) one item right, Span.CopyTo handles overlapping
            var span = new Span<TItem>(UnsafeHandle.ToPointer(), Count + 1);

            span.Slice(index, Count - index).CopyTo(span.Slice(index + 1));
            span[index] = item;

            Count++;
            _version++;
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public bool Contains(TItem item)
        {
            return IndexOf(item) != -1;
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public int IndexOf(TItem item)
        {
            ThrowIfDisposed();

            //no boxing for IEquatable<TItem> types, the JIT calls TItem.Equals(TItem) directly
            var comparer = EqualityComparer<TItem>.Default;

            for (int i = 0; i < Count; i++)
                if (comparer.Equals(GetAt(i), item))
                    return i;

            return -1;
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the index is outside of the list.</exception>
        public void RemoveAt(int index)
        {
            ThrowIfDisposed();

            if (index < 0 || index >= Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            //memmove of the tail (index, Count) one item left, Span.CopyTo handles overlapping
            var span = new Span<TItem>(UnsafeHandle.ToPointer(), Count);

            span.Slice(index + 1).CopyTo(span.Slice(index));

            //the freed slot is cleared, so the unused tail always contains zeros
            span[Count - 1] = default;

            Count--;

            _version++;
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public bool Remove(TItem item)
        {
            var index = IndexOf(item);

            if (index == -1)
                return false;

            RemoveAt(index);

            return true;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The capacity is not changed.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        public void Clear()
        {
            ThrowIfDisposed();

            new Span<TItem>(UnsafeHandle.ToPointer(), Count).Clear();

            Count = 0;
            _version++;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The enumerator returns COPIES of items
        /// and throws <see cref="InvalidOperationException"/> if the list is modified during enumeration.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        public IEnumerator<TItem> GetEnumerator()
        {
            ThrowIfDisposed();

            return new UnmanagedListEnumerator(this);
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentNullException">If the array is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the index is less than zero or greater than the array length.</exception>
        /// <exception cref="ArgumentException">If the items do not fit the array.</exception>
        public void CopyTo(TItem[] array, int arrayIndex)
        {
            ThrowIfDisposed();
            ArgumentsGuard.ThrowIfNull(array, nameof(array));
            NumericGuard.ThrowIfLessZero(arrayIndex, nameof(arrayIndex));
            NumericGuard.ThrowIfGreater(arrayIndex, array.Length, nameof(arrayIndex));

            //compares counts instead of sums, so nothing can overflow
            if (Count > array.Length - arrayIndex)
                throw new ArgumentException(Resource.Exception_ArrayIsTooSmall, nameof(array));

            var fromSpan = new Span<TItem>(UnsafeHandle.ToPointer(), Count);
            var destinationSpan = new Span<TItem>(array, arrayIndex, Count);

            fromSpan.CopyTo(destinationSpan);
        }

        /// <summary>
        /// Ensures that the buffer is too small to contain new elements
        /// and increases its size, new size equals previous size times two.
        /// </summary>
        /// <returns>Returns true if buffer was increased.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool TryIncreaseBufferCapacity()
        {
            if (Count >= _bufferLength)
            {
                //OverflowException is better than a buffer smaller than expected
                var newLength = checked(_bufferLength * 2);

                ReInitialize((ulong)newLength * (ulong)sizeof(TItem));

                //is changed only after the successful reallocation
                _bufferLength = newLength;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Simple wrapper on non-easy readable operations.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private TItem GetAt(int index)
        {
            return *(((TItem*)UnsafeHandle.ToPointer()) + index);
        }

        /// <summary>
        /// Simple wrapper on non-easy readable operations.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void SetAt(int index, TItem value)
        {
            *(((TItem*)UnsafeHandle.ToPointer()) + index) = value;
        }

        /// <summary>
        /// Returns the smallest power of two that is greater or equal to <paramref name="size"/>.
        /// </summary>
        /// <exception cref="OverflowException">If the result is bigger than <see cref="int.MaxValue"/>.</exception>
        private static int NearestPowerOfTwo(int size)
        {
            var result = 1;

            while (result < size)
                result = checked(result * 2);

            return result;
        }

        protected override void InternalDispose(bool manual)
        {
            Count = 0;
            _bufferLength = 0;

            base.InternalDispose(manual);
        }
    }
}
