using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using RedSharp.General.Interfaces;
using RedSharp.General.Properties;

namespace RedSharp.General.Abstracts
{
    /// <summary>
    /// The base implementation of the Dispose pattern WITHOUT a finalizer.
    /// </summary>
    /// <remarks>
    /// Use it when the class does not own unmanaged resources directly:
    /// it holds only managed objects (streams, sockets, <see cref="System.Runtime.InteropServices.SafeHandle"/> and so on),
    /// which have their own finalization.
    /// <br/>An object without a finalizer is cheaper: it is not registered in the finalization queue
    /// and is collected in the first garbage collection after it becomes unreachable.
    /// <br/>If <see cref="Dispose"/> is not called, <see cref="InternalDispose"/> is never called either,
    /// so <c>manual</c> is always true here.
    /// <br/>If the class owns unmanaged resources directly (pointers, handles as <see cref="IntPtr"/>), use <see cref="DisposableBase"/>.
    /// </remarks>
    public abstract class DisposableBaseSlim : IDisposable, IIndicateObjectDisposed
    {
        /// <summary>
        /// Treat the int as bool: 0 - alive, 1 - disposing has been started (by <see cref="Dispose"/> or by finalizer).
        /// </summary>
        private int _isDisposing;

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
        private protected bool TryBeginDispose() => Interlocked.Exchange(ref _isDisposing, 1) == 0;

        /// <summary>
        /// Special method that guarantees that dispose will not throw an exception in finalizer.
        /// </summary>
        /// <remarks>
        /// Do not change the method signature.
        /// </remarks>
        private protected virtual void SafeDispose(bool manual)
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
        /// <remarks>
        /// Called only once. Exceptions are caught and written to <see cref="Trace"/>,
        /// <see cref="IsDisposed"/> becomes true anyway.
        /// </remarks>
        /// <param name="manual">
        /// True if <see cref="Dispose"/> was called, false if the finalizer of <see cref="DisposableBase"/> did it.
        /// <br/>When false, do not touch other managed objects: they can be already finalized.
        /// </param>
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
