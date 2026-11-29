using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using RedSharp.General.Interfaces;
using RedSharp.General.Properties;

namespace RedSharp.General.Abstracts
{
    public class DisposableBase : IDisposable, IIndicateObjectDisposed
    {
        /// <summary>
        /// Threat the int as bool: 0 - alive, 1 - disposing has been started (by <see cref="Dispose"/> or by finalizer).
        /// </summary>
        private int _isDisposing;

        ~DisposableBase()
        {
            if (TryBeginDispose())
                SafeDispose(false);
        }

        /// <inheritdoc/>
        public virtual bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        /// <remarks>
        /// Disposing logic is invoked only once, even if the method is called concurrently or recursively.
        /// <br/>Overridden <see cref="IsDisposed"/> does not affect this method: the object always releases its own resources.
        /// </remarks>
        public void Dispose()
        {
            if (!TryBeginDispose())
                return;

            SafeDispose(true);

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Atomically marks the object as being disposed.
        /// Returns false if disposing has already been started.
        /// </summary>
        private bool TryBeginDispose() => Interlocked.Exchange(ref _isDisposing, 1) == 0;

        /// <summary>
        /// Special private method that guaranties that dispose will not throw an exception in finalizer.
        /// </summary>
        /// <remarks>
        /// Do not change the method signature.
        /// </remarks>
        protected internal virtual void SafeDispose(bool manual)
        {
            try
            {
                InternalDispose(manual);
            }
            catch (Exception exception)
            {
                Trace.WriteLine(exception.Message);
                Trace.WriteLine(exception.StackTrace);
            }

            IsDisposed = true;
        }

        /// <summary>
        /// Override this method to define disposing logic.
        /// </summary>
        protected virtual void InternalDispose(bool manual)
        { }

        /// <summary>
        /// Helper method that throws <see cref="ObjectDisposedException"/> if this object is disposed.
        /// </summary>
        /// <exception cref="ObjectDisposedException"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
#if NETCOREAPP
        [StackTraceHidden]
#endif
        protected virtual void ThrowIfDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(ToString(), Resource.Exception_ThisObjectIsDisposed);
        }
    }
}
