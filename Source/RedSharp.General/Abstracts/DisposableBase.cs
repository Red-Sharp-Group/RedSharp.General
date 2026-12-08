namespace RedSharp.General.Abstracts
{
    /// <summary>
    /// The base implementation of the Dispose pattern WITH a finalizer.
    /// </summary>
    /// <remarks>
    /// Use it when the class owns unmanaged resources directly: pointers, handles as <see cref="System.IntPtr"/>, native memory.
    /// <br/>If <see cref="DisposableBaseSlim.Dispose"/> is not called, the finalizer calls
    /// <see cref="DisposableBaseSlim.InternalDispose"/> with <c>manual</c> false: release only unmanaged resources then,
    /// other managed objects can be already finalized.
    /// <br/>The finalizer has a price: the object is registered in the finalization queue on creation,
    /// and if it is not disposed, it survives one more garbage collection. <see cref="DisposableBaseSlim.Dispose"/> removes it from the queue.
    /// <br/>If the class holds only managed objects, use <see cref="DisposableBaseSlim"/>.
    /// </remarks>
    public abstract class DisposableBase : DisposableBaseSlim
    {
        ~DisposableBase()
        {
            if (TryBeginDispose())
                SafeDispose(false);
        }
    }
}
