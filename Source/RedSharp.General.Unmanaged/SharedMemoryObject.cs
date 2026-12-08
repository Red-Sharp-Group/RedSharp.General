using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using RedSharp.General.Helpers;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Enums;
using RedSharp.General.Unmanaged.Helpers;
using RedSharp.General.Unmanaged.Properties;

#if NETCOREAPP
using Microsoft.Win32.SafeHandles;
#endif

namespace RedSharp.General.Unmanaged
{
    public unsafe class SharedMemoryObject : UnmanagedHandleBase
    {
        /// <param name="name">
        /// The name of the object.
        /// <br/>On POSIX the name is converted to "/name" format, cannot contain other slashes
        /// and cannot be longer than 31 characters on macOS (<c>Libc.MacOS_ShmNameMaxLength</c>).
        /// </param>
        /// <param name="capacity">
        /// The size of the new object or the minimal size of the existing one.
        /// </param>
        /// <param name="mode">Defines how the object is opened.</param>
        /// <exception cref="ArgumentException">If the name is null, empty or invalid for the current platform.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the capacity is 0.</exception>
        /// <exception cref="Win32Exception">If the system call has failed.</exception>
        /// <exception cref="IOException">If the existing object is smaller than <paramref name="capacity"/>.</exception>
        public SharedMemoryObject(string name, uint capacity, SharedMemoryMode mode = SharedMemoryMode.OpenOrCreate)
        {
            ArgumentsGuard.ThrowIfNullOrEmpty(name, nameof(name));
            NumericGuard.ThrowIfEqualZero(capacity, nameof(capacity));

            Name = name;
            Capacity = capacity;
            Mode = mode;

            try
            {
#if NETCOREAPP
                if (OperatingSystem.IsWindows())
                {
#endif
                    InitializeWindows();
#if NETCOREAPP
                }
                else
                {
                    if (Name[0] != '/')
                        Name = '/' + Name;

                    InitializePosix();
                }
#endif
            }
            catch
            {
                //releases already created handle/descriptor, the finalizer will not do it again
                Dispose();

                throw;
            }
        }

        public string Name { get; }

        public uint Capacity { get; }

        public SharedMemoryMode Mode { get; }

        /// <summary>
        /// True if this instance created the shared memory object.
        /// </summary>
        /// <remarks>
        /// On POSIX only the creator removes the name (shm_unlink) on dispose.
        /// </remarks>
        public bool IsCreator { get; private set; }


        //=========================================================================//
        //WINDOWS

        private void InitializeWindows()
        {
            IntPtr handle;

            if (Mode == SharedMemoryMode.OpenExisting)
            {
                handle = Kernel32.OpenFileMapping(Kernel32.FILE_MAP_ALL_ACCESS, false, Name);

                if (handle == IntPtr.Zero)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                IsCreator = false;
            }
            else
            {
                handle = Kernel32.CreateFileMapping(Kernel32.INVALID_HANDLE_VALUE, IntPtr.Zero, Kernel32.PAGE_READWRITE, 0, Capacity, Name);

                //has to be read right after the call, even on success
                var error = Marshal.GetLastWin32Error();

                if (handle == IntPtr.Zero)
                    throw new Win32Exception(error);

                IsCreator = error != Kernel32.ERROR_ALREADY_EXISTS;

                if (!IsCreator && Mode == SharedMemoryMode.CreateNew)
                {
                    Kernel32.CloseHandle(handle);

                    throw new Win32Exception(error);
                }
            }

            SetHandle(handle, isOwner: true);

            if (!IsCreator)
                ThrowIfWindowsObjectIsTooSmall(handle);
        }

        /// <summary>
        /// Windows has no direct API for the section size,
        /// but <see cref="Kernel32.MapViewOfFile"/> fails if the requested view is bigger than the section.
        /// </summary>
        /// <remarks>
        /// The section size is rounded up to the page size, so the check is precise only up to a page.
        /// </remarks>
        private void ThrowIfWindowsObjectIsTooSmall(IntPtr handle)
        {
            var view = Kernel32.MapViewOfFile(handle, Kernel32.FILE_MAP_ALL_ACCESS, 0, 0, (UIntPtr)Capacity);

            if (view == IntPtr.Zero)
                throw new IOException(string.Format(Resource.Exception_SharedObjectIsTooSmall, Name, Capacity), new Win32Exception(Marshal.GetLastWin32Error()));

            Kernel32.UnmapViewOfFile(view);
        }

#if NETCOREAPP
        //=========================================================================//
        //POSIX

        /// <summary>
        /// 0666 in octal: read and write for owner, group and others
        /// </summary>
        private const uint PosixMode = Libc.S_IRUSR | Libc.S_IWUSR | Libc.S_IRGRP | Libc.S_IWGRP | Libc.S_IROTH | Libc.S_IWOTH;

        private void InitializePosix()
        {
            ThrowIfPosixNameIsInvalid();

            int descriptor;

            switch (Mode)
            {
                case SharedMemoryMode.CreateNew:
                    descriptor = OpenPosix(Libc.O_CREAT | Libc.O_EXCL | Libc.O_RDWR, true);
                    break;
                case SharedMemoryMode.OpenExisting:
                    descriptor = OpenPosix(Libc.O_RDWR, false);
                    break;
                default:
                    descriptor = OpenOrCreatePosix();
                    break;
            }

            SetHandle(descriptor, isOwner: true);

            if (IsCreator)
            {
                //only the creator sets the size, otherwise we can shrink the object used by other processes
                if (Libc.FTruncate(descriptor, Capacity) == -1)
                    throw CreatePosixException(Resource.Exception_PosixCannotTruncateSharedObject);
            }
            else
            {
                //fstat via .NET, because "struct stat" layout differs between Linux and macOS
                var length = RandomAccess.GetLength(new SafeFileHandle(descriptor, ownsHandle: false));

                if (length < Capacity)
                    throw new IOException(string.Format(Resource.Exception_SharedObjectIsTooSmall, Name, Capacity));
            }
        }

        /// <summary>
        /// First tries to create the object exclusively, so we know exactly whether we are the creator.
        /// </summary>
        private int OpenOrCreatePosix()
        {
            //the loop handles the race: the object can be removed between our two calls
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var descriptor = Libc.ShmOpenPortable(Name, Libc.O_CREAT | Libc.O_EXCL | Libc.O_RDWR, PosixMode);

                if (descriptor != -1)
                {
                    IsCreator = true;

                    return descriptor;
                }

                if (Marshal.GetLastPInvokeError() != Libc.EEXIST)
                    throw CreatePosixException(Resource.Exception_PosixCannotCreateSharedObject);

                descriptor = Libc.ShmOpenPortable(Name, Libc.O_RDWR, 0);

                if (descriptor != -1)
                {
                    IsCreator = false;

                    return descriptor;
                }

                if (Marshal.GetLastPInvokeError() != Libc.ENOENT)
                    throw CreatePosixException(Resource.Exception_PosixCannotCreateSharedObject);
            }

            throw CreatePosixException(Resource.Exception_PosixCannotCreateSharedObject);
        }

        private int OpenPosix(int flags, bool isCreator)
        {
            var descriptor = Libc.ShmOpenPortable(Name, flags, PosixMode);

            if (descriptor == -1)
                throw CreatePosixException(Resource.Exception_PosixCannotCreateSharedObject);

            IsCreator = isCreator;

            return descriptor;
        }

        private void ThrowIfPosixNameIsInvalid()
        {
            if (Name.IndexOf('/', 1) != -1)
                throw new ArgumentException(Resource.Exception_PosixSharedNameHasSlash, nameof(Name));

            if (OperatingSystem.IsMacOS() && Name.Length > Libc.MacOS_ShmNameMaxLength)
                throw new ArgumentException(string.Format(Resource.Exception_PosixSharedNameIsTooLong, Libc.MacOS_ShmNameMaxLength), nameof(Name));
        }

        /// <remarks>
        /// On Unix <see cref="Win32Exception"/> takes errno.
        /// </remarks>
        private static Exception CreatePosixException(string message)
        {
            var error = Marshal.GetLastPInvokeError();

            return new Win32Exception(error, string.Format(message, Marshal.GetPInvokeErrorMessage(error)));
        }
#endif

        //=========================================================================//
        //DISPOSING

        protected override void FreeHandle(IntPtr handle)
        {
#if NETCOREAPP
            if (OperatingSystem.IsWindows())
            {
#endif
                Kernel32.CloseHandle(handle);
#if NETCOREAPP
            }
            else
            {
                Libc.Close((int)handle);

                //only the creator removes the name, otherwise other processes lose the object
                if (IsCreator)
                    Libc.ShmUnlink(Name);
            }
#endif
        }
    }
}
