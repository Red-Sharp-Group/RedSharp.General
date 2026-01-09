using System;

namespace RedSharp.General.Models
{
    /// <summary>
    /// Information about disposing process
    /// </summary>
    public class DisposeEventArgs : EventArgs
    {
        /// <summary>
        /// The cached result with the <see cref="IsManual"/> true
        /// </summary>
        public static readonly DisposeEventArgs Manually = new DisposeEventArgs(true);

        /// <summary>
        /// The cached result with the <see cref="IsManual"/> false
        /// </summary>
        public static readonly DisposeEventArgs Finalized = new DisposeEventArgs(false);

        public DisposeEventArgs(bool isManual)
        {
            IsManual = isManual;
        }

        /// <summary>
        /// True if <see cref="IDisposable.Dispose"/> was invoked manually, not by a finalizer
        /// </summary>
        public bool IsManual { get; }
    }
}
