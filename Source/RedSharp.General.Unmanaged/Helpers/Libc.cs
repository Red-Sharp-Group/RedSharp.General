using System;
using System.Runtime.InteropServices;

namespace RedSharp.General.Unmanaged.Helpers
{
#if NETCOREAPP
    /// <summary>
    /// POSIX functions from the standard C library.
    /// </summary>
    /// <remarks>
    /// Functions return -1 on failure (<see cref="MMap"/> returns <see cref="MAP_FAILED"/>),
    /// the error code can be received with <see cref="Marshal.GetLastPInvokeError"/>
    /// and the error message with <see cref="Marshal.GetPInvokeErrorMessage(int)"/>
    /// </remarks>
    public static partial class Libc
    {
        public const string LibraryName = "libc";

        // Values from Linux "fcntl.h" (written there in octal).
        public const int Linux_O_CREAT = 0x40; //0100 in octal
        public const int Linux_O_EXCL = 0x80; //0200 in octal

        // Values from macOS "sys/fcntl.h".
        public const int MacOS_O_CREAT = 0x200;
        public const int MacOS_O_EXCL = 0x800;

        public static readonly int O_CREAT;
        public static readonly int O_EXCL;

        /// <summary>
        /// True if the process runs on macOS with arm64 ABI (Apple Silicon without Rosetta).
        /// </summary>
        /// <remarks>
        /// Checks <see cref="RuntimeInformation.ProcessArchitecture"/>, not the OS one:
        /// under Rosetta 2 the process uses x64 ABI and variadic functions work as usual.
        /// </remarks>
        public static readonly bool IsAppleArm64;

        //=========================================================================//
        //COMMON CONSTANTS (the same values on Linux and macOS)

        public const int O_RDWR = 0x02;

        public const int PROT_READ = 0x1;
        public const int PROT_WRITE = 0x2;
        public const int MAP_SHARED = 0x01;

        public static readonly nint MAP_FAILED = -1;

        //errno values
        public const int ENOENT = 2;
        public const int EEXIST = 17;

        /// <summary>
        /// macOS limit for shm_open names (PSHMNAMLEN).
        /// </summary>
        public const int MacOS_ShmNameMaxLength = 31;

        //Permission bits for mode_t, in C they are written in octal: 0400, 0200, ...
        //Every octal digit is 3 bits: read (4), write (2), execute (1) for user, group and others.

        public const uint S_IRUSR = 0b100_000_000;//0400 in octal - read by owner
        public const uint S_IWUSR = 0b010_000_000;//0200 in octal - write by owner
        public const uint S_IRGRP = 0b000_100_000;//0040 in octal - read by group
        public const uint S_IWGRP = 0b000_010_000;//0020 in octal - write by group
        public const uint S_IROTH = 0b000_000_100;//0004 in octal - read by others
        public const uint S_IWOTH = 0b000_000_010;//0002 in octal - write by others

        static Libc()
        {
            if (OperatingSystem.IsMacOS())
            {
                O_CREAT = MacOS_O_CREAT;
                O_EXCL = MacOS_O_EXCL;
            }
            else
            {
                O_CREAT = Linux_O_CREAT;
                O_EXCL = Linux_O_EXCL;
            }

            IsAppleArm64 = OperatingSystem.IsMacOS() &&
                           RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        }

        //=========================================================================//
        //FUNCTIONS

        /// <summary>
        /// int shm_open(const char *name, int oflag, mode_t mode);
        /// </summary>
        /// <remarks>
        /// On macOS the function is variadic: int shm_open(const char *name, int oflag, ...);
        /// <br/>On Apple Silicon (arm64) variadic arguments are passed on the stack, so <paramref name="mode"/> may be read incorrectly.
        /// <br/>Use <see cref="ShmOpenPortable"/> if the code can be executed on macOS.
        /// </remarks>
        [LibraryImport(LibraryName, EntryPoint = "shm_open", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int ShmOpen(string name, int oflag, uint mode);

        /// <summary>
        /// int shm_open(const char *name, int oflag, ...); - special declaration for macOS arm64.
        /// </summary>
        /// <remarks>
        /// Apple arm64 ABI passes all variadic arguments on the stack (8 bytes per argument),
        /// while P/Invoke always passes the first 8 integer arguments in registers x0-x7.
        /// <br/>So 6 unused arguments fill registers x2-x7, and <paramref name="mode"/> becomes the 9th argument,
        /// that goes to the first stack slot [sp+0] - exactly where va_arg reads the first variadic argument.
        /// <br/><paramref name="mode"/> is declared as <see cref="nint"/> to occupy the whole 8-byte slot.
        /// <br/>DO NOT USE ON OTHER PLATFORMS: there <paramref name="mode"/> will be ignored.
        /// </remarks>
        [LibraryImport(LibraryName, EntryPoint = "shm_open", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int ShmOpenAppleArm64(string name,
                                                    int oflag,
                                                    nint unusedX2,
                                                    nint unusedX3,
                                                    nint unusedX4,
                                                    nint unusedX5,
                                                    nint unusedX6,
                                                    nint unusedX7,
                                                    nint mode);

        /// <summary>
        /// Calls <see cref="ShmOpenAppleArm64"/> on macOS arm64 and <see cref="ShmOpen"/> on all other platforms.
        /// </summary>
        /// <remarks>
        /// The error code is still available via <see cref="Marshal.GetLastPInvokeError"/> after the call.
        /// </remarks>
        public static int ShmOpenPortable(string name, int oflag, uint mode)
        {
            if (IsAppleArm64)
                return ShmOpenAppleArm64(name, oflag, 0, 0, 0, 0, 0, 0, (nint)mode);
            else
                return ShmOpen(name, oflag, mode);
        }

        /// <summary>
        /// int shm_unlink(const char *name);
        /// </summary>
        [LibraryImport(LibraryName, EntryPoint = "shm_unlink", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int ShmUnlink(string name);

        /// <summary>
        /// int ftruncate(int fd, off_t length);
        /// </summary>
        [LibraryImport(LibraryName, EntryPoint = "ftruncate", SetLastError = true)]
        public static partial int FTruncate(int descriptor, long length);

        /// <summary>
        /// void *mmap(void *addr, size_t length, int prot, int flags, int fd, off_t offset);
        /// </summary>
        /// <returns>The pointer to the mapped memory or <see cref="MAP_FAILED"/>.</returns>
        [LibraryImport(LibraryName, EntryPoint = "mmap", SetLastError = true)]
        public static partial nint MMap(nint addr, nuint length, int prot, int flags, int descriptor, long offset);

        /// <summary>
        /// int munmap(void *addr, size_t length);
        /// </summary>
        [LibraryImport(LibraryName, EntryPoint = "munmap", SetLastError = true)]
        public static partial int MUnmap(nint addr, nuint length);

        /// <summary>
        /// int close(int fd);
        /// </summary>
        [LibraryImport(LibraryName, EntryPoint = "close", SetLastError = true)]
        public static partial int Close(int descriptor);
    }
#endif
}
