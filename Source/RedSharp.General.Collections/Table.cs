using System;
using System.Collections;
using System.Collections.Generic;
using RedSharp.General.Collections.Interfaces;
using RedSharp.General.Collections.Properties;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Two-dimensional table with named columns and rows.
    /// </summary>
    /// <remarks>
    /// The data is stored as one array [column, row] with a reserve, both dimensions grow twice when full.
    /// <br/>The enumeration goes by columns: [0, 0], [0, 1], ..., [1, 0], [1, 1], ...
    /// <br/>A record (<see cref="ITableRecord{TName, TKey, TItem}"/>) stays valid while its column or row is in the table,
    /// after removal or <see cref="ITableHeader{TName, TKey, TItem}.Clear"/> any access to its data throws <see cref="InvalidOperationException"/>.
    /// <br/>Any change of columns or rows breaks active enumerations, setting of a cell value does not.
    /// <br/>The table is not thread safe.
    /// </remarks>
    public class Table<TColumn, TRow, TItem> : ITable<TColumn, TRow, TItem>
    {
        /// <summary>
        /// Enumerates all cells by columns.
        /// </summary>
        private class CellsEnumerator : IEnumerator<TItem>
        {
            private readonly Table<TColumn, TRow, TItem> _owner;
            private readonly TItem[,] _data;
            private readonly int _height;
            private readonly int _count;
            private readonly int _version;

            private int _index;

            public CellsEnumerator(Table<TColumn, TRow, TItem> owner)
            {
                _owner = owner;
                _data = owner._data;
                _height = owner._rowsMap.Count;
                _count = owner.Count;
                _version = owner._version;

                _index = -1;
            }

            public TItem Current => _data[_index / _height, _index % _height];

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                _owner.ThrowIfVersionChanged(_version);

                if (_index < _count)
                    _index++;

                return _index < _count;
            }

            public void Reset()
            {
                _owner.ThrowIfVersionChanged(_version);

                _index = -1;
            }

            public void Dispose()
            { }
        }

        /// <summary>
        /// Enumerates values of one column or one row.
        /// </summary>
        private class RecordEnumerator : IEnumerator<TItem>
        {
            private readonly Table<TColumn, TRow, TItem> _owner;
            private readonly TItem[,] _data;
            private readonly int _target;
            private readonly bool _isColumn;
            private readonly int _count;
            private readonly int _version;

            private int _index;

            public RecordEnumerator(Table<TColumn, TRow, TItem> owner, int target, bool isColumn)
            {
                _owner = owner;
                _data = owner._data;
                _target = target;
                _isColumn = isColumn;
                _count = isColumn ? owner._rowsMap.Count : owner._columnsMap.Count;
                _version = owner._version;

                _index = -1;
            }

            public TItem Current => _isColumn ? _data[_target, _index] : _data[_index, _target];

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                _owner.ThrowIfVersionChanged(_version);

                if (_index < _count)
                    _index++;

                return _index < _count;
            }

            public void Reset()
            {
                _owner.ThrowIfVersionChanged(_version);

                _index = -1;
            }

            public void Dispose()
            { }
        }

        /// <summary>
        /// Enumerates records of the columns or the rows.
        /// </summary>
        private class HeaderEnumerator<TRecord> : IEnumerator<TRecord>
        {
            private readonly Table<TColumn, TRow, TItem> _owner;
            private readonly TRecord[] _records;
            private readonly int _count;
            private readonly int _version;

            private int _index;

            public HeaderEnumerator(Table<TColumn, TRow, TItem> owner, TRecord[] records, int count)
            {
                _owner = owner;
                _records = records;
                _count = count;
                _version = owner._version;

                _index = -1;
            }

            public TRecord Current => _records[_index];

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                _owner.ThrowIfVersionChanged(_version);

                if (_index < _count)
                    _index++;

                return _index < _count;
            }

            public void Reset()
            {
                _owner.ThrowIfVersionChanged(_version);

                _index = -1;
            }

            public void Dispose()
            { }
        }

        private class ColumnsHeader : ITableHeader<TColumn, TRow, TItem>
        {
            private readonly Table<TColumn, TRow, TItem> _owner;

            public ColumnsHeader(Table<TColumn, TRow, TItem> owner)
            {
                _owner = owner;
            }

            public ITableRecord<TColumn, TRow, TItem> this[int index]
            {
                get
                {
                    _owner.ThrowIfColumnIsOutOfRange(index, nameof(index));

                    return _owner._columnRecords[index];
                }
            }

            public int Count => _owner._columnsMap.Count;

            public ITableRecord<TColumn, TRow, TItem> Get(TColumn name)
            {
                if (!_owner._columnsMap.TryGetValue(name, out int index))
                    throw new KeyNotFoundException();

                return _owner._columnRecords[index];
            }

            public bool TryGet(TColumn name, out ITableRecord<TColumn, TRow, TItem> record)
            {
                if (_owner._columnsMap.TryGetValue(name, out int index))
                {
                    record = _owner._columnRecords[index];

                    return true;
                }

                record = null;

                return false;
            }

            public void Add(TColumn name) => _owner.InsertColumn(_owner._columnsMap.Count, name);

            public void Insert(int index, TColumn name) => _owner.InsertColumn(index, name);

            public bool Contains(TColumn name) => _owner._columnsMap.ContainsKey(name);

            public int IndexOf(TColumn name)
            {
                if (!_owner._columnsMap.TryGetValue(name, out int index))
                    index = -1;

                return index;
            }

            public bool Remove(TColumn name)
            {
                if (!_owner._columnsMap.TryGetValue(name, out int index))
                    return false;

                _owner.RemoveColumnAt(index);

                return true;
            }

            public void RemoveAt(int index) => _owner.RemoveColumnAt(index);

            public void Clear() => _owner.ClearColumns();

            public IEnumerator<ITableRecord<TColumn, TRow, TItem>> GetEnumerator()
            {
                return new HeaderEnumerator<ITableRecord<TColumn, TRow, TItem>>(_owner, _owner._columnRecords, _owner._columnsMap.Count);
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private class RowsHeader : ITableHeader<TRow, TColumn, TItem>
        {
            private readonly Table<TColumn, TRow, TItem> _owner;

            public RowsHeader(Table<TColumn, TRow, TItem> owner)
            {
                _owner = owner;
            }

            public ITableRecord<TRow, TColumn, TItem> this[int index]
            {
                get
                {
                    _owner.ThrowIfRowIsOutOfRange(index, nameof(index));

                    return _owner._rowRecords[index];
                }
            }

            public int Count => _owner._rowsMap.Count;

            public ITableRecord<TRow, TColumn, TItem> Get(TRow name)
            {
                if (!_owner._rowsMap.TryGetValue(name, out int index))
                    throw new KeyNotFoundException();

                return _owner._rowRecords[index];
            }

            public bool TryGet(TRow name, out ITableRecord<TRow, TColumn, TItem> record)
            {
                if (_owner._rowsMap.TryGetValue(name, out int index))
                {
                    record = _owner._rowRecords[index];

                    return true;
                }

                record = null;

                return false;
            }

            public void Add(TRow name) => _owner.InsertRow(_owner._rowsMap.Count, name);

            public void Insert(int index, TRow name) => _owner.InsertRow(index, name);

            public bool Contains(TRow name) => _owner._rowsMap.ContainsKey(name);

            public int IndexOf(TRow name)
            {
                if (!_owner._rowsMap.TryGetValue(name, out int index))
                    index = -1;

                return index;
            }

            public bool Remove(TRow name)
            {
                if (!_owner._rowsMap.TryGetValue(name, out int index))
                    return false;

                _owner.RemoveRowAt(index);

                return true;
            }

            public void RemoveAt(int index) => _owner.RemoveRowAt(index);

            public void Clear() => _owner.ClearRows();

            public IEnumerator<ITableRecord<TRow, TColumn, TItem>> GetEnumerator()
            {
                return new HeaderEnumerator<ITableRecord<TRow, TColumn, TItem>>(_owner, _owner._rowRecords, _owner._rowsMap.Count);
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private class ColumnRecord : ITableRecord<TColumn, TRow, TItem>
        {
            private readonly TColumn _name;

            /// <summary>
            /// Null after the column is removed.
            /// </summary>
            private Table<TColumn, TRow, TItem> _owner;

            public ColumnRecord(Table<TColumn, TRow, TItem> owner, TColumn name, int targetIndex)
            {
                _owner = owner;
                _name = name;

                TargetIndex = targetIndex;
            }

            public TItem this[int index]
            {
                get
                {
                    var owner = Owner;

                    owner.ThrowIfRowIsOutOfRange(index, nameof(index));

                    return owner._data[TargetIndex, index];
                }
                set
                {
                    var owner = Owner;

                    owner.ThrowIfRowIsOutOfRange(index, nameof(index));

                    owner._data[TargetIndex, index] = value;
                }
            }

            TItem IReadOnlyList<TItem>.this[int index] => this[index];

            public TColumn Name => _name;

            public int TargetIndex { get; set; }

            public bool IsRemoved => _owner == null;

            public int Count => Owner._rowsMap.Count;

            public TItem Get(TRow key)
            {
                var owner = Owner;

                if (!owner._rowsMap.TryGetValue(key, out int index))
                    throw new KeyNotFoundException();

                return owner._data[TargetIndex, index];
            }

            public void Set(TRow key, TItem value)
            {
                var owner = Owner;

                if (!owner._rowsMap.TryGetValue(key, out int index))
                    throw new KeyNotFoundException();

                owner._data[TargetIndex, index] = value;
            }

            public bool TryGet(TRow key, out TItem value)
            {
                var owner = Owner;

                if (owner._rowsMap.TryGetValue(key, out int index))
                {
                    value = owner._data[TargetIndex, index];

                    return true;
                }

                value = default;

                return false;
            }

            public bool Contains(TRow key) => Owner._rowsMap.ContainsKey(key);

            public int IndexOfKey(TRow key)
            {
                if (!Owner._rowsMap.TryGetValue(key, out int index))
                    index = -1;

                return index;
            }

            public IEnumerator<TItem> GetEnumerator() => new RecordEnumerator(Owner, TargetIndex, true);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            /// <summary>
            /// Unbinds the record from the table, called when the column is removed.
            /// </summary>
            public void Detach()
            {
                _owner = null;

                TargetIndex = -1;
            }

            private Table<TColumn, TRow, TItem> Owner
            {
                get
                {
                    var owner = _owner;

                    if (owner == null)
                        throw new InvalidOperationException(Resource.Exception_TableRecordIsRemoved);

                    return owner;
                }
            }
        }

        private class RowRecord : ITableRecord<TRow, TColumn, TItem>
        {
            private readonly TRow _name;

            /// <summary>
            /// Null after the row is removed.
            /// </summary>
            private Table<TColumn, TRow, TItem> _owner;

            public RowRecord(Table<TColumn, TRow, TItem> owner, TRow name, int targetIndex)
            {
                _owner = owner;
                _name = name;

                TargetIndex = targetIndex;
            }

            public TItem this[int index]
            {
                get
                {
                    var owner = Owner;

                    owner.ThrowIfColumnIsOutOfRange(index, nameof(index));

                    return owner._data[index, TargetIndex];
                }
                set
                {
                    var owner = Owner;

                    owner.ThrowIfColumnIsOutOfRange(index, nameof(index));

                    owner._data[index, TargetIndex] = value;
                }
            }

            TItem IReadOnlyList<TItem>.this[int index] => this[index];

            public TRow Name => _name;

            public int TargetIndex { get; set; }

            public bool IsRemoved => _owner == null;

            public int Count => Owner._columnsMap.Count;

            public TItem Get(TColumn key)
            {
                var owner = Owner;

                if (!owner._columnsMap.TryGetValue(key, out int index))
                    throw new KeyNotFoundException();

                return owner._data[index, TargetIndex];
            }

            public void Set(TColumn key, TItem value)
            {
                var owner = Owner;

                if (!owner._columnsMap.TryGetValue(key, out int index))
                    throw new KeyNotFoundException();

                owner._data[index, TargetIndex] = value;
            }

            public bool TryGet(TColumn key, out TItem value)
            {
                var owner = Owner;

                if (owner._columnsMap.TryGetValue(key, out int index))
                {
                    value = owner._data[index, TargetIndex];

                    return true;
                }

                value = default;

                return false;
            }

            public bool Contains(TColumn key) => Owner._columnsMap.ContainsKey(key);

            public int IndexOfKey(TColumn key)
            {
                if (!Owner._columnsMap.TryGetValue(key, out int index))
                    index = -1;

                return index;
            }

            public IEnumerator<TItem> GetEnumerator() => new RecordEnumerator(Owner, TargetIndex, false);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            /// <summary>
            /// Unbinds the record from the table, called when the row is removed.
            /// </summary>
            public void Detach()
            {
                _owner = null;

                TargetIndex = -1;
            }

            private Table<TColumn, TRow, TItem> Owner
            {
                get
                {
                    var owner = _owner;

                    if (owner == null)
                        throw new InvalidOperationException(Resource.Exception_TableRecordIsRemoved);

                    return owner;
                }
            }
        }

        private static readonly TItem[,] _emptyData = new TItem[0, 0];

        private readonly HybridDictionary<TColumn, int> _columnsMap;
        private readonly HybridDictionary<TRow, int> _rowsMap;

        private int _columnsCapacity;
        private int _rowsCapacity;

        private ColumnRecord[] _columnRecords;
        private RowRecord[] _rowRecords;

        /// <summary>
        /// [column, row], cells outside of the current counts are always default.
        /// </summary>
        private TItem[,] _data;

        /// <summary>
        /// Changes on any change of columns or rows, not on setting of a cell value.
        /// </summary>
        private int _version;

        /// <param name="columnComparer">The comparer of column names, if null the default one is used.</param>
        /// <param name="rowComparer">The comparer of row names, if null the default one is used.</param>
        public Table(IEqualityComparer<TColumn> columnComparer = null, IEqualityComparer<TRow> rowComparer = null)
        {
            _columnsMap = new HybridDictionary<TColumn, int>(columnComparer);
            _rowsMap = new HybridDictionary<TRow, int>(rowComparer);

            _columnsCapacity = 0;
            _rowsCapacity = 0;

            _columnRecords = Array.Empty<ColumnRecord>();
            _rowRecords = Array.Empty<RowRecord>();

            _data = _emptyData;

            Columns = new ColumnsHeader(this);
            Rows = new RowsHeader(this);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentOutOfRangeException">If the column or the row index is out of the table.</exception>
        public TItem this[int column, int row]
        {
            get
            {
                ThrowIfColumnIsOutOfRange(column, nameof(column));
                ThrowIfRowIsOutOfRange(row, nameof(row));

                return _data[column, row];
            }
            set
            {
                ThrowIfColumnIsOutOfRange(column, nameof(column));
                ThrowIfRowIsOutOfRange(row, nameof(row));

                _data[column, row] = value;
            }
        }

        /// <inheritdoc/>
        public ITableHeader<TColumn, TRow, TItem> Columns { get; }

        /// <inheritdoc/>
        public ITableHeader<TRow, TColumn, TItem> Rows { get; }

        /// <summary>
        /// The number of cells: columns * rows.
        /// </summary>
        public int Count => _columnsMap.Count * _rowsMap.Count;

        /// <inheritdoc/>
        public TItem Get(TColumn column, TRow row)
        {
            if (!_columnsMap.TryGetValue(column, out int columnIndex))
                throw new KeyNotFoundException();

            if (!_rowsMap.TryGetValue(row, out int rowIndex))
                throw new KeyNotFoundException();

            return _data[columnIndex, rowIndex];
        }

        /// <inheritdoc/>
        public void Set(TColumn column, TRow row, TItem value)
        {
            if (!_columnsMap.TryGetValue(column, out int columnIndex))
                throw new KeyNotFoundException();

            if (!_rowsMap.TryGetValue(row, out int rowIndex))
                throw new KeyNotFoundException();

            _data[columnIndex, rowIndex] = value;
        }

        /// <inheritdoc/>
        public bool TryGet(TColumn column, TRow row, out TItem value)
        {
            if (_columnsMap.TryGetValue(column, out int columnIndex) && _rowsMap.TryGetValue(row, out int rowIndex))
            {
                value = _data[columnIndex, rowIndex];

                return true;
            }

            value = default;

            return false;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Goes by columns, see the class remarks.
        /// </remarks>
        public IEnumerator<TItem> GetEnumerator() => new CellsEnumerator(this);

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void ThrowIfVersionChanged(int version)
        {
            if (version != _version)
                throw new InvalidOperationException(Resource.Exception_CollectionWasModified);
        }

        private void ThrowIfColumnIsOutOfRange(int index, string name)
        {
            //negative values become huge after the cast, so one comparison is enough
            if ((uint)index >= (uint)_columnsMap.Count)
                throw new ArgumentOutOfRangeException(name);
        }

        private void ThrowIfRowIsOutOfRange(int index, string name)
        {
            if ((uint)index >= (uint)_rowsMap.Count)
                throw new ArgumentOutOfRangeException(name);
        }

        private void InsertColumn(int index, TColumn name)
        {
            var count = _columnsMap.Count;

            if ((uint)index > (uint)count)
                throw new ArgumentOutOfRangeException(nameof(index));

            if (_columnsMap.ContainsKey(name))
                throw new ArgumentException(Resource.Exception_KeyAlreadyExists, nameof(name));

            if (count == _columnsCapacity)
                ExtendColumns();

            for (int columnIndex = count; columnIndex > index; columnIndex--)
                for (int rowIndex = 0; rowIndex < _rowsMap.Count; rowIndex++)
                    _data[columnIndex, rowIndex] = _data[columnIndex - 1, rowIndex];

            ClearColumn(index);

            //records know their names, so the map is updated without a copy of it
            for (int i = count; i > index; i--)
            {
                var record = _columnRecords[i - 1];

                record.TargetIndex = i;

                _columnRecords[i] = record;
                _columnsMap[record.Name] = i;
            }

            _columnsMap.Add(name, index);
            _columnRecords[index] = new ColumnRecord(this, name, index);

            _version++;
        }

        private void InsertRow(int index, TRow name)
        {
            var count = _rowsMap.Count;

            if ((uint)index > (uint)count)
                throw new ArgumentOutOfRangeException(nameof(index));

            if (_rowsMap.ContainsKey(name))
                throw new ArgumentException(Resource.Exception_KeyAlreadyExists, nameof(name));

            if (count == _rowsCapacity)
                ExtendRows();

            for (int columnIndex = 0; columnIndex < _columnsMap.Count; columnIndex++)
                for (int rowIndex = count; rowIndex > index; rowIndex--)
                    _data[columnIndex, rowIndex] = _data[columnIndex, rowIndex - 1];

            ClearRow(index);

            for (int i = count; i > index; i--)
            {
                var record = _rowRecords[i - 1];

                record.TargetIndex = i;

                _rowRecords[i] = record;
                _rowsMap[record.Name] = i;
            }

            _rowsMap.Add(name, index);
            _rowRecords[index] = new RowRecord(this, name, index);

            _version++;
        }

        private void RemoveColumnAt(int index)
        {
            ThrowIfColumnIsOutOfRange(index, nameof(index));

            var count = _columnsMap.Count;
            var removed = _columnRecords[index];

            for (int columnIndex = index; columnIndex < count - 1; columnIndex++)
                for (int rowIndex = 0; rowIndex < _rowsMap.Count; rowIndex++)
                    _data[columnIndex, rowIndex] = _data[columnIndex + 1, rowIndex];

            ClearColumn(count - 1);

            _columnsMap.Remove(removed.Name);

            for (int i = index; i < count - 1; i++)
            {
                var record = _columnRecords[i + 1];

                record.TargetIndex = i;

                _columnRecords[i] = record;
                _columnsMap[record.Name] = i;
            }

            _columnRecords[count - 1] = null;

            removed.Detach();

            _version++;
        }

        private void RemoveRowAt(int index)
        {
            ThrowIfRowIsOutOfRange(index, nameof(index));

            var count = _rowsMap.Count;
            var removed = _rowRecords[index];

            for (int columnIndex = 0; columnIndex < _columnsMap.Count; columnIndex++)
                for (int rowIndex = index; rowIndex < count - 1; rowIndex++)
                    _data[columnIndex, rowIndex] = _data[columnIndex, rowIndex + 1];

            ClearRow(count - 1);

            _rowsMap.Remove(removed.Name);

            for (int i = index; i < count - 1; i++)
            {
                var record = _rowRecords[i + 1];

                record.TargetIndex = i;

                _rowRecords[i] = record;
                _rowsMap[record.Name] = i;
            }

            _rowRecords[count - 1] = null;

            removed.Detach();

            _version++;
        }

        private void ClearColumns()
        {
            var count = _columnsMap.Count;

            for (int i = 0; i < count; i++)
                _columnRecords[i].Detach();

            Array.Clear(_columnRecords, 0, count);
            Array.Clear(_data, 0, _data.Length);

            _columnsMap.Clear();

            _version++;
        }

        private void ClearRows()
        {
            var count = _rowsMap.Count;

            for (int i = 0; i < count; i++)
                _rowRecords[i].Detach();

            Array.Clear(_rowRecords, 0, count);
            Array.Clear(_data, 0, _data.Length);

            _rowsMap.Clear();

            _version++;
        }

        /// <summary>
        /// Sets default values to the column in the range of the current rows.
        /// </summary>
        private void ClearColumn(int columnIndex)
        {
            for (int rowIndex = 0; rowIndex < _rowsMap.Count; rowIndex++)
                _data[columnIndex, rowIndex] = default;
        }

        /// <summary>
        /// Sets default values to the row in the range of the current columns.
        /// </summary>
        private void ClearRow(int rowIndex)
        {
            for (int columnIndex = 0; columnIndex < _columnsMap.Count; columnIndex++)
                _data[columnIndex, rowIndex] = default;
        }

        private void ExtendColumns()
        {
            var previousData = _data;

            _columnsCapacity = _columnsCapacity == 0 ? 1 : checked(_columnsCapacity * 2);

            _data = new TItem[_columnsCapacity, _rowsCapacity];

            for (int columnIndex = 0; columnIndex < _columnsMap.Count; columnIndex++)
                for (int rowIndex = 0; rowIndex < _rowsMap.Count; rowIndex++)
                    _data[columnIndex, rowIndex] = previousData[columnIndex, rowIndex];

            Array.Resize(ref _columnRecords, _columnsCapacity);
        }

        private void ExtendRows()
        {
            var previousData = _data;

            _rowsCapacity = _rowsCapacity == 0 ? 1 : checked(_rowsCapacity * 2);

            _data = new TItem[_columnsCapacity, _rowsCapacity];

            for (int columnIndex = 0; columnIndex < _columnsMap.Count; columnIndex++)
                for (int rowIndex = 0; rowIndex < _rowsMap.Count; rowIndex++)
                    _data[columnIndex, rowIndex] = previousData[columnIndex, rowIndex];

            Array.Resize(ref _rowRecords, _rowsCapacity);
        }
    }
}
