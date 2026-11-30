using System;
using System.Linq;

namespace RedSharp.General.Unmanaged.Tests
{
    public class UnmanagedListTest
    {
        private static UnmanagedList<int> Create(params int[] items)
        {
            var list = new UnmanagedList<int>();

            foreach (var item in items)
                list.Add(item);

            return list;
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 4)]
        [TestCase(5, 8)]
        [TestCase(1000, 1024)]
        [TestCase(1024, 1024)]
        public void Capacity_IsRoundedUpToPowerOfTwo(int requested, int expected)
        {
            using var list = new UnmanagedList<int>(requested);

            Assert.That(list.Capacity, Is.EqualTo(expected));
        }

        [Test]
        public void Capacity_TooBig_Throws()
        {
            Assert.Throws<OverflowException>(() => new UnmanagedList<byte>(int.MaxValue));
        }

        [Test]
        public void RemoveAt_FullList_KeepsOrderAndClearsTail()
        {
            //capacity 4 and 4 items: the old code read the item after the end of the memory
            using var list = new UnmanagedList<int>(4);

            for (var i = 1; i <= 4; i++)
                list.Add(i);

            list.RemoveAt(1);

            Assert.That(list.ToArray(), Is.EqualTo(new[] { 1, 3, 4 }));
            Assert.That(list.ToSpanOfItems().Length, Is.EqualTo(3));

            list.Add(0);

            Assert.That(list[3], Is.EqualTo(0));
        }

        [Test]
        public void Insert_AtCount_Appends()
        {
            using var list = new UnmanagedList<int>();

            list.Insert(0, 2);
            list.Insert(1, 3);
            list.Insert(0, 1);

            Assert.That(list.ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.Insert(4, 0));
        }

        [Test]
        public void CopyTo_Bounds()
        {
            using var empty = new UnmanagedList<int>();
            using var list = Create(1, 2, 3);

            Assert.DoesNotThrow(() => empty.CopyTo(new int[2], 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => empty.CopyTo(new int[2], 3));
            Assert.Throws<ArgumentException>(() => list.CopyTo(new int[4], 2));

            var array = new int[5];

            list.CopyTo(array, 2);

            Assert.That(array, Is.EqualTo(new[] { 0, 0, 1, 2, 3 }));
        }

        [Test]
        public void Enumeration_ModifiedList_Throws()
        {
            using var list = Create(1, 2, 3);

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var item in list)
                    list.Add(item);
            });
        }

        private struct Plain
        {
            public int A;
            public long B;
        }

        private struct CaseInsensitive : IEquatable<CaseInsensitive>
        {
            public char Letter;

            public bool Equals(CaseInsensitive other) => char.ToUpperInvariant(Letter) == char.ToUpperInvariant(other.Letter);

            public override bool Equals(object? obj) => obj is CaseInsensitive other && Equals(other);

            public override int GetHashCode() => char.ToUpperInvariant(Letter).GetHashCode();
        }

        [Test]
        public void IndexOf_UsesEquals()
        {
            using var plain = new UnmanagedList<Plain>();
            using var letters = new UnmanagedList<CaseInsensitive>();

            plain.Add(new Plain { A = 1, B = 2 });
            plain.Add(new Plain { A = 3, B = 4 });

            letters.Add(new CaseInsensitive { Letter = 'a' });
            letters.Add(new CaseInsensitive { Letter = 'b' });

            Assert.That(plain.IndexOf(new Plain { A = 3, B = 4 }), Is.EqualTo(1));
            Assert.That(plain.Contains(new Plain { A = 3, B = 5 }), Is.False);
            Assert.That(letters.IndexOf(new CaseInsensitive { Letter = 'B' }), Is.EqualTo(1));
        }

        [Test]
        public void InsertAndRemove_ManyItems_KeepOrder()
        {
            using var list = new UnmanagedList<int>();
            var expected = new System.Collections.Generic.List<int>();

            var random = new Random(42);

            for (var i = 0; i < 500; i++)
            {
                var index = random.Next(expected.Count + 1);

                list.Insert(index, i);
                expected.Insert(index, i);
            }

            for (var i = 0; i < 250; i++)
            {
                var index = random.Next(expected.Count);

                list.RemoveAt(index);
                expected.RemoveAt(index);
            }

            Assert.That(list.ToArray(), Is.EqualTo(expected));
        }

        [Test]
        public void Clear_ZeroesItems()
        {
            using var list = Create(1, 2, 3);

            list.Clear();

            Assert.That(list.Count, Is.EqualTo(0));

            list.Add(5);
            list.Add(0);
            list.Add(0);

            //the slots 1 and 2 were cleared, not just forgotten
            Assert.That(list.ToSpanOfItems().ToArray(), Is.EqualTo(new[] { 5, 0, 0 }));
        }

        [Test]
        public void ToSpanOfItems_CoversCountOnly()
        {
            using var list = Create(1, 2, 3);

            Assert.That(list.Capacity, Is.EqualTo(4));
            Assert.That(list.ToSpanOfItems().ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(list.ToSpanOfItems(1).ToArray(), Is.EqualTo(new[] { 2, 3 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.ToSpanOfItems(1, 3));
        }
    }
}
