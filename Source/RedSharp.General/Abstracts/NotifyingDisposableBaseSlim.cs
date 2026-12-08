using System;
using RedSharp.General.Helpers;
using RedSharp.General.Interfaces;
using RedSharp.General.Models;

namespace RedSharp.General.Abstracts
{
    /// <summary>
    /// <see cref="DisposableBaseSlim"/> with events before and after disposing, WITHOUT a finalizer.
    /// </summary>
    /// <remarks>
    /// The events are raised only by <see cref="DisposableBaseSlim.Dispose"/>, so <see cref="DisposeEventArgs.IsManual"/> is always true here.
    /// <br/>Exceptions in subscribers are caught and written to <see cref="System.Diagnostics.Trace"/>, they do not stop disposing.
    /// <br/>See <see cref="DisposableBaseSlim"/> and <see cref="NotifyingDisposableBase"/> to choose between the two.
    /// </remarks>
    public abstract class NotifyingDisposableBaseSlim : DisposableBaseSlim, INotifyObjectDisposing, INotifyObjectDisposed
    {
        /// <inheritdoc/>
        /// <remarks>
        /// <see cref="DisposableBaseSlim.IsDisposed"/> is still false in the handlers.
        /// </remarks>
        public event EventHandler<DisposeEventArgs> Disposing;

        /// <inheritdoc/>
        /// <remarks>
        /// <see cref="DisposableBaseSlim.IsDisposed"/> is already true in the handlers.
        /// </remarks>
        public event EventHandler<DisposeEventArgs> Disposed;

        /// <inheritdoc/>
        private protected override void SafeDispose(bool manual)
        {
            Disposing.InvokeSafe(this, manual ? DisposeEventArgs.Manually : DisposeEventArgs.Finalized);

            base.SafeDispose(manual);

            Disposed.InvokeSafe(this, manual ? DisposeEventArgs.Manually : DisposeEventArgs.Finalized);
        }
    }
}
