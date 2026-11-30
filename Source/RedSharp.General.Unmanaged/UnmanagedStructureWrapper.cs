using System;
using RedSharp.General.Unmanaged.Abstracts;
using RedSharp.General.Unmanaged.Interfaces;

namespace RedSharp.General.Unmanaged
{
    /// <summary>
    /// Simple wrapper to manage a native structure
    /// or create it in the managed environment.
    /// </summary>
    /// <remarks>
    /// <inheritdoc cref="UnmanagedStructureWrapperBase{TStructure}" path="/remarks/node()"/>
    /// </remarks>
    public unsafe class UnmanagedStructureWrapper<TStructure> : UnmanagedStructureWrapperBase<TStructure> where TStructure : unmanaged
    {
        /// <summary>
        /// Allocates a zeroed piece of memory just in size of the structure.
        /// </summary>
        public UnmanagedStructureWrapper() : this((ulong)sizeof(TStructure))
        { }

        /// <summary>
        /// Allocates a zeroed piece of memory in the given size.
        /// </summary>
        /// <remarks>
        /// Size must be equal or more than size of the structure.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">If size is less than size of the structure.</exception>
        public UnmanagedStructureWrapper(ulong size)
        {
            Initialize(size);
        }

        /// <summary>
        /// Sets or makes a copy of the structure by given pointer.
        /// </summary>
        /// <remarks>
        /// <br/> This is a pretty UNSAFE constructor. Think twice before using it.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If pointer is null.</exception>
        public UnmanagedStructureWrapper(IntPtr pointer, bool makeCopy = true) : this(pointer, (ulong)sizeof(TStructure), makeCopy)
        { }

        /// <summary>
        /// Sets or makes a copy of the structure by given pointer.
        /// </summary>
        /// <remarks>
        /// Size must be equal or more than size of the structure.
        /// <br/> This is a pretty UNSAFE constructor. Think twice before using it.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If pointer is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If size is less than size of the structure.</exception>
        public UnmanagedStructureWrapper(IntPtr pointer, ulong size, bool makeCopy = true)
        {
            Initialize(pointer, size, makeCopy);
        }

        /// <summary>
        /// Creates a new wrapper based on the input native structure with zero offset and default size.
        /// </summary>
        /// <remarks>
        /// <inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/remarks/node()"/>
        /// </remarks>
        /// <param name="basic"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='basic']/node()"/></param>
        /// <param name="makeCopy"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='makeCopy']/node()"/></param>
        /// <param name="leaveOpen"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='leaveOpen']/node()"/></param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If new structure is outside of the basic structure.</exception>
        public UnmanagedStructureWrapper(IUnmanagedMemory basic, bool makeCopy = true, bool leaveOpen = true)
            : this(basic, 0, (ulong)sizeof(TStructure), makeCopy, leaveOpen)
        { }

        /// <summary>
        /// Creates a new wrapper based on the input native structure with zero offset and desired size.
        /// </summary>
        /// <remarks>
        /// <inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/remarks/node()"/>
        /// </remarks>
        /// <param name="basic"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='basic']/node()"/></param>
        /// <param name="size"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='size']/node()"/></param>
        /// <param name="makeCopy"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='makeCopy']/node()"/></param>
        /// <param name="leaveOpen"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='leaveOpen']/node()"/></param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If size is less than size of the structure or new structure is outside of the basic structure.</exception>
        public UnmanagedStructureWrapper(IUnmanagedMemory basic, ulong size, bool makeCopy = true, bool leaveOpen = true)
            : this(basic, 0, size, makeCopy, leaveOpen)
        { }

        /// <summary>
        /// Creates a new wrapper based on the input native structure with desired offset and size.
        /// </summary>
        /// <remarks>
        /// <inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/remarks/node()"/>
        /// </remarks>
        /// <param name="basic"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='basic']/node()"/></param>
        /// <param name="offset"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='offset']/node()"/></param>
        /// <param name="size"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='size']/node()"/></param>
        /// <param name="makeCopy"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='makeCopy']/node()"/></param>
        /// <param name="leaveOpen"><inheritdoc cref="UnmanagedMemoryWrapperBase.Initialize(IUnmanagedMemory, ulong, ulong, bool, bool)" path="/param[@name='leaveOpen']/node()"/></param>
        /// <exception cref="ArgumentNullException">If the input structure is null.</exception>
        /// <exception cref="ObjectDisposedException">If the input structure is disposed.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If size is less than size of the structure or new structure is outside of the basic structure.</exception>
        public UnmanagedStructureWrapper(IUnmanagedMemory basic, ulong offset, ulong size, bool makeCopy = true, bool leaveOpen = true)
        {
            Initialize(basic, offset, size, makeCopy, leaveOpen);
        }

        /// <summary>
        /// Dereferenced pointer passed by ref.
        /// </summary>
        /// <remarks>
        /// I don't really know how it works, but it works without creation a copy of a structure on the stack.
        /// <br/>The ref points directly to the unmanaged memory and becomes INVALID after <see cref="IDisposable.Dispose"/>:
        /// the disposed check happens only when the ref is taken, so do not keep it longer than needed.
        /// </remarks>
        /// <exception cref="ObjectDisposedException"/>
        public ref TStructure Value
        {
            get
            {
                ThrowIfDisposed();

                return ref InternalValue;
            }
        }
    }
}
