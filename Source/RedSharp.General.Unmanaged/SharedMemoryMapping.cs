using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Helpers;
using RedSharp.General.Unmanaged.Interfaces;
using RedSharp.General.Unmanaged.Properties;

namespace RedSharp.General.Unmanaged
{
    /// <summary>
    /// The view of the <see cref="SharedMemoryObject"/> in the address space of the current process.
    /// </summary>
    /// <remarks>
    /// The mapping owns the view and unmaps it on dispose.
    /// <br/>The view stays valid even if the <see cref="SharedMemoryObject"/> is disposed. 
    /// This is not a feature this is an expected behavior from the system itself.
    /// </remarks>
    public unsafe class SharedMemoryMapping : UnmanagedHandleBase, IUnmanagedMemory
    {
        /// <summary>
        /// Keeps the object alive while the view is used:
        /// on POSIX the creator removes the name (shm_unlink) in its finalizer,
        /// and then other processes cannot open the object anymore.
        /// </summary>
        private readonly SharedMemoryObject _owner;

        /// <exception cref="ArgumentNullException">If the object is null.</exception>
        /// <exception cref="ObjectDisposedException">If the object is disposed.</exception>
        /// <exception cref="Win32Exception">If the system call has failed.</exception>
        public SharedMemoryMapping(SharedMemoryObject owner)
        {
            ArgumentsGuard.ThrowIfNull(owner, nameof(owner));
            ArgumentsGuard.ThrowIfDisposed(owner, nameof(owner));

            _owner = owner;

            //the size is fixed on creation, munmap requires the same size as mmap
            Size = owner.Capacity;

            Initialize();
        }

        /// <inheritdoc/>
        public ulong Size { get; }

        private void Initialize()
        {
#if NETCOREAPP
            if (OperatingSystem.IsWindows())
            {
#endif
                //0 maps the whole section
                var pointer = Kernel32.MapViewOfFile(_owner.UnsafeHandle, Kernel32.FILE_MAP_ALL_ACCESS, 0, 0, UIntPtr.Zero);

                if (pointer == IntPtr.Zero)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                SetHandle(pointer, isOwner: true);
#if NETCOREAPP
            }
            else
            {
                var pointer = Libc.MMap(nint.Zero, (nuint)Size, Libc.PROT_READ | Libc.PROT_WRITE, Libc.MAP_SHARED, (int)_owner.UnsafeHandle, 0);

                if (pointer == Libc.MAP_FAILED)
                {
                    var error = Marshal.GetLastPInvokeError();

                    throw new Win32Exception(error, string.Format(Resource.Exception_PosixCannotMapSharedObject, Marshal.GetPInvokeErrorMessage(error)));
                }

                SetHandle(pointer, isOwner: true);
            }
#endif
        }

        //=========================================================================//
        //DISPOSING

        protected override void FreeHandle(IntPtr handle)
        {
#if NETCOREAPP
            if (OperatingSystem.IsWindows())
            {
#endif
                Kernel32.UnmapViewOfFile(handle);
#if NETCOREAPP
            }
            else
            {
                Libc.MUnmap(handle, (nuint)Size);
            }
#endif
        }
    }
}
