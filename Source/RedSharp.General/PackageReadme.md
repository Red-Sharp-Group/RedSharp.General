# Red Sharp General Package

A small library. It does a few things and does them properly. It does not do anything else.

Available for `.Net Framework 4.8`, `.Net Standard 2.0` and `.Net 8`.

What is inside:

- `DisposableBaseSlim`, `DisposableBase` - the Dispose pattern, written once, so you stop writing it again. Without a finalizer and with one.
- `NotifyingDisposableBaseSlim`, `NotifyingDisposableBase` - the same, plus events that tell you when an object dies.
- `ArgumentsGuard`, `NumericGuard` - argument checks in one line.
- `ArgumentsDebug`, `NumericDebug` - the same checks, but only in Debug builds.
- `InvokeSafe` - raise an event without letting one bad subscriber ruin it for everybody.

That is all. Details below.

---

## DisposableBaseSlim and DisposableBase

You need `IDisposable`. You do not need to write it by hand for the fortieth time.

There are two base classes. Pick by one question: **does your class hold a raw pointer or handle itself?**

- **No** - it holds streams, sockets, other disposable objects. Take `DisposableBaseSlim`. This is most classes.
- **Yes** - native memory, an `IntPtr` from a native library. Take `DisposableBase`. It has a finalizer.

```csharp
public class Connection : DisposableBaseSlim
{
    private readonly Socket _socket = new Socket(/* ... */);

    public void Send(byte[] data)
    {
        ThrowIfDisposed();

        _socket.Send(data);
    }

    protected override void InternalDispose(bool manual)
    {
        base.InternalDispose(manual);

        _socket.Dispose();
    }
}
```

```csharp
public class NativeBlock : DisposableBase
{
    private IntPtr _memory = Marshal.AllocHGlobal(1024);

    protected override void InternalDispose(bool manual)
    {
        base.InternalDispose(manual);

        //a raw pointer is freed always, even from the finalizer
        Marshal.FreeHGlobal(_memory);

        _memory = IntPtr.Zero;
    }
}
```

What you get from both:

- **Dispose runs once.** Call it twice, call it from two threads at once - the cleanup still happens exactly one time.
- **`IsDisposed`** tells you whether the object is finished. It comes from the `IIndicateObjectDisposed` interface, so other code can ask too.
- **`ThrowIfDisposed()`** throws `ObjectDisposedException`. Put it at the start of methods that must not work on a dead object.

The difference:

- **`DisposableBaseSlim` has no finalizer.** If nobody calls `Dispose`, your `InternalDispose` is never called. That is fine: the socket has its own finalizer and cleans up after itself. In exchange the object is cheap - the garbage collector takes it in one pass.
- **`DisposableBase` has a finalizer.** If somebody forgets `Dispose`, the finalizer calls `InternalDispose(false)`. When `manual` is false, free your raw resources and leave other managed objects alone: they may already be gone. The price: every such object is registered for finalization, and a forgotten one lives through one more garbage collection.

Things you should know:

- **Exceptions in `InternalDispose` are caught.** They go to `Trace`, not to the caller. Dispose is not the place to crash an application. If you need to know about them, watch the trace output.
- **Not sure? Take `DisposableBaseSlim`.** A finalizer is needed only where your class is the last line of defence for a raw resource. If the resource is wrapped in something that has its own finalizer (`SafeHandle`, `Stream`, `Socket`), that something is the last line, not you.

## NotifyingDisposableBaseSlim and NotifyingDisposableBase

The same pair of base classes, with two events:

- `Disposing` - before the cleanup.
- `Disposed` - after it.

```csharp
//the same NativeBlock as above, but based on NotifyingDisposableBase
var block = new NativeBlock();

block.Disposed += (sender, args) =>
{
    if (!args.IsManual)
        Trace.WriteLine("Somebody forgot to dispose the block.");
};
```

`DisposeEventArgs.IsManual` is true when `Dispose()` was called, and false when the finalizer did the job. A false value usually means a bug somewhere: an object was left to rot.

The Slim version has no finalizer, so it raises the events only from `Dispose()`, and `IsManual` is always true. A forgotten Slim object just goes away quietly, no events.

Exceptions in subscribers are caught and traced, they do not stop the dispose.

Be careful: when the finalizer of `NotifyingDisposableBase` disposes the object, the events are raised **on the finalizer thread**. Keep those handlers short and do not touch other managed objects there.

One more thing. `NotifyingDisposableBase` is **not** a `DisposableBase`: a class cannot have two parents. If you need to ask "is this thing disposable and is it dead", ask `IIndicateObjectDisposed`, not the class.

There are also interfaces, if you want to give these events to your own classes without the base class: `INotifyObjectDisposing`, `INotifyObjectDisposed`, `IIndicateObjectDisposed`.

## Guards

A method should check its arguments. The check should take one line, not four.

```csharp
public void Save(string path, byte[] data, int retries)
{
    ArgumentsGuard.ThrowIfNullOrWhiteSpace(path);
    ArgumentsGuard.ThrowIfNull(data);
    NumericGuard.ThrowIfLessZero(retries);

    //...
}
```

**`ArgumentsGuard`** - objects, types, strings and collections:

| Method | Throws when | Exception |
|---|---|---|
| `ThrowIfNull` | the value is null | `ArgumentNullException` |
| `ThrowIfDisposed` | an `IIndicateObjectDisposed` object is disposed | `ObjectDisposedException` |
| `ThrowIfNotType<T>` | the value is not `T` (null is not `T` either). Has an overload with `out T` that gives you the cast value | `ArgumentException` |
| `ThrowIfNullOrEmpty` | a string or a collection is null or empty | `ArgumentException` |
| `ThrowIfNullOrWhiteSpace` | a string is null, empty or only spaces; a collection is null or contains only nulls | `ArgumentException` |

**`NumericGuard`** - numbers. Every method has `long` and `double` versions, most also have `ulong`, so any number type fits:

| Method | Throws when |
|---|---|
| `ThrowIfEqual` / `ThrowIfNotEqual` | the value is equal / not equal to the given one |
| `ThrowIfLess` / `ThrowIfLessOrEqual` | the value is less / less or equal than the given one |
| `ThrowIfGreater` / `ThrowIfGreaterOrEqual` | the value is greater / greater or equal than the given one |
| `ThrowIfLessZero` / `ThrowIfLessOrEqualZero` / `ThrowIfEqualZero` | the same, against zero |

They all throw `ArgumentOutOfRangeException`.

**The parameter name.** On `.Net 8` you do not pass it: the compiler writes the expression for you, so `ThrowIfNull(data)` reports `data`. On `.Net Framework` and `.Net Standard` the compiler cannot do that, so pass it yourself:

```csharp
ArgumentsGuard.ThrowIfNull(data, nameof(data));
```

The guards are hidden from the stack trace on `.Net 8`, the exception points to your method, not to the guard.

## Debug guards

`ArgumentsDebug` and `NumericDebug` have the same methods as the guards above (except `ThrowIfNotType` with `out`: a removed call cannot give you a value). The difference: in a Release build **the calls disappear**. The compiler removes them together with their arguments, they cost nothing.

```csharp
private void Shift(int index)
{
    //internal method, the callers are ours, a check in Debug is enough
    NumericDebug.ThrowIfLessZero(index);

    //...
}
```

Use them for internal code, where a wrong argument means your own bug, not the caller's. For public methods use the normal guards: users do not run your Debug build.

The calls stay if `DEBUG` or `FORCE_ARGUMENTS_GUARD` is defined. Define `FORCE_ARGUMENTS_GUARD` in **your** project to keep the checks in Release.

## InvokeSafe

A normal event call stops at the first subscriber that throws. Everybody after it gets nothing. `InvokeSafe` calls each subscriber separately: if one throws, the exception goes to `Trace` and the rest are still called.

```csharp
public event EventHandler<DataEventArgs> DataReceived;
public event PropertyChangedEventHandler PropertyChanged;

private void OnData(byte[] data)
{
    //the arguments are created only if somebody is subscribed
    DataReceived.InvokeSafe(this, () => new DataEventArgs(data));
}

private void OnNameChanged()
{
    PropertyChanged.InvokeSafe(this, nameof(Name));
}
```

There are versions for `EventHandler`, `EventHandler<T>`, `PropertyChangingEventHandler` and `PropertyChangedEventHandler`. A null event is fine, nothing happens.

Remember: the exceptions are swallowed. That is the point. If you need them, read the trace.
