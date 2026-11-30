namespace RedSharp.General.Unmanaged.Enums
{
    /// <summary>
    /// Defines how <see cref="SharedMemoryObject"/> opens the object.
    /// </summary>
    public enum SharedMemoryMode
    {
        /// <summary>
        /// Creates a new object, throws if the object with the same name exists.
        /// </summary>
        CreateNew,

        /// <summary>
        /// Opens an existing object, throws if it does not exist or is smaller than requested.
        /// </summary>
        OpenExisting,

        /// <summary>
        /// Opens an existing object or creates a new one.
        /// </summary>
        OpenOrCreate,
    }
}
