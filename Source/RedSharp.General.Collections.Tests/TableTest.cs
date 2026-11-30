using System;
using System.Linq;
using System.Collections.Generic;

namespace RedSharp.General.Collections.Tests
{
    public class TableTest
    {
        /// <summary>
        /// 3 columns (years) and 2 rows (ids), not square, so swapped indices fail.
        /// </summary>
        private static Table<int, int, string> Create()
        {
            var table = new Table<int, int, string>();

            table.Columns.Add(2023);
            table.Columns.Add(2024);
            table.Columns.Add(2025);

            table.Rows.Add(10);
            table.Rows.Add(20);

            return table;
        }

        [Test]
        public void IntNames_ByNameAndByPosition_AreDifferent()
        {
            var table = Create();

            table.Set(2025, 20, "by name");

            Assert.That(table[2, 1], Is.EqualTo("by name"));
            Assert.That(table.Get(2025, 20), Is.EqualTo("by name"));
            Assert.That(table.TryGet(2025, 20, out var value), Is.True);
            Assert.That(value, Is.EqualTo("by name"));
            Assert.That(table.TryGet(1999, 20, out _), Is.False);
            Assert.Throws<KeyNotFoundException>(() => table.Get(1999, 20));
        }

        [Test]
        public void Records_ByName_PointToTheSameCell()
        {
            var table = Create();

            table[2, 1] = "cell";

            var column = table.Columns.Get(2025);
            var row = table.Rows.Get(20);

            //ColumnRecord had the indices swapped in the by-name indexer
            Assert.That(column.Get(20), Is.EqualTo("cell"));
            Assert.That(row.Get(2025), Is.EqualTo("cell"));
            Assert.That(column[1], Is.EqualTo("cell"));
            Assert.That(row[2], Is.EqualTo("cell"));

            column.Set(10, "other");

            Assert.That(table[2, 0], Is.EqualTo("other"));
            Assert.That(table.Columns.TryGet(1999, out _), Is.False);
            Assert.Throws<KeyNotFoundException>(() => row.Get(1999));
        }

        [Test]
        public void PositionalAccess_OutsideCount_Throws()
        {
            //3 columns -> capacity 4, 2 rows -> capacity 2, so [3, 0] is inside the array but outside the table
            var table = Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => table[3, 0] = "junk");
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = table[0, 2]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = table[-1, 0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = table.Columns[3]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = table.Rows.Get(10)[3]);
            Assert.Throws<ArgumentOutOfRangeException>(() => table.Columns.RemoveAt(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => table.Rows.RemoveAt(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => table.Columns.Insert(4, 1999));
            Assert.Throws<ArgumentException>(() => table.Columns.Add(2023));
        }

        [Test]
        public void InsertAndRemove_KeepNamesIndicesAndData()
        {
            var table = Create();

            table.Set(2023, 10, "a");
            table.Set(2025, 20, "c");

            table.Columns.Insert(1, 2000);

            Assert.That(table.Columns.Select(x => x.Name), Is.EqualTo(new[] { 2023, 2000, 2024, 2025 }));
            Assert.That(table.Columns.Select(x => x.TargetIndex), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(table.Columns.IndexOf(2025), Is.EqualTo(3));
            Assert.That(table.Get(2023, 10), Is.EqualTo("a"));
            Assert.That(table.Get(2025, 20), Is.EqualTo("c"));
            Assert.That(table.Columns.Get(2000), Is.All.Null);

            table.Rows.Insert(0, 5);
            table.Rows.Remove(10);

            Assert.That(table.Rows.Select(x => x.Name), Is.EqualTo(new[] { 5, 20 }));
            Assert.That(table.Rows.IndexOf(20), Is.EqualTo(1));
            Assert.That(table.Get(2025, 20), Is.EqualTo("c"));

            table.Columns.Remove(2023);

            Assert.That(table.Columns.Select(x => x.Name), Is.EqualTo(new[] { 2000, 2024, 2025 }));
            Assert.That(table.Columns.IndexOf(2025), Is.EqualTo(2));
            Assert.That(table[2, 1], Is.EqualTo("c"));

            //the removed last column must not come back with an old value
            table.Columns.Add(3000);

            Assert.That(table.Columns.Get(3000), Is.All.Null);
        }

        [Test]
        public void RemovedRecord_Throws()
        {
            var table = Create();
            var column = table.Columns.Get(2024);
            var row = table.Rows.Get(10);

            table.Columns.Remove(2024);
            table.Rows.Clear();

            Assert.That(column.IsRemoved, Is.True);
            Assert.That(column.TargetIndex, Is.EqualTo(-1));
            Assert.That(column.Name, Is.EqualTo(2024));
            Assert.Throws<InvalidOperationException>(() => column.Get(20));
            Assert.Throws<InvalidOperationException>(() => _ = column[0]);
            Assert.Throws<InvalidOperationException>(() => column.GetEnumerator());

            Assert.That(row.IsRemoved, Is.True);
            Assert.Throws<InvalidOperationException>(() => row.Set(2023, "x"));
            Assert.That(table.Columns.Get(2023).IsRemoved, Is.False);
        }

        [Test]
        public void Enumeration_ByColumns()
        {
            var table = Create();

            table[0, 0] = "00";
            table[0, 1] = "01";
            table[1, 0] = "10";
            table[2, 1] = "21";

            Assert.That(table.ToArray(), Is.EqualTo(new[] { "00", "01", "10", null, null, "21" }));
            Assert.That(table.Columns.Get(2023).ToArray(), Is.EqualTo(new[] { "00", "01" }));
            Assert.That(table.Rows.Get(20).ToArray(), Is.EqualTo(new[] { "01", null, "21" }));
        }

        [Test]
        public void Enumeration_WithoutRows_IsEmpty()
        {
            //the old enumerator returned true from MoveNext and threw IndexOutOfRangeException
            var table = new Table<string, string, int>();

            table.Columns.Add("a");
            table.Columns.Add("b");

            Assert.That(table.Count, Is.EqualTo(0));
            Assert.That(table.ToArray(), Is.Empty);
        }

        [Test]
        public void Enumeration_AfterStructureChange_Throws()
        {
            var table = Create();

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var item in table)
                    table.Columns.Add(9999);
            });

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var record in table.Rows)
                    table.Rows.Remove(record.Name);
            });

            //setting a cell value does not change the structure
            table = Create();

            Assert.DoesNotThrow(() =>
            {
                foreach (var item in table.Columns.Get(2023))
                    table.Set(2023, 10, "value");
            });
        }
    }
}
