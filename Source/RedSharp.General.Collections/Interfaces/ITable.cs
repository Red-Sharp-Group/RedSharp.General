using System.Collections.Generic;

namespace RedSharp.General.Collections.Interfaces
{
    /// <summary>
    /// Two-dimensional table with named columns and rows.
    /// </summary>
    public interface ITable<TColumn, TRow, TItem> : IReadOnlyCollection<TItem>
    {
        /// <summary>
        /// The value by positions of the column and the row, use <see cref="ITableHeader{TName, TKey, TItem}.IndexOf"/> to get them.
        /// </summary>
        /// <exception cref="System.ArgumentOutOfRangeException">If the column or the row index is out of the table.</exception>
        TItem this[int column, int row] { get; set; }


        /// <summary>
        /// Returns the value by names of the column and the row.
        /// </summary>
        /// <remarks>
        /// It is a method, not an indexer: with <see cref="int"/> names an indexer would be the same as the indexer by positions.
        /// </remarks>
        /// <exception cref="KeyNotFoundException">If the column or the row is not found.</exception>
        TItem Get(TColumn column, TRow row);

        /// <summary>
        /// Sets the value by names of the column and the row.
        /// </summary>
        /// <exception cref="KeyNotFoundException">If the column or the row is not found.</exception>
        void Set(TColumn column, TRow row, TItem value);

        /// <summary>
        /// Returns the value by names of the column and the row, or false if one of them is not found.
        /// </summary>
        bool TryGet(TColumn column, TRow row, out TItem value);


        ITableHeader<TColumn, TRow, TItem> Columns { get; }

        ITableHeader<TRow, TColumn, TItem> Rows { get; }
    }
}
