# Changelog

## 0.2.1

### Breaking
- `DisposableBase` is abstract now. It was always meant to be.
- `SafeDispose` is `private protected` now. It had the wrong access modifier and was never meant to be visible outside the library. Override `InternalDispose` instead.
- `NotifyingDisposableBase` now inherits `NotifyingDisposableBaseSlim`, not `DisposableBase`. It still has the finalizer.

### Added
- `DisposableBaseSlim`: the same dispose-once logic, no finalizer. Use it when the class holds only managed resources.
- `NotifyingDisposableBaseSlim`: the same, with `Disposing` and `Disposed` events.
- XML docs for all dispose base classes.

## 0.2.0

### Fixed
- `DisposableBase` disposes exactly once, even if `Dispose` and the finalizer race.
- `ArgumentsGuard` passed the parameter name and the message in the wrong order to `ArgumentException`.
- `NumericGuard`: the "must be equal" checks showed the opposite message. Double checks use exact comparison now, and `NaN` fails range checks.
- `EventHandlerExtensions.InvokeSafe` calls every subscriber. A throwing handler no longer stops the rest. An exception in the arguments factory is caught too.

### Other
- XML documentation is shipped in the package.
- Package readme, description and tags.
- Project properties and license were updated.

## 0.1.0.5

### Fixed
- `DisposableBase` sets `IsDisposed` inside `SafeDispose` now, so the `Disposed` event fires after the flag is set.

### Added
- Unit tests.
- A helper class with extension methods for safe event invocation.

## 0.1.0.4

### Added
- The whole project and all its source code were added to git.
