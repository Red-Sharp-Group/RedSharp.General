using System;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Interfaces;

namespace RedSharp.General.Unmanaged
{
    public unsafe static class UnmanagedHelper
    {
        /// <summary>
        /// Creates a new span from the native structure.
        /// </summary>
        /// <remarks>
        /// Be carefully, the result span is not owning the pointer
        /// and becomes INVALID after <see cref="IDisposable.Dispose"/> of the structure.
        /// </remarks>
        /// <param name="item">The native structure.</param>
        /// <param name="offset">The offset in bytes.</param>
        /// <param name="size">
        /// The size of the span in bytes.
        /// <br/>-1 means "up to the end of the structure", but not more than <see cref="int.MaxValue"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the span is outside of the structure.</exception>
        public static Span<byte> ToSpanOfBytes(this IUnmanagedMemory item, ulong offset = 0, int size = -1)
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));
            ArgumentsGuard.ThrowIfDisposed(item, nameof(item));
            NumericGuard.ThrowIfLess(size, -1, nameof(size));

            //compares offsets instead of addresses, so nothing can overflow
            if (offset > item.Size)
                throw new ArgumentOutOfRangeException(nameof(offset));

            var remaining = item.Size - offset;

            if (size == -1)
                size = (int)Math.Min(int.MaxValue, remaining);
            else if ((ulong)size > remaining)
                throw new ArgumentOutOfRangeException(nameof(size));

            var truePosition = (byte*)item.UnsafeHandle.ToPointer() + offset;

            return new Span<byte>(truePosition, size);
        }

        /// <summary>
        /// Creates a new span from the native buffer.
        /// </summary>
        /// <remarks>
        /// Items of span will be the same as is in <see cref="UnmanagedBuffer{TItem}"/>
        /// <br/>Be carefully, the result span is not owning the pointer
        /// and becomes INVALID after <see cref="IDisposable.Dispose"/> of the buffer.
        /// </remarks>
        /// <param name="item">The native buffer.</param>
        /// <param name="offset">The index of the first item.</param>
        /// <param name="size">
        /// The number of items.
        /// <br/>-1 means "up to the end of the buffer".
        /// </param>
        /// <exception cref="ArgumentNullException"/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the span is outside of the buffer.</exception>
        public static Span<TItem> ToSpanOfItems<TItem>(this UnmanagedBuffer<TItem> item, int offset = 0, int size = -1) where TItem : unmanaged
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));
            ArgumentsGuard.ThrowIfDisposed(item, nameof(item));
            NumericGuard.ThrowIfLessZero(offset, nameof(offset));
            NumericGuard.ThrowIfLess(size, -1, nameof(size));

            //compares counts instead of sums, so nothing can overflow
            if (offset > item.Length)
                throw new ArgumentOutOfRangeException(nameof(offset));

            var remaining = item.Length - offset;

            if (size == -1)
                size = remaining;
            else if (size > remaining)
                throw new ArgumentOutOfRangeException(nameof(size));

            var truePosition = (TItem*)item.UnsafeHandle.ToPointer() + offset;

            return new Span<TItem>(truePosition, size);
        }

        /// <summary>
        /// Creates a new span from the native list.
        /// </summary>
        /// <remarks>
        /// The span covers only <see cref="UnmanagedList{TItem}.Count"/> items, not the capacity.
        /// <br/>Be carefully, the result span is not owning the pointer and becomes INVALID
        /// after <see cref="IDisposable.Dispose"/> of the list or when the list grows (the memory can be moved).
        /// </remarks>
        /// <param name="item">The native list.</param>
        /// <param name="offset">The index of the first item.</param>
        /// <param name="size">
        /// The number of items.
        /// <br/>-1 means "up to the end of the list".
        /// </param>
        /// <exception cref="ArgumentNullException"/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the span is outside of the list.</exception>
        public static Span<TItem> ToSpanOfItems<TItem>(this UnmanagedList<TItem> item, int offset = 0, int size = -1) where TItem : unmanaged
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));
            ArgumentsGuard.ThrowIfDisposed(item, nameof(item));
            NumericGuard.ThrowIfLessZero(offset, nameof(offset));
            NumericGuard.ThrowIfLess(size, -1, nameof(size));

            //compares counts instead of sums, so nothing can overflow
            if (offset > item.Count)
                throw new ArgumentOutOfRangeException(nameof(offset));

            var remaining = item.Count - offset;

            if (size == -1)
                size = remaining;
            else if (size > remaining)
                throw new ArgumentOutOfRangeException(nameof(size));

            var truePosition = (TItem*)item.UnsafeHandle.ToPointer() + offset;

            return new Span<TItem>(truePosition, size);
        }
    }
}
