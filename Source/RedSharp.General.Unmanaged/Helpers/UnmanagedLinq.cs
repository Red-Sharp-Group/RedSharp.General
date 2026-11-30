using System.Collections.Generic;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged;

namespace System.Linq
{
    public static class UnmanagedLinq
    {
        /// <summary>
        /// Allocates new <see cref="UnmanagedBuffer{TItem}"/> and fill it with input items.
        /// </summary>
        /// <remarks>
        /// The sequence is enumerated once.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the sequence is null.</exception>
        /// <exception cref="ArgumentException">If the sequence is empty: the buffer cannot have zero length.</exception>
        public static UnmanagedBuffer<TItem> ToUnmanagedBuffer<TItem>(this IEnumerable<TItem> items) where TItem : unmanaged
        {
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            //the sequence can be lazy or one-shot, so it is enumerated only once
            var array = items.ToArray();

            ArgumentsGuard.ThrowIfNullOrEmpty(array, nameof(items));

            var result = new UnmanagedBuffer<TItem>(array.Length);

            for (int i = 0; i < array.Length; i++)
                result[i] = array[i];

            return result;
        }

        /// <summary>
        /// Allocates new <see cref="UnmanagedList{TItem}"/> and fill it with input items.
        /// </summary>
        /// <remarks>
        /// The sequence is enumerated once. An empty sequence gives an empty list.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the sequence is null.</exception>
        public static UnmanagedList<TItem> ToUnmanagedList<TItem>(this IEnumerable<TItem> items) where TItem : unmanaged
        {
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            var array = items.ToArray();

            //the list cannot have zero capacity
            var result = new UnmanagedList<TItem>(Math.Max(array.Length, 1));

            //the indexer works only within Count, so items are added
            foreach (var item in array)
                result.Add(item);

            return result;
        }
    }
}
