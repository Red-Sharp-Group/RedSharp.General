# Red Sharp General Packages

<img src="Assets/Advertisement.png" width="275" align="left"/>

Look, it is a simple, plain solution. I am not trying to hide anything under `private` or `internal` without an absolute need. It doesn't contain code generators that write code behind the curtain, or any other fancy stuff. It probably has analogs, and maybe they are even better.

If you like to use the packages or source code, [you are welcome to do it](LICENSE). If my code helps someone solve their tasks, it was all worth it.

<br/><br/><br/><br/><br/><br/><br/>

## General purpose library

<img src="Source/RedSharp.General/PackageIcon.png" width="100" align="left"/>

**RedSharp.General package**

RedSharp.General is a general-purpose library that provides a set of utility classes and methods for common programming tasks. It includes features such as a basic implementation of the Disposable pattern both with and without events, a set of interfaces to indicate state of Disposable objects, static and conditional guards for internal logic security.

<br/>

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.

The main things:

- `DisposableBaseSlim`, `DisposableBase` - the Dispose pattern, written once. Runs once, even from two threads. The Slim one is cheap and has no finalizer, the other has one for those who forget.
- `ArgumentsGuard`, `NumericGuard` - argument checks in one line. On `.Net 8` the parameter name is filled in by the compiler.
- `ArgumentsDebug`, `NumericDebug` - the same checks, removed from Release builds by the compiler.
- `InvokeSafe` - raises an event so that one bad subscriber does not ruin it for everybody.

Details and examples: [RedSharp.General](Source/RedSharp.General/PackageReadme.md), package on [NuGet](https://www.nuget.org/packages/RedSharp.General).

## Special collections library

<img src="Source/RedSharp.General.Collections/PackageIcon.png" width="100" align="left"/>

**RedSharp.General.Collections package**

RedSharp.General.Collections is a set of specialized collections and utilities.

<br/>

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.

The main things:

- `HybridDictionary` - keeps a few items in plain lists and switches to a real `Dictionary` only when there are many.
- `Table` - a grid of values with named columns and rows, a column or a row can be used as a list.
- `WeakRefCollection` - a list of listeners that does not keep them alive.
- `BinaryArray` - small numbers packed into bytes, 1, 2, 4 or 8 bits each.
- `DoubleComparer` - compares doubles by cells of a grid, so it works for sorting and in a `HashSet`.
- `EnumerableStreamWrapper`, `StreamEnumerableWrapper` - a stream as bytes and bytes as a stream.

Details and examples: [RedSharp.General.Collections](Source/RedSharp.General.Collections/PackageReadme.md), package on [NuGet](https://www.nuget.org/packages/RedSharp.General.Collections).


## Unmanaged memory abstractions library

<img src="Source/RedSharp.General.Unmanaged/PackageIcon.png" width="100" align="left"/>

**RedSharp.General.Unmanaged package**

RedSharp.General.Unmanaged contains abstractions and wrappers for working with unmanaged memory. It also contains wrappers to use and interact with **shared memory**.

<br/>

>The package is available for `.Net Framework` and `.Net Core`. `.Net Standard` is not an option because I do not want to reimplement the `NativeMemory` class on my own.

>The shared memory functionality is OS specific, I have decided that it would be easier to make a simple `if ... else ...` statement than to make OS specific libraries.

The main thing is a typed window into native memory. In C it is a cast with an offset: fast, and nothing checks it. Here it is a class: the bounds are checked once when the window is created, the access goes by `ref` straight into the memory, and it is clear who frees what.

```csharp
using var file = new UnmanagedBuffer<byte>(4096);

using var header = new UnmanagedStructureWrapper<Header>(file, makeCopy: false);
using var record = new UnmanagedStructureWrapper<Record>(file, offset: 64, size: 32, makeCopy: false);

header.Value.Version = 2;   //written straight into the buffer, no copies
```

The window can be opened over anything: your own buffer, a pointer from a native library, or memory shared between processes. Around it:

- `UnmanagedBuffer`, `UnmanagedList` - an array and a list in native memory.
- `UnmanagedStreamWrapper` - a `Stream` over any of them.
- `SharedMemory` - memory shared between processes, on Windows, Linux and macOS.

Details and examples: [RedSharp.General.Unmanaged](Source/RedSharp.General.Unmanaged/PackageReadme.md), package on [NuGet](https://www.nuget.org/packages/RedSharp.General.Unmanaged).
