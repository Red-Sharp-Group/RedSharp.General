# Red Sharp General Collections Package

A few collections the standard library does not have. Each one solves one problem. None of them tries to replace `List` or `Dictionary` everywhere.

Available for `.Net Framework 4.8`, `.Net Standard 2.0` and `.Net 8`.

What is inside:

- `HybridDictionary` - a dictionary that does not build a hash table for three items.
- `Table` - a grid of values with named columns and rows.
- `WeakRefCollection` - a list that does not keep its items alive.
- `BinaryArray` - small numbers packed into bytes: 1, 2, 4 or 8 bits each.
- `IntComparer`, `DoubleComparer` - one object that sorts and compares, with a grid for doubles.
- `EnumerableStreamWrapper` - a stream as a sequence of bytes.
- `StreamEnumerableWrapper` - a sequence of bytes as a stream.

None of the collections is thread safe. If two threads need one, give them a lock.

---

## HybridDictionary

Most dictionaries in real code hold five items. A hash table for five items is a waste: memory for buckets, hashing for every lookup. Two plain lists and a loop do the same job.

`HybridDictionary` keeps keys and values in lists while there are few of them. When the count goes over the limit, it moves everything into a normal `Dictionary`. When the count drops to half of the limit, it moves back to lists.

```csharp
var settings = new HybridDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

settings.Add("Host", "localhost");
settings["Port"] = "8080";

if (settings.TryGetValue("host", out var host))
    Console.WriteLine(host);
```

- **The limit** is 13 by default (`DefaultListLimit`). Pass your own in the constructor.
- **Why half of the limit?** So an item added and removed on the border does not rebuild the storage every time.
- **`TryGetKey`** returns the key that is already stored. Useful for reusing one string instance instead of a thousand equal copies. In the dictionary mode it is a linear search: `Dictionary` does not give its keys back.
- **`Keys` and `Values`** are read-only views of the current storage. After a switch between lists and the dictionary they are old. Ask for them again.
- **Null keys** are not allowed, the same as in `Dictionary`.

## Table

Values in a grid. Columns have names, rows have names. Names can be anything: strings, numbers, dates.

```csharp
var sales = new Table<int, string, decimal>();

sales.Columns.Add(2024);
sales.Columns.Add(2025);

sales.Rows.Add("Apples");
sales.Rows.Add("Pears");

sales.Set(2025, "Apples", 120m);

decimal apples = sales.Get(2025, "Apples");
decimal first = sales[0, 0];            //by position: column 0, row 0
```

**By name or by position.** `Get`, `Set` and `TryGet` take names. The indexer `[column, row]` takes positions. They are separate on purpose: with `int` names an indexer by name would look exactly like the indexer by position. Use `Columns.IndexOf(name)` to turn a name into a position.

**A column or a row as a list.** `Columns.Get(name)` and `Rows.Get(name)` give you a record. A record is a live view of one column or one row:

```csharp
var apples = sales.Rows.Get("Apples");

apples.Set(2024, 100m);                 //the same cell as sales.Set(2024, "Apples", 100m)

foreach (var value in apples)
    Console.WriteLine(value);
```

**Inserting and removing.** `Columns.Insert(index, name)` and `Rows.Insert(index, name)` put a new column or row in the middle, the data moves aside. New cells are `default`. `Remove`, `RemoveAt` and `Clear` work as you expect.

Things you should know:

- **A removed record is dead.** After its column or row is removed, the record throws `InvalidOperationException` on any access to data. It does not quietly start pointing at the neighbour. `IsRemoved` tells you which case you have, and `Name` still works.
- **The table is dense.** Every cell exists. 1000 columns by 1000 rows is a million cells, even if ten of them are filled. For sparse data use a `Dictionary` with a pair of keys.
- **Enumeration goes by columns:** `[0, 0], [0, 1], ..., [1, 0], [1, 1], ...`
- **Adding or removing columns and rows breaks a running enumeration.** Setting a cell value does not.

## WeakRefCollection

A list of subscribers, listeners, observers. You want to notify them, you do not want to be the reason they never die.

`WeakRefCollection` keeps items through weak references. When nobody else holds an item, the garbage collector takes it, and the collection forgets it.

```csharp
var listeners = new WeakRefCollection<IListener>();

listeners.Add(listener);

foreach (var item in listeners)
    item.OnEvent();
```

- **Items are compared by reference.** Not by `Equals`. The same object, not an equal one.
- **`Count` may include dead items.** The collection does not know an item died until it looks. Dead items are cleaned on `Remove`, `Contains`, enumeration and `CopyTo`. If you need the exact number now, call `ForcedCheckItemsAlive()`, it cleans up and returns it.
- **Enumeration goes over a snapshot.** Items are copied before the loop starts, so a listener can remove itself while being notified. The snapshot also holds the items alive until the loop ends.
- **The buffer shrinks.** When it is only a quarter full, it is cut in half. It does not grow and shrink on every add and remove near the border.
- **Null items are not allowed.**

## BinaryArray

You have a million flags, or a million values from 0 to 3. A `byte` for each is a waste. `BinaryArray` packs them.

```csharp
var states = new BinaryArray(bitCount: 2, length: 1_000_000);   //values 0..3, 250 000 bytes

states[42] = 3;

byte state = states[42];
```

| `bitCount` | Values | Per byte |
|---|---|---|
| 1 | 0..1 | 8 |
| 2 | 0..3 | 4 |
| 4 | 0..15 | 2 |
| 8 | 0..255 | 1 |

- **The size is fixed.** It is an array, not a list.
- **A value too big for the bit count** throws `ArgumentOutOfRangeException`. It is not cut silently.
- **`ToSpan()`** gives you the packed bytes, for saving or sending. Values go from the lowest bits: with 2 bits the byte `0b_11_10_01_00` holds `[0, 1, 2, 3]`. Changes through the span are not noticed by a running enumeration.
- **Not safe for parallel writes even to different indices.** Writing one value rewrites its whole byte, so two threads writing neighbours can lose each other's work.

## Comparers

`ComparerBase` puts `IComparer` and `IEqualityComparer` in one object, generic and non-generic. One comparer for sorting, for `Dictionary` keys and for `HashSet`. Comparison and hashing always agree, so a sorted list and a hash set see the same equal items.

- **Null is the smallest value.** In descending order nulls go last.
- **Descending order** is a constructor flag, you do not write a second comparer.

`IntComparer` is the simple one. `IntComparer.Ascending` and `IntComparer.Descending` are ready to use.

### DoubleComparer

Comparing doubles with `==` is a known way to lose an afternoon. `DoubleComparer` with a step compares values **by cells of a grid**: two values are equal if they fall into the same cell.

```csharp
var comparer = new DoubleComparer(step: 0.1);

comparer.Equals(0.30000000000000004, 0.3);   //true, the same cell
comparer.Equals(0.12, 0.18);                 //false, cells 1 and 2

var unique = new HashSet<double>(values, comparer);
```

How a value finds its cell is set by `GridRounding`:

| Mode | Cell 1 with step 0.1 |
|---|---|
| `Nearest` (default) | `[0.05, 0.15)` |
| `Floor` | `[0.1, 0.2)` |
| `Ceiling` | `(0.0, 0.1]` |

Things you should know:

- **This is not "the difference is less than the step".** With step 0.1 the values 0.149 and 0.151 are in different cells, so they are not equal. The values 0.051 and 0.149 are in one cell, so they are. That is the price for an equality that works in a `HashSet`: "close enough" is not transitive, cells are.
- **Use `Nearest` for round numbers.** `0.3 / 0.1` in doubles is `2.9999999999999996`. With `Floor` the value 0.3 lands in cell 2, not 3. With `Nearest` round values sit in the middle of their cells, far from the borders.
- **Step 0 means exact comparison.** `DoubleComparer.Ascending` and `DoubleComparer.Descending` are exactly that.
- **NaN is equal to NaN and smaller than any number**, the same as `double.CompareTo`.

## Stream wrappers

Two small adapters. The names are mirrors, so read carefully:

- **`EnumerableStreamWrapper`** - you have a `Stream`, you want `IEnumerable<byte>`.
- **`StreamEnumerableWrapper`** - you have `IEnumerable<byte>`, you want a `Stream`.

### EnumerableStreamWrapper

```csharp
using var bytes = new EnumerableStreamWrapper(File.OpenRead(path));

var checksum = bytes.Aggregate(0, (sum, item) => sum + item);
```

- **The stream is read in blocks**, 4096 bytes by default. LINQ goes byte by byte, the disk does not.
- **One enumeration at a time.** All enumerators read the same stream. A nested loop over the same wrapper, or `bytes.SequenceEqual(bytes)`, mixes up the bytes. Do not do that.
- **Each enumeration starts where the stream was** when you created the wrapper, if the stream can seek. A stream that cannot seek (network, pipe, `GZipStream`) can be enumerated once. The second attempt throws `NotSupportedException`.
- **The stream is disposed with the wrapper.** Pass `leaveOpen: true` if it is not yours.
- **`await foreach`** works on `.Net 8`.

### StreamEnumerableWrapper

```csharp
IEnumerable<byte> generated = Generate();

using var stream = new StreamEnumerableWrapper(generated);

stream.CopyTo(output);
```

- **No buffer of its own.** Bytes go from the enumerator straight into the caller's buffer. The sequence is enumerated lazily, once.
- **Read-only and forward-only.** `Length`, `Seek` and setting `Position` throw `NotSupportedException`. `Position` tells how many bytes were read.
- **Disposing the stream disposes the enumerator,** so `finally` blocks in your iterator run. The sequence itself is not touched.
