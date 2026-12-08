# Changelog

## 0.2.1

### Changed
- `EnumerableStreamWrapper` inherits `DisposableBaseSlim`. It holds no unmanaged resources, so no finalizer.

## 0.2.0

### Breaking
- `Table`: header and record indexers by name are gone. Use `Get`, `Set` and `TryGet`. Indexers take positions only.
- `Table`: `TryGetRecord` became `TryGet`, record `IndexOf` became `IndexOfKey`. Header classes are `ColumnsHeader` and `RowsHeader`.
- `EnumerableStreamWrapper`: `isStreamOwner` became `leaveOpen`. By default the wrapper still disposes the stream. `bufferSize` defaults to `DefaultBufferSize` (4096).
- `StreamEnumerableWrapper`: `Length` throws `NotSupportedException`. It used to enumerate the whole source to count it.
- `DoubleComparer`: `ApproximationValue` became `Step`. Added `GridRounding`.
- `ComparerBase` constructor is protected.

### Added
- `ITableRecord.IsRemoved`. A removed record is detached and throws if you keep using it.
- `Table` enumerators throw if the table changes during enumeration.
- `BinaryArray` implements `IReadOnlyList<byte>`.
- `HybridDictionary` implements `IReadOnlyDictionary`.
- `WeakRefCollection.ForcedCheckItemsAlive`.
- `StreamEnumerableWrapper` implements `IIndicateObjectDisposed`, overrides `ReadByte` and `Read(Span)`, and disposes its enumerator.
- `EnumerableStreamWrapper` remembers the start position. A non-seekable stream can be enumerated once, the second try throws.

### Fixed
- `Table`: out-of-range checks on positional access, broken re-indexing after insert and remove, overflow on growth.
- `HybridDictionary`: `Contains` and `Remove` for a key-value pair compared only the key.
- `StreamEnumerableWrapper.Read` checked `offset` and `count` wrong.
- `EnumerableStreamWrapper`: disposing and the async enumerator.
- Lots of small collection bugs. Exception messages were moved to resources.

### Other
- XML documentation is shipped in the package.
- Package readme, description and tags.
- Project properties and license were updated.

## 0.1.0.5

### Other
- Version bump only, no code changes.

## 0.1.0.4

### Added
- The whole project and all its source code were added to git.
