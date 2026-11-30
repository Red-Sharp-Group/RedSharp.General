using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RedSharp.General.Collections.Properties;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Fixed size array of small values packed into bytes: 1, 2, 4 or 8 bits per value.
    /// </summary>
    /// <remarks>
    /// Values are packed from the lowest bits: the value 0 is in the lowest bits of the byte 0.
    /// For example, with <see cref="BitCount"/> 2 the byte <c>0b_11_10_01_00</c> contains values <c>[0, 1, 2, 3]</c>.
    /// <br/>If <c>Length * BitCount</c> is not a multiple of 8, the highest bits of the last byte are not used,
    /// they are never read and can contain anything after changes via <see cref="ToSpan"/>.
    /// <br/>The array is NOT thread safe even for different indices: setting a value rewrites the whole byte,
    /// so concurrent writes to values packed into the same byte can lose each other.
    /// </remarks>
    public class BinaryArray : IReadOnlyList<byte>
    {
        /// <summary>
        /// Light wrapper for the indexed like
        /// </summary>
        private class BinaryArrayEnumerator : IEnumerator<byte>
        {
            private BinaryArray _source;
            private int _currentIndex;
            private int _version;

            public BinaryArrayEnumerator(BinaryArray source)
            {
                _source = source;
                _version = source._version;

                Reset();
            }

            public byte Current => _source[_currentIndex];

            object IEnumerator.Current => Current;

            /// <exception cref="InvalidOperationException">If the array was modified during enumeration.</exception>
            public bool MoveNext()
            {
                if (_version != _source._version)
                    throw new InvalidOperationException(Resource.Exception_CollectionWasModified);

                _currentIndex++;

                return _currentIndex < _source.Length;
            }

            public void Reset() => _currentIndex = -1;

            public void Dispose() => Reset();
        }

        private readonly byte[] _source;

        /// <summary>
        /// The maximal value for the <see cref="BitCount"/>, also the mask of one value.
        /// </summary>
        private readonly int _maxValue;

        /// <summary>
        /// The number of values in one byte, 8 / <see cref="BitCount"/>.
        /// </summary>
        private readonly int _valuesPerByte;

        /// <summary>
        /// Is incremented on each change via the indexer, so the enumerator can detect it.
        /// </summary>
        /// <remarks>
        /// Changes via <see cref="ToSpan"/> are not tracked.
        /// </remarks>
        private int _version;

        /// <summary>
        /// Creates a new exemplar of the collection, all values are zero.
        /// </summary>
        /// <param name="bitCount">The number of bits per value: 1, 2, 4 or 8.</param>
        /// <param name="length">The number of values.</param>
        /// <exception cref="ArgumentOutOfRangeException">If the bit count is not 1, 2, 4, 8 or the length is less than zero.</exception>
        public BinaryArray(int bitCount, int length)
        {
            ThrowIfIncorrectBitCount(bitCount);

            NumericGuard.ThrowIfLessZero(length, nameof(length));

            BitCount = bitCount;
            Length = length;

            _maxValue = (1 << bitCount) - 1;
            _valuesPerByte = 8 / bitCount;

            //in long, because bitCount * length overflows int, the result always fits int (bitCount <= 8)
            var capacity = (int)(((long)bitCount * length + 7) / 8);

            _source = new byte[capacity];
        }

        /// <summary>
        /// Returns the value by input index
        /// </summary>
        /// <remarks>
        /// Max value relies on the <see cref="BitCount"/>:
        /// <br/>1 bit: 1
        /// <br/>2 bit: 3
        /// <br/>4 bit: 15
        /// <br/>8 bit: 255
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">If the index is outside of the array or the value is too big for the <see cref="BitCount"/>.</exception>
        public byte this[int index]
        {
            get => Get(index);
            set => Set(index, value);
        }

        /// <summary>
        /// Packing schema for the instance
        /// </summary>
        public int BitCount { get; }

        /// <summary>
        /// The defined number of values that can be packed
        /// </summary>
        public int Length { get; }

        /// <inheritdoc/>
        /// <remarks>
        /// The same as <see cref="Length"/>.
        /// </remarks>
        int IReadOnlyCollection<byte>.Count => Length;

        /// <summary>
        /// Number of bytes that used for the packing
        /// </summary>
        public int Capacity => _source.Length;

        /// <summary>
        /// Returns internal buffer for the outside manipulations
        /// </summary>
        /// <remarks>
        /// Buffer contains packed values, see the class remarks for the bit order.
        /// <br/>Changes via the span are not detected by enumerators.
        /// </remarks>
        public Span<byte> ToSpan()
        {
            return new Span<byte>(_source);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Throws <see cref="InvalidOperationException"/> if the array is changed via the indexer during enumeration.
        /// </remarks>
        public IEnumerator<byte> GetEnumerator()
        {
            return new BinaryArrayEnumerator(this);
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ThrowIfIncorrectBitCount(int bitCount)
        {
            switch (bitCount)
            {
                case 1:
                case 2:
                case 4:
                case 8:
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(bitCount), Resource.Exception_IncompatibleBitCount);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfIndexIsOutOfRange(int index)
        {
            //one comparison for both bounds: a negative index becomes a huge uint
            if ((uint)index >= (uint)Length)
                throw new ArgumentOutOfRangeException(nameof(index));
        }

        /// <summary>
        /// Gets value from the packed byte
        /// </summary>
        private byte Get(int index)
        {
            ThrowIfIndexIsOutOfRange(index);

            //no multiplication of the index, so nothing can overflow
            var byteIndex = index / _valuesPerByte;
            var shift = (index % _valuesPerByte) * BitCount;

            return (byte)((_source[byteIndex] >> shift) & _maxValue);
        }

        /// <summary>
        /// Erase needed portion of bits and sets the input value
        /// </summary>
        private void Set(int index, byte value)
        {
            ThrowIfIndexIsOutOfRange(index);

            if (value > _maxValue)
                throw new ArgumentOutOfRangeException(nameof(value), Resource.Exception_IncompatibleValueForBitCount);

            //no multiplication of the index, so nothing can overflow
            var byteIndex = index / _valuesPerByte;
            var shift = (index % _valuesPerByte) * BitCount;

            //need to remove unneeded values
            var mask = ~(_maxValue << shift);

            _source[byteIndex] = (byte)((_source[byteIndex] & mask) | (value << shift));

            _version++;
        }
    }
}
