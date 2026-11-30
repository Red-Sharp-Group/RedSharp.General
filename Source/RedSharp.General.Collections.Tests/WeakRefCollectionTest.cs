using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace RedSharp.General.Collections.Tests
{
    public class WeakRefCollectionTest
    {
        private class Item
        {
            public int Value;
        }

        /// <summary>
        /// Adds items without keeping strong references, so GC can collect them.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddGarbage(WeakRefCollection<Item> collection, int count)
        {
            for (var i = 0; i < count; i++)
                collection.Add(new Item { Value = -1 });
        }

        private static void CollectGarbage()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        [Test]
        public void ManyEnumerations_DoNotBreakFullCollection()
        {
            //the old code halved the buffer every ninth call without checking the fullness
            var collection = new WeakRefCollection<Item>();
            var items = Enumerable.Range(0, 4).Select(i => new Item { Value = i }).ToList();

            foreach (var item in items)
                collection.Add(item);

            for (var i = 0; i < 20; i++)
                Assert.That(collection.Count(), Is.EqualTo(4));

            collection.Add(new Item());

            GC.KeepAlive(items);
        }

        [Test]
        public void DeadItems_AreRemovedAndCountIsExact()
        {
            var collection = new WeakRefCollection<Item>();
            var alive = Enumerable.Range(0, 10).Select(i => new Item { Value = i }).ToList();

            foreach (var item in alive)
                collection.Add(item);

            AddGarbage(collection, 100);

            Assert.That(collection.Count, Is.EqualTo(110));

            CollectGarbage();

            Assert.That(collection.ForcedCheckItemsAlive(), Is.EqualTo(10));
            Assert.That(collection.Count, Is.EqualTo(10));
            Assert.That(collection.Select(x => x.Value).OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 10)));

            //the buffer was decreased, adding has to work after it
            for (var i = 0; i < 50; i++)
                alive.Add(new Item { Value = 100 + i });

            foreach (var item in alive.Skip(10))
                collection.Add(item);

            Assert.That(collection.ForcedCheckItemsAlive(), Is.EqualTo(60));

            GC.KeepAlive(alive);
        }

        [Test]
        public void Enumeration_AllowsChanges()
        {
            var collection = new WeakRefCollection<Item>();
            var items = Enumerable.Range(0, 16).Select(i => new Item { Value = i }).ToList();

            foreach (var item in items)
                collection.Add(item);

            var visited = new List<int>();

            foreach (var item in collection)
            {
                visited.Add(item.Value);

                //nested enumeration and removal during enumeration
                Assert.That(collection.Contains(item), Is.True);

                collection.Remove(item);
            }

            Assert.That(visited.OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 16)));
            Assert.That(collection.Count, Is.EqualTo(0));

            GC.KeepAlive(items);
        }

        [Test]
        public void Remove_ComparesByReference()
        {
            var collection = new WeakRefCollection<string>();
            var first = new string('a', 3);
            var second = new string('a', 3);

            collection.Add(first);

            Assert.That(collection.Contains(second), Is.False);
            Assert.That(collection.Remove(second), Is.False);
            Assert.That(collection.Remove(first), Is.True);
            Assert.That(collection.Contains(first), Is.False);
        }

        [Test]
        public void CopyTo_Bounds()
        {
            var empty = new WeakRefCollection<Item>();
            var collection = new WeakRefCollection<Item>();
            var items = new[] { new Item(), new Item() };

            collection.Add(items[0]);
            collection.Add(items[1]);

            Assert.DoesNotThrow(() => empty.CopyTo(new Item[2], 2));
            Assert.Throws<ArgumentException>(() => collection.CopyTo(new Item[2], 1));

            var array = new Item[3];

            collection.CopyTo(array, 1);

            Assert.That(array.Skip(1), Is.EquivalentTo(items));
        }
    }
}
