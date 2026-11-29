using System.Collections.Generic;

namespace RedSharp.General.Collections.Interfaces
{
    /// <summary>
    /// One column or one row of the table.
    /// </summary>
    /// <remarks>
    /// The record is valid while its column or row is in the table.
    /// After removal only <see cref="Name"/>, <see cref="TargetIndex"/> and <see cref="IsRemoved"/> can be used,
    /// other members throw <see cref="System.InvalidOperationException"/>.
    /// </remarks>
    public interface ITableRecord<TName, TKey, TItem> : IReadOnlyList<TItem>
    {
        /// <summary>
        /// The value by the position in the other header (the row for a column, the column for a row).
        /// </summary>
        /// <exception cref="System.ArgumentOutOfRangeException">If the index is out of the other header.</exception>
        new TItem this[int index] { get; set; }


        /// <summary>
        /// Returns the value by the name of the other header (the row for a column, the column for a row).
        /// </summary>
        /// <remarks>
        /// It is a method, not an indexer: with <see cref="int"/> names an indexer would be the same as the indexer by position.
        /// </remarks>
        /// <exception cref="KeyNotFoundException">If the key is not found.</exception>
        TItem Get(TKey key);

        /// <summary>
        /// Sets the value by the name of the other header (the row for a column, the column for a row).
        /// </summary>
        /// <exception cref="KeyNotFoundException">If the key is not found.</exception>
        void Set(TKey key, TItem value);

        /// <summary>
        /// Returns the value by the name of the other header, or false if it is not found.
        /// </summary>
        bool TryGet(TKey key, out TItem value);


        TName Name { get; }

        /// <summary>
        /// The position of the record in its header, -1 after removal.
        /// </summary>
        int TargetIndex { get; }

        /// <summary>
        /// True if the column or the row of the record was removed from the table.
        /// </summary>
        bool IsRemoved { get; }


        bool Contains(TKey key);


        /// <summary>
        /// Returns the position of the key in the other header, or -1 if it is not found.
        /// </summary>
        int IndexOfKey(TKey key);
    }
}
