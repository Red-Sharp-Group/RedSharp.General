using System;
using RedSharp.General.Helpers;
using RedSharp.General.Interfaces;
using RedSharp.General.Models;

namespace RedSharp.General.Abstracts
{
    public abstract class NotifyingDisposableBase : DisposableBase, INotifyObjectDisposing, INotifyObjectDisposed
    {
        /// <inheritdoc/>
        public event EventHandler<DisposeEventArgs> Disposing;

        /// <inheritdoc/>
        public event EventHandler<DisposeEventArgs> Disposed;

        /// <inheritdoc/>
        protected internal override void SafeDispose(bool manual)
        {
            Disposing.InvokeSafe(this, manual ? DisposeEventArgs.Manually : DisposeEventArgs.Finalized);

            base.SafeDispose(manual);

            Disposed.InvokeSafe(this, manual ? DisposeEventArgs.Manually : DisposeEventArgs.Finalized);
        }
    }
}
