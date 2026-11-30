using System;
using System.Runtime.InteropServices;

namespace RedSharp.General.Unmanaged.Helpers
{
    public static partial class Kernel32
    {
        public const string LibraryName = "Kernel32.dll";

        public const uint PAGE_READWRITE = 0x04;
        public const uint FILE_MAP_ALL_ACCESS = 0xF001F;

        /// <summary>
        /// GetLastError value after <see cref="CreateFileMapping"/> if the object with the same name already exists.
        /// </summary>
        public const int ERROR_ALREADY_EXISTS = 183;

        /// <summary>
        /// Has to be passed to <see cref="CreateFileMapping"/> as hFile to create a mapping backed by the paging file.
        /// </summary>
        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

#if NETCOREAPP
        [LibraryImport(LibraryName, EntryPoint = "CreateFileMappingW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        public static partial IntPtr CreateFileMapping(IntPtr hFile,
                                                       IntPtr lpFileMappingAttributes,
                                                       uint flProtect,
                                                       uint dwMaximumSizeHigh,
                                                       uint dwMaximumSizeLow,
                                                       string lpName);

        [LibraryImport(LibraryName, EntryPoint = "OpenFileMappingW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        public static partial IntPtr OpenFileMapping(uint dwDesiredAccess,
                                                     [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle,
                                                     string lpName);

        /// <remarks>
        /// <paramref name="dwNumberOfBytesToMap"/> is SIZE_T, so it has to be pointer sized.
        /// </remarks>
        [LibraryImport(LibraryName, SetLastError = true)]
        public static partial IntPtr MapViewOfFile(IntPtr hFileMappingObject,
                                                   uint dwDesiredAccess,
                                                   uint dwFileOffsetHigh,
                                                   uint dwFileOffsetLow,
                                                   UIntPtr dwNumberOfBytesToMap);

        [LibraryImport(LibraryName, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool UnmapViewOfFile(IntPtr lpBaseAddress);

        [LibraryImport(LibraryName, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool CloseHandle(IntPtr handle);

#else
        [DllImport(LibraryName, SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateFileMapping(IntPtr hFile,
                                                      IntPtr lpFileMappingAttributes,
                                                      uint flProtect,
                                                      uint dwMaximumSizeHigh,
                                                      uint dwMaximumSizeLow,
                                                      string lpName);

        [DllImport(LibraryName, SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr OpenFileMapping(uint dwDesiredAccess,
                                                    [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle,
                                                    string lpName);

        /// <remarks>
        /// <paramref name="dwNumberOfBytesToMap"/> is SIZE_T, so it has to be pointer sized.
        /// </remarks>
        [DllImport(LibraryName, SetLastError = true)]
        public static extern IntPtr MapViewOfFile(IntPtr hFileMappingObject,
                                                  uint dwDesiredAccess,
                                                  uint dwFileOffsetHigh,
                                                  uint dwFileOffsetLow,
                                                  UIntPtr dwNumberOfBytesToMap);

        [DllImport(LibraryName, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnmapViewOfFile(IntPtr lpBaseAddress);

        [DllImport(LibraryName, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr handle);
#endif
    }
}
