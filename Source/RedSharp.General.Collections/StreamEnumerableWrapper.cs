using System;
using System.Collections.Generic;
using System.IO;
using RedSharp.General.Helpers;
using RedSharp.General.Interfaces;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Represents a sequence of bytes as a read-only forward-only stream.
    /// </summary>
    /// <remarks>
    /// The stream has no buffer of its own: bytes are taken one by one from the enumerator of the sequence
    /// right into the buffer of the caller, the sequence is enumerated lazily and only once.
    /// <br/>The stream cannot seek, so <see cref="Length"/>, <see cref="Seek"/> and the setter of <see cref="Position"/>
    /// throw <see cref="NotSupportedException"/>.
    /// <br/>The enumerator is disposed with the stream, the sequence itself is not.
    /// <br/>The stream is not thread safe.
    /// </remarks>
    public class StreamEnumerableWrapper : Stream, IIndicateObjectDisposed
    {
        private readonly IEnumerable<byte> _enumerable;

        private IEnumerator<byte> _enumerator;
        private long _position;
        private bool _isEnded;
        
        /// <exception cref="ArgumentNullException">If the sequence is null.</exception>
        public StreamEnumerableWrapper(IEnumerable<byte> enumerable)
        {
            ArgumentsGuard.ThrowIfNull(enumerable, nameof(enumerable));

            _enumerable = enumerable;
        }

        /// <inheritdoc/>
        public bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public override bool CanRead => !IsDisposed;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        /// <exception cref="NotSupportedException">Always, the stream cannot seek.</exception>
        public override long Length => throw new NotSupportedException();

        /// <summary>
        /// The number of bytes read from the sequence, the setter throws <see cref="NotSupportedException"/>.
        /// </summary>
        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public override void Flush()
        { /* do nothing */ }

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">If the buffer is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the offset or the count is less than zero, or they are out of the buffer.</exception>
        /// <exception cref="ObjectDisposedException">If the stream is disposed.</exception>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ArgumentsGuard.ThrowIfNull(buffer, nameof(buffer));
            NumericGuard.ThrowIfLessZero(offset, nameof(offset));
            NumericGuard.ThrowIfLessZero(count, nameof(count));

            //compares counts instead of sums, so nothing can overflow
            if (offset > buffer.Length)
                throw new ArgumentOutOfRangeException(nameof(offset));

            if (count > buffer.Length - offset)
                throw new ArgumentOutOfRangeException(nameof(count));

#if NETCOREAPP
            return Read(buffer.AsSpan(offset, count));
#else
            ThrowIfDisposed();

            var read = 0;

            while (read < count && TryReadNext(out byte item))
            {
                buffer[offset + read] = item;

                read++;
            }

            return read;
#endif
        }

#if NETCOREAPP
        /// <inheritdoc/>
        /// <remarks>
        /// Overridden to avoid the temporary array of the base implementation.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">If the stream is disposed.</exception>
        public override int Read(Span<byte> buffer)
        {
            ThrowIfDisposed();

            var read = 0;

            while (read < buffer.Length && TryReadNext(out byte item))
            {
                buffer[read] = item;

                read++;
            }

            return read;
        }
#endif

        /// <inheritdoc/>
        /// <remarks>
        /// Overridden to avoid the temporary array of the base implementation.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">If the stream is disposed.</exception>
        public override int ReadByte()
        {
            ThrowIfDisposed();

            return TryReadNext(out byte item) ? item : -1;
        }

        /// <inheritdoc/>
        /// <exception cref="NotSupportedException">Always, the stream cannot seek.</exception>
        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
            /*
            if (offset == 0 && origin == SeekOrigin.Current)
                return _position;

            if (offset == 0 && origin == SeekOrigin.Begin)
            {
                _enumerator = null;

                _position = 0;
            }

            //TODO

            return _position;
            */
        }

        /// <inheritdoc/>
        /// <exception cref="NotSupportedException">Always, the stream is read-only.</exception>
        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc/>
        /// <exception cref="NotSupportedException">Always, the stream is read-only.</exception>
        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Takes the next byte from the sequence, the enumerator is created on the first call.
        /// </summary>
        private bool TryReadNext(out byte item)
        {
            item = default;

            //the enumerator is not called again after its end
            if (_isEnded)
                return false;

            if (_enumerator == null)
                _enumerator = _enumerable.GetEnumerator();

            if (!_enumerator.MoveNext())
            {
                _isEnded = true;

                return false;
            }

            item = _enumerator.Current;

            _position++;

            return true;
        }

        private void ThrowIfDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(GetType().Name);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            //the enumerator is a managed object, it must not be touched from a finalizer
            if (disposing && !IsDisposed)
            {
                _enumerator?.Dispose();
                _enumerator = null;
            }

            IsDisposed = true;

            base.Dispose(disposing);
        }
    }
}
