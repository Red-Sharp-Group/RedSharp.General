namespace RedSharp.General.Abstracts
{
    /// <summary>
    /// <see cref="DisposableBase"/> with events before and after disposing, WITH a finalizer.
    /// </summary>
    /// <remarks>
    /// If the object is disposed by the finalizer, the events are raised with <see cref="Models.DisposeEventArgs.IsManual"/> false
    /// and ON THE FINALIZER THREAD: keep such handlers short and do not touch other managed objects there.
    /// <br/>It is not a <see cref="DisposableBase"/> (one class cannot have two bases),
    /// check <see cref="Interfaces.IIndicateObjectDisposed"/> or <see cref="System.IDisposable"/> instead of the type.
    /// <br/>See <see cref="DisposableBase"/> and <see cref="NotifyingDisposableBaseSlim"/> to choose between the two.
    /// </remarks>
    public abstract class NotifyingDisposableBase : NotifyingDisposableBaseSlim
    {
        ~NotifyingDisposableBase()
        {
            if (TryBeginDispose())
                SafeDispose(false);
        }
    }
}
