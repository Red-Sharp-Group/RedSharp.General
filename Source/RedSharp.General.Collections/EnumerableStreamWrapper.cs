using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using RedSharp.General.Abstracts;
using RedSharp.General.Collections.Properties;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections
{
    /// <summary>
    /// Represents a stream as a sequence of bytes.
    /// </summary>
    /// <remarks>
    /// The stream is read by blocks of the buffer size, so a byte-by-byte enumeration does not call the stream for each byte.
    /// <br/>All enumerators read the SAME stream, so only ONE enumeration can go at a time:
    /// nested loops over the same wrapper, <c>Zip</c> or <c>SequenceEqual</c> of the wrapper with itself and similar cases mix up the bytes.
    /// <br/>If the stream can seek, each enumeration starts from the position the stream had when the wrapper was created.
    /// A stream that cannot seek can be enumerated only once, the next attempt throws <see cref="NotSupportedException"/>.
    /// <br/>The wrapper is not thread safe.
    /// </remarks>
#if NETCOREAPP
    public class EnumerableStreamWrapper : DisposableBase, IEnumerable<byte>, IAsyncEnumerable<byte>
#else
    public class EnumerableStreamWrapper : DisposableBase, IEnumerable<byte>
#endif
    {
        /// <summary>
        /// The default size of the block read from the stream at once.
        /// </summary>
        public const int DefaultBufferSize = 4096;

        private class StreamEnumerator : IEnumerator<byte>
        {
            private readonly EnumerableStreamWrapper _owner;
            private readonly byte[] _buffer;

            private int _length;
            private int _index;
            private bool _isEnded;

            public StreamEnumerator(EnumerableStreamWrapper owner)
            {
                _owner = owner;
                _buffer = new byte[owner._bufferSize];

                _index = -1;
            }

            public byte Current => _buffer[_index];

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                _owner.ThrowIfDisposed();

                //the stream is not read again after its end, a network stream could block or return new data
                if (_isEnded)
                    return false;

                if (_index + 1 < _length)
                {
                    _index++;

                    return true;
                }

                _length = _owner._stream.Read(_buffer, 0, _buffer.Length);

                if (_length == 0)
                {
                    _index = -1;
                    _isEnded = true;

                    return false;
                }

                _index = 0;

                return true;
            }

            /// <exception cref="NotSupportedException">If the stream cannot seek.</exception>
            public void Reset()
            {
                _owner.ThrowIfDisposed();
                _owner.Rewind();

                _length = 0;
                _index = -1;
                _isEnded = false;
            }

            public void Dispose()
            { /* Do nothing */ }
        }

#if NETCOREAPP
        private class AsyncStreamEnumerator : IAsyncEnumerator<byte>
        {
            private readonly EnumerableStreamWrapper _owner;
            private readonly byte[] _buffer;
            private readonly CancellationToken _token;

            private int _length;
            private int _index;
            private bool _isEnded;

            public AsyncStreamEnumerator(EnumerableStreamWrapper owner, CancellationToken token)
            {
                _owner = owner;
                _buffer = new byte[owner._bufferSize];
                _token = token;

                _index = -1;
            }

            public byte Current => _buffer[_index];

            /// <remarks>
            /// Not async by itself: while the buffer has bytes it completes synchronously without the async state machine.
            /// </remarks>
            public ValueTask<bool> MoveNextAsync()
            {
                _owner.ThrowIfDisposed();

                if (_isEnded)
                    return new ValueTask<bool>(false);

                if (_index + 1 < _length)
                {
                    _index++;

                    return new ValueTask<bool>(true);
                }

                return ReadNextBlockAsync();
            }

            public ValueTask DisposeAsync()
            {
                return default;
            }

            private async ValueTask<bool> ReadNextBlockAsync()
            {
                _token.ThrowIfCancellationRequested();

                //the Memory overload returns ValueTask and usually does not allocate
                _length = await _owner._stream.ReadAsync(_buffer.AsMemory(), _token).ConfigureAwait(false);

                if (_length == 0)
                {
                    _index = -1;
                    _isEnded = true;

                    return false;
                }

                _index = 0;

                return true;
            }
        }
#endif

        private readonly Stream _stream;
        private readonly int _bufferSize;
        private readonly bool _leaveOpen;

        private readonly long _startPosition;
        private bool _isEnumerated;

        /// <param name="stream">The stream to read, the enumeration starts from its current position.</param>
        /// <param name="bufferSize">The size of the block read from the stream at once.</param>
        /// <param name="leaveOpen">If false, the stream is disposed with the wrapper.</param>
        /// <exception cref="ArgumentNullException">If the stream is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the buffer size is less or equal zero.</exception>
        public EnumerableStreamWrapper(Stream stream, int bufferSize = DefaultBufferSize, bool leaveOpen = false)
        {
            ArgumentsGuard.ThrowIfNull(stream, nameof(stream));
            NumericGuard.ThrowIfLessOrEqualZero(bufferSize, nameof(bufferSize));

            _stream = stream;
            _bufferSize = bufferSize;
            _leaveOpen = leaveOpen;

            _startPosition = stream.CanSeek ? stream.Position : -1;

            //the wrapper has no unmanaged resources, the stream has its own finalization
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Only one enumeration can go at a time, see the class remarks.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">If the wrapper is disposed.</exception>
        /// <exception cref="NotSupportedException">If the stream cannot seek and was already enumerated.</exception>
        public IEnumerator<byte> GetEnumerator()
        {
            ThrowIfDisposed();

            BeginEnumeration();

            return new StreamEnumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

#if NETCOREAPP
        /// <inheritdoc/>
        /// <remarks>
        /// Only one enumeration can go at a time, see the class remarks.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">If the wrapper is disposed.</exception>
        /// <exception cref="NotSupportedException">If the stream cannot seek and was already enumerated.</exception>
        public IAsyncEnumerator<byte> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            BeginEnumeration();

            return new AsyncStreamEnumerator(this, cancellationToken);
        }
#endif

        private void BeginEnumeration()
        {
            if (_startPosition >= 0)
            {
                _stream.Position = _startPosition;

                return;
            }

            if (_isEnumerated)
                throw new NotSupportedException(Resource.Exception_StreamCannotBeEnumeratedAgain);

            _isEnumerated = true;
        }

        private void Rewind()
        {
            if (_startPosition < 0)
                throw new NotSupportedException(Resource.Exception_StreamCannotBeEnumeratedAgain);

            _stream.Position = _startPosition;
        }

        protected override void InternalDispose(bool manual)
        {
            base.InternalDispose(manual);

            //the stream is a managed object, it must not be touched from a finalizer
            if (manual && !_leaveOpen)
                _stream.Dispose();
        }
    }
}
