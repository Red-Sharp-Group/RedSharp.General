# Red Sharp General Unmanaged Package

Working with native memory in .Net is possible. Everything you need is in the box: `NativeMemory`, pointers, `Span`, `MemoryMarshal`. The problem is that every time you assemble it by hand: who allocates, who frees, what happens if somebody forgets, where the bounds are. And every time it is a little different.

This library puts that into objects. One object owns one piece of memory, knows its size, checks its bounds and frees it on `Dispose`. You work with your data, not with the plumbing.

Available for `.Net Framework 4.8` and `.Net 8`. Not for `.Net Standard`: it has no `NativeMemory`, and I am not going to write my own.

What is inside:

- `UnmanagedStructureWrapper<T>` - one structure in native memory, with a `ref` to it.
- `UnmanagedBuffer<T>` - a fixed array in native memory.
- `UnmanagedList<T>` - a growing list in native memory.
- `UnmanagedStreamWrapper` - a `Stream` over any of the above.
- `SharedMemoryObject`, `SharedMemoryMapping`, `SharedMemory` - memory shared between processes.
- `ToSpanOfBytes`, `ToSpanOfItems` - spans over all of it.
- `UnmanagedGuard`, `UnmanagedDebug` - pointer checks.

You need `AllowUnsafeBlocks` only if you use pointers yourself. The wrappers do not require it.

None of the classes is thread safe.

---

## The rules for all of them

Everything here implements `IUnmanagedMemory`:

- `Size` - the size in bytes. It is `ulong`, not convenient, but it fits any platform.
- `UnsafeHandle` - the raw pointer. Do not keep it anywhere: it is valid only while the object is alive, and some objects can move their memory.
- `IsHandleOwner` - true if `Dispose` frees the memory.
- `IsDisposed`, `Dispose()` - the usual.

Every wrapper can get its memory in one of three ways:

| How | Constructor | Who frees the memory |
|---|---|---|
| Allocate new | `new UnmanagedBuffer<int>(100)` | the wrapper. The memory is zeroed. |
| From a pointer | `new UnmanagedBuffer<int>(pointer, 100, makeCopy)` | with `makeCopy: true` - the wrapper frees its copy. With `false` - whoever gave you the pointer. |
| From other `IUnmanagedMemory` | `new UnmanagedBuffer<int>(memory, offset, 100, makeCopy, leaveOpen)` | see below |

**From other memory with `makeCopy: true`** (the default) - the bytes are copied, the new wrapper owns its copy, the original is not touched.

**From other memory with `makeCopy: false`** - the wrapper is a window into the original. Changes are visible both ways. Then:

- `leaveOpen: true` (the default) - the original stays yours. Dispose it yourself.
- `leaveOpen: false` - the wrapper disposes the original when it is disposed.
- If the original is disposed, the wrapper says `IsDisposed` too.
- The window remembers the **address**, not the object. If the original moves its memory (an `UnmanagedList` that grows), the window looks at freed memory. Do not open windows into a list.

If somebody forgets `Dispose`, the finalizer frees the memory. Do not count on it. Use `using`.

## UnmanagedStructureWrapper

This is the main thing in the package.

A structure lives in native memory. The wrapper is a normal class: you can keep it in a field, pass it around, use it across `await`. And `Value` gives you a `ref` straight into the memory. No copies.

```csharp
public struct Header
{
    public int Version;
    public long Timestamp;
}

using var header = new UnmanagedStructureWrapper<Header>();

header.Value.Version = 2;               //writes straight into native memory

ref var value = ref header.Value;       //one check, then work with the ref directly
value.Timestamp = DateTime.UtcNow.Ticks;
```

**A window into other memory.** A file header at offset 0, a record at offset 64 - each gets its own wrapper over the same memory:

```csharp
using var file = new UnmanagedBuffer<byte>(4096);

using var header = new UnmanagedStructureWrapper<Header>(file, makeCopy: false);
using var record = new UnmanagedStructureWrapper<Record>(file, offset: 64, size: 32, makeCopy: false);   //32 bytes, not less than the size of Record
```

You can also allocate more memory than the structure needs: `new UnmanagedStructureWrapper<Header>(size: 1024)`. The structure sits at the beginning, the rest is yours.

Things you should know:

- **The `ref` dies with the wrapper.** `Dispose` is checked when you take `Value`, not when you use the `ref` later. Take it, use it, let it go. Do not keep it in a `ref` local while somebody else may dispose the wrapper.
- **Alignment.** With an offset that is not a multiple of the field size, the structure is unaligned. Normal reads and writes still work, a bit slower. `Interlocked` on such fields can fail on ARM64 and be very slow on x64. If you need atomics, put the structure on an aligned offset.
- **Only `unmanaged` structures.** No references, no strings, no arrays inside. Fixed buffers (`fixed byte Name[32]`) are fine.

## UnmanagedBuffer

A fixed-size array in native memory.

```csharp
using var points = new UnmanagedBuffer<Point>(1000);

points[0].X = 10;                       //the indexer returns ref, this changes the item in place

foreach (var point in points)           //enumeration gives COPIES
    Console.WriteLine(point);

Span<Point> span = points.ToSpanOfItems();
```

- **`Length` is the number of items.** Not bytes. When you build a buffer over other memory, `length` is in items and `offset` is in bytes. It is stupid, but it is how memory works.
- **The indexer returns `ref`.** You change the item in memory, not a copy.
- **Enumeration and `IReadOnlyList` give copies.** Changing them changes nothing.
- **Length 0 is not allowed.** An empty native buffer is a pointer to nothing.

## UnmanagedList

A list in native memory. `Add`, `Insert`, `Remove`, `IndexOf` - the usual `IList<T>`.

```csharp
using var samples = new UnmanagedList<float>(capacity: 1024);

samples.Add(0.5f);
samples.Insert(0, 0.1f);

Span<float> data = samples.ToSpanOfItems();   //only Count items, not the capacity
```

- **The capacity doubles when the list is full.** It is always a power of two.
- **Growing moves the memory.** Every span, pointer and `makeCopy: false` wrapper you made before `Add` or `Insert` is now pointing at freed memory. Get them again after the list grows.
- **`Size` is the capacity in bytes, not `Count`.** Anything that works through `IUnmanagedMemory` (a stream, `ToSpanOfBytes`) sees the unused tail too.
- **The indexer returns a copy**, unlike the buffer. The list can move its memory, a `ref` would not survive that.
- **Changing the list breaks a running enumeration.**

## UnmanagedStreamWrapper

A `Stream` over any `IUnmanagedMemory`. Read, write, seek.

```csharp
using var memory = new UnmanagedBuffer<byte>(1024);
using var stream = new UnmanagedStreamWrapper(memory);

using var writer = new BinaryWriter(stream);

writer.Write(42);
writer.Write("hello");
```

- **The size is fixed.** If the data does not fit, `Write` throws `NotSupportedException` and writes **nothing**. Not half, nothing.
- **`Position` can go past the end.** Reading there returns 0, writing throws.
- **It survives a growing list.** The stream asks the memory for its address on every operation, not once.
- **The memory is not disposed with the stream** by default. Pass `leaveOpen: false` to change that.

## Spans

`UnmanagedHelper` makes spans over any of these objects:

```csharp
Span<byte> bytes = memory.ToSpanOfBytes();                  //all of it
Span<byte> part = memory.ToSpanOfBytes(offset: 16, size: 32);
Span<int> items = buffer.ToSpanOfItems(offset: 10);         //items 10 to the end
```

- `size: -1` (the default) means "up to the end".
- The bounds are checked. A span outside the memory throws `ArgumentOutOfRangeException`.
- **A span does not own anything.** After `Dispose` of the object, the span points at freed memory. The compiler will not stop you, so you have to.

## LINQ

```csharp
using var buffer = numbers.ToUnmanagedBuffer();
using var list = numbers.ToUnmanagedList();
```

The sequence is copied into new native memory. It is enumerated once, so a lazy or one-shot source is safe.

An empty sequence gives an empty list, but not an empty buffer: a buffer of zero length does not exist, so `ToUnmanagedBuffer` throws `ArgumentException`.

## Shared memory

Memory that two processes see at the same time. Write in one, read in the other. No sockets, no files, no serialization.

Two objects do the job:

- **`SharedMemoryObject`** - the named object in the system. It is like a file without a file.
- **`SharedMemoryMapping`** - its view in your process, the actual memory you read and write. It is `IUnmanagedMemory`, so every wrapper above works over it.

The short way is `SharedMemory`, it creates both and a wrapper on top:

```csharp
//process 1
using var counter = SharedMemory.CreateStructureWrapper<Counter>("my-app-counter", out var shared);
using (shared)
{
    counter.Value.Ticks = 1;
    //...
}
```

```csharp
//process 2, the same name, the same memory
using var counter = SharedMemory.CreateStructureWrapper<Counter>("my-app-counter", out var shared);
using (shared)
    Console.WriteLine(counter.Value.Ticks);
```

There is also `SharedMemory.CreateBuffer<T>(name, length, out shared)`. Overloads without a name make a random one; give `shared.Name` to the other process.

**Why is `SharedMemoryObject` returned separately?** Because you may need it longer than the wrapper: to make another mapping, or to check `IsCreator`. The wrapper frees the mapping, the object is yours to dispose.

The long way, when you need control:

```csharp
using var shared = new SharedMemoryObject("my-app-data", capacity: 4096, SharedMemoryMode.OpenExisting);
using var mapping = new SharedMemoryMapping(shared);
using var data = new UnmanagedBuffer<byte>(mapping, 4096, makeCopy: false);
```

`SharedMemoryMode`:

| Mode | Does |
|---|---|
| `OpenOrCreate` (default) | opens the object, or creates it if it is not there |
| `CreateNew` | creates, throws if the name is taken |
| `OpenExisting` | opens, throws if there is nothing or it is smaller than `capacity` |

Things you should know:

- **Platforms.** Windows - on `.Net Framework` and `.Net 8`. Linux and macOS - on `.Net 8`. Inside it is a plain `if Windows ... else ...`, not a separate package per system.
- **Names.** On Linux and macOS the name gets a `/` in front and cannot contain other slashes. On macOS the whole name is 31 characters at most. Keep names short and simple, and they work everywhere.
- **The memory is zeroed** when it is created. After that it is whatever the processes wrote.
- **On Linux and macOS the name is removed by its creator.** When the process that created the object disposes it, other processes cannot open it by name anymore. Those that already opened it keep working. `IsCreator` tells you whether that process is you.
- **A mapping keeps its object alive.** You can drop your reference to `SharedMemoryObject`, the mapping will not let the garbage collector take it.
- **A mapping outlives its object.** Disposing `SharedMemoryObject` does not unmap views that are already mapped. That is how the systems work, not a bug.
- **No locks.** Two processes writing the same bytes at once is your problem. Use `Interlocked` on aligned fields, or a named `Mutex`.

## Guards

`UnmanagedGuard` - checks for pointers, the same idea as `ArgumentsGuard` in `RedSharp.General`:

| Method | Throws when |
|---|---|
| `ThrowIfNull` | the pointer is null |
| `ThrowIfSizeIsTooBig` | the process is 32-bit and the size is bigger than 4 GB |
| `ThrowIfPointerIsOutOfRange` | one piece of memory does not lie inside another |

`UnmanagedDebug` has the same methods, and in Release builds the calls are removed by the compiler. Define `FORCE_UNMANAGED_GUARD` in your project to keep them.
