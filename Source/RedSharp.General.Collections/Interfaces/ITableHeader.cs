using System.Collections.Generic;

namespace RedSharp.General.Collections.Interfaces
{
    /// <summary>
    /// Columns or rows of the table.
    /// </summary>
    public interface ITableHeader<TName, TKey, TItem> : IReadOnlyList<ITableRecord<TName, TKey, TItem>>
    {
        /// <summary>
        /// Returns the record by its name.
        /// </summary>
        /// <remarks>
        /// It is a method, not an indexer: with <see cref="int"/> names an indexer would be the same as the indexer by position.
        /// </remarks>
        /// <exception cref="KeyNotFoundException">If the record is not found.</exception>
        ITableRecord<TName, TKey, TItem> Get(TName name);

        /// <summary>
        /// Returns the record by its name, or false if it is not found.
        /// </summary>
        bool TryGet(TName name, out ITableRecord<TName, TKey, TItem> record);


        /// <summary>
        /// Adds the record to the end, its values are default.
        /// </summary>
        /// <exception cref="System.ArgumentException">If the name already exists.</exception>
        void Add(TName name);

        /// <summary>
        /// Inserts the record to the position, its values are default.
        /// </summary>
        /// <exception cref="System.ArgumentOutOfRangeException">If the index is less than zero or greater than <see cref="IReadOnlyCollection{T}.Count"/>.</exception>
        /// <exception cref="System.ArgumentException">If the name already exists.</exception>
        void Insert(int index, TName name);


        bool Contains(TName name);


        /// <summary>
        /// Returns the position of the record, or -1 if it is not found.
        /// </summary>
        int IndexOf(TName name);


        bool Remove(TName name);

        /// <exception cref="System.ArgumentOutOfRangeException">If the index is out of the header.</exception>
        void RemoveAt(int index);

        /// <summary>
        /// Removes all records, the values of the table are cleared.
        /// </summary>
        void Clear();
    }
}
