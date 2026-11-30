using System;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;

namespace RedSharp.General.Unmanaged.Helpers
{
    /// <summary>
    /// Shortcuts to create wrappers over the shared memory.
    /// </summary>
    /// <remarks>
    /// The result wrapper owns the <see cref="SharedMemoryMapping"/> and unmaps it on dispose.
    /// <br/>The <see cref="SharedMemoryObject"/> is returned separately and has to be disposed by the caller:
    /// it can be needed longer than the wrapper (for example, to create other mappings or to check <see cref="SharedMemoryObject.IsCreator"/>).
    /// </remarks>
    public static unsafe class SharedMemory
    {
        /// <summary>
        /// Creates a random name that fits all platforms (macOS allows only 31 characters).
        /// </summary>
        private static string CreateDefaultName() => "rs_" + Guid.NewGuid().ToString("N").Substring(0, 16);

        /// <summary>
        /// Creates the mapping and the wrapper over it, on failure releases everything that was created.
        /// </summary>
        private static TWrapper CreateWrapper<TWrapper>(string name, uint size, out SharedMemoryObject @object, Func<SharedMemoryMapping, TWrapper> createWrapper)
        {
            @object = new SharedMemoryObject(name, size);

            SharedMemoryMapping mapping = null;

            try
            {
                mapping = new SharedMemoryMapping(@object);

                return createWrapper(mapping);
            }
            catch
            {
                mapping?.Dispose();
                @object.Dispose();

                @object = null;

                throw;
            }
        }

        /// <summary>
        /// Creates or opens the shared memory object and the buffer over it.
        /// </summary>
        /// <remarks>
        /// <inheritdoc cref="SharedMemory" path="/remarks/node()"/>
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">If length is less or equal zero.</exception>
        /// <exception cref="OverflowException">If the size of the buffer is bigger than <see cref="uint.MaxValue"/>.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static UnmanagedBuffer<TItem> CreateBuffer<TItem>(string name, int length, out SharedMemoryObject @object) where TItem : unmanaged
        {
            NumericGuard.ThrowIfLessOrEqualZero(length, nameof(length));

            //the capacity is uint, so a bigger size throws OverflowException
            var size = checked((uint)((ulong)length * (ulong)sizeof(TItem)));

            return CreateWrapper(name, size, out @object, mapping => new UnmanagedBuffer<TItem>(mapping, length, makeCopy: false, leaveOpen: false));
        }

        /// <inheritdoc cref="CreateBuffer{TItem}(string, int, out SharedMemoryObject)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static UnmanagedBuffer<TItem> CreateBuffer<TItem>(int length, out SharedMemoryObject @object) where TItem : unmanaged
        {
            return CreateBuffer<TItem>(CreateDefaultName(), length, out @object);
        }

        /// <summary>
        /// Creates or opens the shared memory object and the structure wrapper over it.
        /// </summary>
        /// <remarks>
        /// <inheritdoc cref="SharedMemory" path="/remarks/node()"/>
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static UnmanagedStructureWrapper<TItem> CreateStructureWrapper<TItem>(string name, out SharedMemoryObject @object) where TItem : unmanaged
        {
            var size = (uint)sizeof(TItem);

            return CreateWrapper(name, size, out @object, mapping => new UnmanagedStructureWrapper<TItem>(mapping, makeCopy: false, leaveOpen: false));
        }

        /// <inheritdoc cref="CreateStructureWrapper{TItem}(string, out SharedMemoryObject)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static UnmanagedStructureWrapper<TItem> CreateStructureWrapper<TItem>(out SharedMemoryObject @object) where TItem : unmanaged
        {
            return CreateStructureWrapper<TItem>(CreateDefaultName(), out @object);
        }
    }
}
