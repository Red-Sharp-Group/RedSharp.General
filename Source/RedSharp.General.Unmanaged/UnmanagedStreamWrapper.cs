using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using RedSharp.General.Helpers;
using RedSharp.General.Interfaces;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged
{
    /// <summary>
    /// The fixed size <see cref="Stream"/> over the <see cref="IUnmanagedMemory"/>.
    /// </summary>
    /// <remarks>
    /// The stream cannot be expanded: if the data does not fit the memory, <see cref="Write(byte[], int, int)"/>
    /// throws <see cref="NotSupportedException"/> and writes nothing.
    /// <br/>The <see cref="Position"/> can be set beyond the end, then reading returns 0 and writing throws.
    /// <br/>The stream takes the address and the size of the memory on each operation, so it survives
    /// reallocation of the memory (for example, <see cref="UnmanagedList{TItem}"/> grows).
    /// If the memory shrinks below the <see cref="Position"/>, it behaves the same as the position beyond the end.
    /// <br/>The stream is not thread safe.
    /// </remarks>
    public class UnmanagedStreamWrapper : Stream, IIndicateObjectDisposed
    {
        /// <summary>
        /// Threat the int as bool: 0 - alive, 1 - disposing has been started.
        /// </summary>
        private int _isDisposing;

        private bool _leaveOpen;
        private IUnmanagedMemory _object;
        private long _currentPosition;

        /// <param name="object">The memory to read and write.</param>
        /// <param name="leaveOpen">If false, the memory is disposed together with the stream.</param>
        /// <exception cref="ArgumentNullException">If the memory is null.</exception>
        /// <exception cref="ObjectDisposedException">If the memory is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the size of the memory is bigger than <see cref="long.MaxValue"/>.</exception>
        public UnmanagedStreamWrapper(IUnmanagedMemory @object, bool leaveOpen = true)
        {
            ArgumentsGuard.ThrowIfNull(@object, nameof(@object));
            ArgumentsGuard.ThrowIfDisposed(@object, nameof(@object));

            if (@object.Size > long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(@object), Resource.Exception_SizeIsTooBigForStream);

            _object = @object;
            _leaveOpen = leaveOpen;
        }

        /// <inheritdoc/>
        public override bool CanRead => !IsDisposed;

        /// <inheritdoc/>
        public override bool CanSeek => !IsDisposed;

        /// <inheritdoc/>
        public override bool CanWrite => !IsDisposed;

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public override long Length => (long)GetMemory().Size;

        /// <inheritdoc/>
        /// <remarks>
        /// Can be set beyond the end, then reading returns 0 and writing throws.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="ArgumentOutOfRangeException">If the value is less than zero.</exception>
        public override long Position
        {
            get
            {
                ThrowIfDisposed();

                return _currentPosition;
            }
            set
            {
                ThrowIfDisposed();
                NumericGuard.ThrowIfLessZero(value, nameof(value));

                _currentPosition = value;
            }
        }

        /// <inheritdoc/>
        public bool IsDisposed { get; private set; }

        //=========================================================================//
        //READING

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ThrowIfBufferIsInvalid(buffer, offset, count);

            return ReadCore(new Span<byte>(buffer, offset, count));
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public override int ReadByte()
        {
            var memory = GetMemory();

            if (_currentPosition >= (long)memory.Size)
                return -1;

            var result = memory.ToSpanOfBytes((ulong)_currentPosition, 1)[0];

            _currentPosition++;

            return result;
        }

#if NETCOREAPP
        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        public override int Read(Span<byte> buffer) => ReadCore(buffer);
#endif

        //=========================================================================//
        //WRITING

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="NotSupportedException">If the data does not fit the memory, nothing is written.</exception>
        public override void Write(byte[] buffer, int offset, int count)
        {
            ThrowIfBufferIsInvalid(buffer, offset, count);

            WriteCore(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="NotSupportedException">If the position is at the end or beyond it.</exception>
        public override void WriteByte(byte value)
        {
            var memory = GetMemory();

            if (_currentPosition >= (long)memory.Size)
                throw new NotSupportedException(Resource.Exception_StreamCannotBeExpanded);

            memory.ToSpanOfBytes((ulong)_currentPosition, 1)[0] = value;

            _currentPosition++;
        }

#if NETCOREAPP
        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="NotSupportedException">If the data does not fit the memory, nothing is written.</exception>
        public override void Write(ReadOnlySpan<byte> buffer) => WriteCore(buffer);
#endif

        //=========================================================================//
        //OTHER

        /// <inheritdoc/>
        /// <remarks>
        /// Does nothing, the data is written directly to the memory.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        public override void Flush()
        {
            GetMemory();
        }

        /// <inheritdoc/>
        /// <exception cref="ObjectDisposedException"/>
        /// <exception cref="IOException">If the new position is before the beginning of the stream.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the new position is bigger than <see cref="long.MaxValue"/>.</exception>
        public override long Seek(long offset, SeekOrigin origin)
        {
            var memory = GetMemory();

            long start;

            switch (origin)
            {
                case SeekOrigin.Begin:
                    start = 0;
                    break;
                case SeekOrigin.Current:
                    start = _currentPosition;
                    break;
                case SeekOrigin.End:
                    start = (long)memory.Size;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(origin));
            }

            //start is never negative, so -start cannot overflow
            if (offset < -start)
                throw new IOException(Resource.Exception_StreamSeekBeforeBegin);

            if (offset > long.MaxValue - start)
                throw new ArgumentOutOfRangeException(nameof(offset));

            _currentPosition = start + offset;

            return _currentPosition;
        }

        /// <inheritdoc/>
        /// <exception cref="NotSupportedException">Always, the stream cannot be resized.</exception>
        public override void SetLength(long value) => throw new NotSupportedException(Resource.Exception_StreamCannotBeExpanded);


        private int ReadCore(Span<byte> destination)
        {
            var memory = GetMemory();
            var size = (long)memory.Size;

            if (destination.Length == 0 || _currentPosition >= size)
                return 0;

            var result = (int)Math.Min(size - _currentPosition, destination.Length);

            memory.ToSpanOfBytes((ulong)_currentPosition, result).CopyTo(destination);

            _currentPosition += result;

            return result;
        }

        private void WriteCore(ReadOnlySpan<byte> source)
        {
            var memory = GetMemory();
            var size = (long)memory.Size;

            if (source.Length == 0)
                return;

            //the stream cannot be expanded, and Stream.Write has to write everything or throw
            if (_currentPosition > size || source.Length > size - _currentPosition)
                throw new NotSupportedException(Resource.Exception_StreamCannotBeExpanded);

            source.CopyTo(memory.ToSpanOfBytes((ulong)_currentPosition, source.Length));

            _currentPosition += source.Length;
        }

        //=========================================================================//
        //HELPERS

        /// <summary>
        /// Returns the memory if neither the stream nor the memory is disposed.
        /// </summary>
        /// <remarks>
        /// Reads the field once, so a concurrent dispose cannot cause <see cref="NullReferenceException"/>.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        private IUnmanagedMemory GetMemory()
        {
            ThrowIfDisposed();

            var memory = _object;

            if (memory == null)
                throw new ObjectDisposedException(ToString(), Resource.Exception_ThisObjectIsDisposed);

            ArgumentsGuard.ThrowIfDisposed(memory, nameof(memory));

            return memory;
        }

        /// <summary>
        /// Checks arguments of <see cref="Read(byte[], int, int)"/> and <see cref="Write(byte[], int, int)"/>.
        /// </summary>
        private static void ThrowIfBufferIsInvalid(byte[] buffer, int offset, int count)
        {
            ArgumentsGuard.ThrowIfNull(buffer, nameof(buffer));
            NumericGuard.ThrowIfLessZero(offset, nameof(offset));
            NumericGuard.ThrowIfLessZero(count, nameof(count));

            //compares counts instead of sums, so nothing can overflow
            if (count > buffer.Length - offset)
                throw new ArgumentOutOfRangeException(nameof(count));
        }

        /// <summary>
        /// Helper method that throws <see cref="ObjectDisposedException"/> if this object is disposed.
        /// </summary>
        /// <exception cref="ObjectDisposedException"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
#if NETCOREAPP
        [StackTraceHidden]
#endif
        private void ThrowIfDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(ToString(), Resource.Exception_ThisObjectIsDisposed);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Disposing logic is invoked only once, even if the method is called concurrently or recursively.
        /// <br/>The memory is disposed only by manual dispose and only if leaveOpen is false.
        /// </remarks>
        protected override void Dispose(bool disposing)
        {
            if (Interlocked.Exchange(ref _isDisposing, 1) != 0)
                return;

            IsDisposed = true;

            var memory = _object;

            _object = null;

            try
            {
                if (disposing && !_leaveOpen)
                    memory?.Dispose();
            }
            finally
            {
                base.Dispose(disposing);
            }
        }
    }
}
