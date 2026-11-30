using System;
using System.Collections;
using System.Collections.Generic;
using RedSharp.General.Collections.Properties;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Dictionary that keeps a few items in lists (a linear search is faster for them)
    /// and switches to <see cref="Dictionary{TKey, TValue}"/> when the number of items exceeds the limit.
    /// </summary>
    /// <remarks>
    /// The dictionary is used when the number of items becomes bigger than the list limit,
    /// and it switches back to lists only when the number of items becomes half of the limit or less,
    /// so adding and removing an item on the border does not rebuild the storage each time.
    /// <br/><see cref="Keys"/> and <see cref="Values"/> are read only views of the current storage:
    /// after the storage is switched they do not reflect changes, get them again.
    /// <br/>The dictionary is not thread safe.
    /// </remarks>
    public class HybridDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
    {
        private class KeyValueEnumerator : IEnumerator<KeyValuePair<TKey, TValue>>
        {
            private HybridDictionary<TKey, TValue> _owner;
            private int _index;
            private int _version;

            public KeyValueEnumerator(HybridDictionary<TKey, TValue> owner)
            {
                _owner = owner;
                _version = owner._version;

                Reset();
            }

            public KeyValuePair<TKey, TValue> Current
            {
                get => new KeyValuePair<TKey, TValue>(_owner._keys[_index], _owner._values[_index]);
            }

            object IEnumerator.Current => Current;

            /// <exception cref="InvalidOperationException">If the dictionary was modified during enumeration.</exception>
            public bool MoveNext()
            {
                if (_version != _owner._version)
                    throw new InvalidOperationException(Resource.Exception_CollectionWasModified);

                _index++;

                return _index < _owner._keys.Count;
            }

            public void Reset()
            {
                _index = -1;
            }

            public void Dispose() => Reset();
        }

        public const int DefaultListLimit = 13;

        /// <summary>
        /// The initial capacity of lists is not bigger than this value, so a huge limit does not allocate memory in advance.
        /// </summary>
        private const int MaxInitialListCapacity = 16;

        private readonly int _listLimit;

        private readonly IEqualityComparer<TKey> _comparer;

        private readonly List<TKey> _keys;
        private readonly List<TValue> _values;

        private Dictionary<TKey, TValue> _dictionary;

        /// <summary>
        /// Is incremented on each modification in the list mode, so the enumerator can detect it.
        /// </summary>
        private int _version;

        /// <param name="comparer">The comparer of keys, <see cref="EqualityComparer{T}.Default"/> if null.</param>
        /// <param name="listLimit">The maximal number of items kept in lists.</param>
        /// <exception cref="ArgumentOutOfRangeException">If the limit is less or equal zero.</exception>
        public HybridDictionary(IEqualityComparer<TKey> comparer = null, int listLimit = DefaultListLimit)
        {
            NumericGuard.ThrowIfLessOrEqualZero(listLimit, nameof(listLimit));

            _listLimit = listLimit;

            //the same comparison in both modes, Dictionary also uses the default comparer for null
            _comparer = comparer ?? EqualityComparer<TKey>.Default;

            var capacity = Math.Min(listLimit, MaxInitialListCapacity);

            _keys = new List<TKey>(capacity);
            _values = new List<TValue>(capacity);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        /// <exception cref="KeyNotFoundException">If the key is not found on getting.</exception>
        public TValue this[TKey key]
        {
            get
            {
                ThrowIfKeyIsNull(key);

                if (_dictionary != null)
                    return _dictionary[key];
                else
                    return _values[GetIndexOrThrow(key)];
            }
            set
            {
                ThrowIfKeyIsNull(key);

                if (_dictionary != null)
                {
                    _dictionary[key] = value;
                }
                else
                {
                    var index = IndexOf(key);

                    if (index == -1)
                    {
                        Add(key, value);
                    }
                    else
                    {
                        _values[index] = value;
                        _version++;
                    }
                }
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Read only view of the current storage, see the class remarks.
        /// </remarks>
        public ICollection<TKey> Keys
        {
            get
            {
                if (_dictionary != null)
                    return _dictionary.Keys;
                else
                    return _keys.AsReadOnly();
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Read only view of the current storage, see the class remarks.
        /// </remarks>
        public ICollection<TValue> Values
        {
            get
            {
                if (_dictionary != null)
                    return _dictionary.Values;
                else
                    return _values.AsReadOnly();
            }
        }

        /// <inheritdoc/>
        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

        /// <inheritdoc/>
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

        /// <inheritdoc/>
        public int Count
        {
            get
            {
                if (_dictionary != null)
                    return _dictionary.Count;
                else
                    return _keys.Count;
            }
        }

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        /// <exception cref="ArgumentException">If the key is already added.</exception>
        public void Add(TKey key, TValue value)
        {
            ThrowIfKeyIsNull(key);

            if (_dictionary != null)
            {
                _dictionary.Add(key, value);

                return;
            }

            //checked before switching, so a duplicate does not switch the storage
            if (IndexOf(key) != -1)
                throw new ArgumentException(Resource.Exception_KeyAlreadyExists, nameof(key));

            if (_keys.Count == _listLimit)
            {
                SwitchToDictionary();

                _dictionary.Add(key, value);
            }
            else
            {
                _keys.Add(key);
                _values.Add(value);
            }

            _version++;
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        /// <exception cref="ArgumentException">If the key is already added.</exception>
        public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool ContainsKey(TKey key)
        {
            ThrowIfKeyIsNull(key);

            if (_dictionary != null)
                return _dictionary.ContainsKey(key);
            else
                return IndexOf(key) != -1;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Both the key and the value have to match, the value is compared by <see cref="EqualityComparer{T}.Default"/>.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool Contains(KeyValuePair<TKey, TValue> item)
        {
            return TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);
        }

        /// <summary>
        /// Returns the stored key that is equal to the input one.
        /// </summary>
        /// <remarks>
        /// Can be used to get the stored instance of the key (for example, to reuse strings).
        /// <br/>In the dictionary mode the search is linear: <see cref="Dictionary{TKey, TValue}"/> cannot return its keys.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool TryGetKey(TKey key, out TKey value)
        {
            ThrowIfKeyIsNull(key);

            value = default;

            if (_dictionary != null)
            {
                if (!_dictionary.ContainsKey(key))
                    return false;

                foreach (var item in _dictionary.Keys)
                {
                    if (_comparer.Equals(key, item))
                    {
                        value = item;

                        return true;
                    }
                }

                return false;
            }
            else
            {
                var index = IndexOf(key);

                if (index == -1)
                    return false;

                value = _keys[index];

                return true;
            }
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool TryGetValue(TKey key, out TValue value)
        {
            ThrowIfKeyIsNull(key);

            if (_dictionary != null)
                return _dictionary.TryGetValue(key, out value);

            var index = IndexOf(key);

            if (index == -1)
            {
                value = default;

                return false;
            }

            value = _values[index];

            return true;
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool Remove(TKey key)
        {
            ThrowIfKeyIsNull(key);

            if (_dictionary != null)
            {
                var result = _dictionary.Remove(key);

                //half of the limit, not the limit itself, see the class remarks
                if (result && _dictionary.Count <= _listLimit / 2)
                    SwitchToList();

                return result;
            }

            var index = IndexOf(key);

            if (index == -1)
                return false;

            _keys.RemoveAt(index);
            _values.RemoveAt(index);

            _version++;

            return true;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Removes only if both the key and the value match, the value is compared by <see cref="EqualityComparer{T}.Default"/>.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the key is null.</exception>
        public bool Remove(KeyValuePair<TKey, TValue> item)
        {
            if (!Contains(item))
                return false;

            return Remove(item.Key);
        }

        /// <inheritdoc/>
        public void Clear()
        {
            _keys.Clear();
            _values.Clear();

            _dictionary = null;

            _version++;
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the array is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the index is less than zero or greater than the array length.</exception>
        /// <exception cref="ArgumentException">If the items do not fit the array.</exception>
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int index)
        {
            ArgumentsGuard.ThrowIfNull(array, nameof(array));
            NumericGuard.ThrowIfLessZero(index, nameof(index));
            NumericGuard.ThrowIfGreater(index, array.Length, nameof(index));

            //compares counts instead of sums, so nothing can overflow
            if (Count > array.Length - index)
                throw new ArgumentException(Resource.Exception_ToSmallToCopyCollection, nameof(array));

            if (_dictionary != null)
            {
                ((ICollection<KeyValuePair<TKey, TValue>>)_dictionary).CopyTo(array, index);
            }
            else
            {
                for (int i = 0; i < _keys.Count; i++)
                    array[index + i] = new KeyValuePair<TKey, TValue>(_keys[i], _values[i]);
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Throws <see cref="InvalidOperationException"/> if the dictionary is modified during enumeration.
        /// </remarks>
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
        {
            if (_dictionary != null)
                return _dictionary.GetEnumerator();
            else
                return new KeyValueEnumerator(this);
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// Generic check, ArgumentsGuard takes object and would box value type keys on each call.
        /// </summary>
        /// <exception cref="ArgumentNullException"/>
        private static void ThrowIfKeyIsNull(TKey key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
        }

        private int IndexOf(TKey key)
        {
            for (int i = 0; i < _keys.Count; i++)
                if (_comparer.Equals(key, _keys[i]))
                    return i;

            return -1;
        }

        private int GetIndexOrThrow(TKey key)
        {
            var result = IndexOf(key);

            if (result == -1)
                throw new KeyNotFoundException();

            return result;
        }

        private void SwitchToDictionary()
        {
            //the capacity for the current items and the new one, so the dictionary does not grow while copying
            _dictionary = new Dictionary<TKey, TValue>(_keys.Count + 1, _comparer);

            for (int i = 0; i < _keys.Count; i++)
                _dictionary.Add(_keys[i], _values[i]);

            _keys.Clear();
            _values.Clear();
        }

        private void SwitchToList()
        {
            foreach (var item in _dictionary)
            {
                _keys.Add(item.Key);
                _values.Add(item.Value);
            }

            _dictionary = null;

            _version++;
        }
    }
}
