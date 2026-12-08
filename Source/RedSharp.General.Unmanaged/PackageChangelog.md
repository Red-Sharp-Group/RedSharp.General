# Changelog

## 0.2.1

### Other
- XML doc fixes: `Reallocate` pointer parameter, `UnmanagedDebug` crefs, the `SharedMemoryObject` name length note.

## 0.2.0

### Breaking
- `UnmanagedMemoryWrapperBase` is abstract now, as it should have been.
- `UnmanagedHandleBase.SetHandle` takes `isOwner`.
- `UnmanagedList` constructor parameter is `capacity` now, not `length`.
- `SharedMemoryMapping` inherits `UnmanagedHandleBase`.
- `Kernel32` and `Libc` are rewritten. Some constants and signatures changed.

### Added
- `leaveOpen` on wrappers: `UnmanagedBuffer`, `UnmanagedStructureWrapper` and the base classes.
- `SharedMemoryMode` and `SharedMemoryObject.Mode` / `IsCreator`: you choose to create, open, or either.
- `UnmanagedBuffer` implements `IReadOnlyList`.
- `UnmanagedList.Capacity`, `ToSpanOfItems`.
- `UnmanagedStreamWrapper`: seeking, `ReadByte`, `WriteByte`, span overloads.

### Fixed
- Critical native memory management issues.
- Shared memory on Linux and macOS: flags, permissions, name checks, mapping errors, Apple ARM64 `shm_open`.
- Pointer bound checks could overflow.
- `UnmanagedLinq`: empty sequences and list capacity.

### Other
- Unit tests.
- XML documentation is shipped in the package.
- Package readme, description and tags.
- Project properties and license were updated.

## 0.1.0.5

### Other
- Version bump only, no code changes.

## 0.1.0.4

### Added
- The whole project and all its source code were added to git.
