using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using RedSharp.General.Abstracts;
using RedSharp.General.Unmanaged.Helpers;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged.Abstracts
{
    public abstract class UnmanagedHandleBase : DisposableBase, IUnmanagedHandle
    {
        /// <inheritdoc/>
        public bool IsHandleOwner { get; private set; }

        /// <inheritdoc/>
        public IntPtr UnsafeHandle { get; private set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
#if NETCOREAPP
        [StackTraceHidden]
#endif
        private void ThrowIfInitialized()
        {
            if (UnsafeHandle != IntPtr.Zero)
                throw new Exception(Resource.Exception_AlreadyHasHandle);
        }

        /// <summary>
        /// Sets handle internally.
        /// Can be invoked only once.
        /// </summary>
        /// <param name="handle">The handle, cannot be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="isOwner">
        /// True if the object owns the handle and <see cref="FreeHandle"/> has to be called on dispose.
        /// <br/>Becomes the value of <see cref="IsHandleOwner"/>.
        /// </param>
        /// <exception cref="Exception">If was initialized before.</exception>
        /// <exception cref="ObjectDisposedException"/>
        protected void SetHandle(IntPtr handle, bool isOwner)
        {
            ThrowIfDisposed();
            ThrowIfInitialized();

            UnmanagedGuard.ThrowIfNull(handle, nameof(handle));

            UnsafeHandle = handle;
            IsHandleOwner = isOwner;
        }

        /// <summary>
        /// Has to frees created handle.
        /// Algorithm guarantees that the handle is not <see cref="IntPtr.Zero"/>
        /// and the object is the owner of the handle (<see cref="IsHandleOwner"/> is true).
        /// </summary>
        protected abstract void FreeHandle(IntPtr handle);

        protected override void InternalDispose(bool manual)
        {
            if (UnsafeHandle != IntPtr.Zero && IsHandleOwner)
                FreeHandle(UnsafeHandle);

            UnsafeHandle = IntPtr.Zero;

            base.InternalDispose(manual);
        }
    }
}
