using System;
using System.Collections;
using System.Collections.Generic;
using RedSharp.General.Collections.Properties;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Shrinkable collection based on weak references.
    /// </summary>
    /// <remarks>
    /// Items are compared by REFERENCE (not by <see cref="object.Equals(object)"/>).
    /// <br/><see cref="Count"/> can include items that are already collected by GC,
    /// dead references are removed on <see cref="Remove"/>, <see cref="Contains"/>, enumeration
    /// or by <see cref="ForcedCheckItemsAlive"/>.
    /// <br/>The enumeration goes over a SNAPSHOT of alive items: the collection can be changed during enumeration
    /// (for example, a subscriber can remove itself), and items stay alive until the enumeration ends.
    /// <br/>The collection is not thread safe.
    /// </remarks>
    public class WeakRefCollection<TItem> : ICollection<TItem> where TItem : class
    {
        /// <summary>
        /// The buffer never becomes smaller than this value.
        /// </summary>
        private const int MinCapacity = 4;

        private WeakReference<TItem>[] _buffer;

        /// <summary>
        /// False for empty slots and for slots with references that are known to be dead.
        /// </summary>
        /// <remarks>
        /// The invariant: <see cref="_count"/> is always equal to the number of true values.
        /// </remarks>
        private bool[] _isAlive;

        private int _count;

        /// <summary>
        /// The index of the first slot that is not alive, or the buffer length if there is no such slot.
        /// </summary>
        private int _firstEmptyPosition;

        public WeakRefCollection()
        {
            Clear();
        }

        /// <summary>
        /// <inheritdoc/>
        /// May include items that are already collected by GC, use <see cref="ForcedCheckItemsAlive"/> to get the exact value.
        /// </summary>
        public int Count => _count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the item is null.</exception>
        public void Add(TItem item)
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));

            //dead references can free some slots, so the buffer grows only if it is really full
            if (_firstEmptyPosition == _buffer.Length)
                Purge(null);

            if (_firstEmptyPosition == _buffer.Length)
                IncreaseBuffer();

            //reuses the old WeakReference object to avoid an allocation
            if (_buffer[_firstEmptyPosition] == null)
                _buffer[_firstEmptyPosition] = new WeakReference<TItem>(item);
            else
                _buffer[_firstEmptyPosition].SetTarget(item);

            _isAlive[_firstEmptyPosition] = true;
            _count++;

            FindFirstEmptyPosition(_firstEmptyPosition + 1);
        }

        /// <inheritdoc/>
        public void Clear()
        {
            _buffer = new WeakReference<TItem>[MinCapacity];
            _isAlive = new bool[MinCapacity];

            _count = 0;
            _firstEmptyPosition = 0;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Compares by reference, also removes dead references found on the way.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the item is null.</exception>
        public bool Contains(TItem item)
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));

            return Find(item, false);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Compares by reference, also removes dead references found on the way.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the item is null.</exception>
        public bool Remove(TItem item)
        {
            ArgumentsGuard.ThrowIfNull(item, nameof(item));

            var result = Find(item, true);

            if (result)
                TryDecreaseBuffer();

            return result;
        }

        /// <summary>
        /// Checks all references, removes dead ones and decreases the buffer if possible.
        /// </summary>
        /// <returns>The exact number of alive items at the moment of the call.</returns>
        public int ForcedCheckItemsAlive()
        {
            Purge(null);

            return _count;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Copies only alive items, their number can be less than <see cref="Count"/> before the call.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the array is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the index is less than zero or greater than the array length.</exception>
        /// <exception cref="ArgumentException">If alive items do not fit the array.</exception>
        public void CopyTo(TItem[] array, int arrayIndex)
        {
            ArgumentsGuard.ThrowIfNull(array, nameof(array));
            NumericGuard.ThrowIfLessZero(arrayIndex, nameof(arrayIndex));
            NumericGuard.ThrowIfGreater(arrayIndex, array.Length, nameof(arrayIndex));

            var alive = new List<TItem>(_count);

            Purge(alive);

            //compares counts instead of sums, so nothing can overflow
            if (alive.Count > array.Length - arrayIndex)
                throw new ArgumentException(Resource.Exception_ToSmallToCopyCollection, nameof(array));

            alive.CopyTo(array, arrayIndex);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Enumerates a snapshot of alive items, see the class remarks.
        /// </remarks>
        public IEnumerator<TItem> GetEnumerator()
        {
            var alive = new List<TItem>(_count);

            Purge(alive);

            return alive.GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// Checks all references, removes dead ones and decreases the buffer if possible.
        /// </summary>
        /// <param name="alive">If not null, receives strong references to all alive items.</param>
        /// <remarks>
        /// Alive items are collected in the same pass: an item can die between two passes.
        /// </remarks>
        private void Purge(List<TItem> alive)
        {
            for (int i = 0; i < _buffer.Length; i++)
            {
                if (!_isAlive[i])
                    continue;

                if (_buffer[i].TryGetTarget(out TItem item))
                {
                    alive?.Add(item);
                }
                else
                {
                    _isAlive[i] = false;
                    _count--;
                }
            }

            FindFirstEmptyPosition(0);

            TryDecreaseBuffer();
        }

        /// <summary>
        /// Searches the item by reference, removes dead references found on the way.
        /// </summary>
        /// <param name="item">The item to find.</param>
        /// <param name="remove">If true, the found item is removed.</param>
        private bool Find(TItem item, bool remove)
        {
            var result = false;

            for (int i = 0; i < _buffer.Length; i++)
            {
                if (!_isAlive[i])
                    continue;

                if (!_buffer[i].TryGetTarget(out TItem current))
                {
                    _isAlive[i] = false;
                    _count--;
                }
                else if (current == item)
                {
                    if (remove)
                    {
                        _isAlive[i] = false;
                        _count--;

                        //the removed item must not be kept by the slot, even weakly
                        _buffer[i].SetTarget(null);
                    }

                    result = true;

                    break;
                }
            }

            FindFirstEmptyPosition(0);

            return result;
        }

        /// <summary>
        /// Sets <see cref="_firstEmptyPosition"/> to the first slot that is not alive starting from the given index.
        /// </summary>
        private void FindFirstEmptyPosition(int start)
        {
            _firstEmptyPosition = start;

            while (_firstEmptyPosition < _buffer.Length && _isAlive[_firstEmptyPosition])
                _firstEmptyPosition++;
        }

        private void IncreaseBuffer()
        {
            Array.Resize(ref _buffer, _buffer.Length * 2);
            Array.Resize(ref _isAlive, _buffer.Length);
        }

        /// <summary>
        /// Halves the buffer if it is filled by a quarter or less, alive items are moved to the beginning.
        /// </summary>
        /// <remarks>
        /// After halving the buffer is filled by a half or less, so it will not grow right after it decreased.
        /// </remarks>
        private void TryDecreaseBuffer()
        {
            if (_buffer.Length <= MinCapacity || _count > _buffer.Length / 4)
                return;

            var newLength = Math.Max(MinCapacity, _buffer.Length / 2);

            var newBuffer = new WeakReference<TItem>[newLength];
            var newIsAlive = new bool[newLength];

            //_count <= Length / 4 < newLength, so all alive items fit
            var y = 0;

            for (int x = 0; x < _buffer.Length; x++)
            {
                if (_isAlive[x])
                {
                    newBuffer[y] = _buffer[x];
                    newIsAlive[y] = true;

                    y++;
                }
            }

            _buffer = newBuffer;
            _isAlive = newIsAlive;
            _firstEmptyPosition = y;
        }
    }
}
