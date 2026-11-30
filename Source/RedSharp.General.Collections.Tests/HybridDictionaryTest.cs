using System;
using System.Collections.Generic;
using System.Linq;

namespace RedSharp.General.Collections.Tests
{
    public class HybridDictionaryTest
    {
        private static HybridDictionary<int, string> Create(int count, int limit = 4)
        {
            var dictionary = new HybridDictionary<int, string>(listLimit: limit);

            for (var i = 0; i < count; i++)
                dictionary.Add(i, "v" + i);

            return dictionary;
        }

        [TestCase(2)]
        [TestCase(10)]
        public void BothModes_BehaveTheSame(int count)
        {
            var dictionary = Create(count);

            Assert.That(dictionary.Count, Is.EqualTo(count));
            Assert.That(dictionary[1], Is.EqualTo("v1"));
            Assert.That(dictionary.ContainsKey(count), Is.False);
            Assert.Throws<KeyNotFoundException>(() => _ = dictionary[count]);
            Assert.Throws<ArgumentException>(() => dictionary.Add(1, "x"));
            Assert.That(dictionary.OrderBy(x => x.Key).Select(x => x.Value), Is.EqualTo(Enumerable.Range(0, count).Select(i => "v" + i)));
        }

        [Test]
        public void NullKey_ThrowsInBothModes()
        {
            var small = new HybridDictionary<string, int>(listLimit: 4);
            var big = new HybridDictionary<string, int>(listLimit: 1);

            big.Add("a", 1);
            big.Add("b", 2);

            foreach (var dictionary in new[] { small, big })
            {
                Assert.Throws<ArgumentNullException>(() => dictionary.ContainsKey(null!));
                Assert.Throws<ArgumentNullException>(() => dictionary.TryGetValue(null!, out _));
                Assert.Throws<ArgumentNullException>(() => dictionary.Remove(null!));
                Assert.Throws<ArgumentNullException>(() => _ = dictionary[null!]);
            }
        }

        [TestCase(2)]
        [TestCase(10)]
        public void CopyTo_BiggerArray(int count)
        {
            //the old code iterated over the free space of the array, not over the items
            var dictionary = Create(count);
            var array = new KeyValuePair<int, string>[count + 5];

            dictionary.CopyTo(array, 2);

            Assert.That(array.Skip(2).Take(count).Select(x => x.Key).OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, count)));
            Assert.Throws<ArgumentException>(() => dictionary.CopyTo(new KeyValuePair<int, string>[count], 1));
            Assert.DoesNotThrow(() => new HybridDictionary<int, string>().CopyTo(Array.Empty<KeyValuePair<int, string>>(), 0));
        }

        [TestCase(2)]
        [TestCase(10)]
        public void PairContainsAndRemove_CheckValue(int count)
        {
            ICollection<KeyValuePair<int, string>> dictionary = Create(count);

            Assert.That(dictionary.Contains(new KeyValuePair<int, string>(1, "v1")), Is.True);
            Assert.That(dictionary.Contains(new KeyValuePair<int, string>(1, "other")), Is.False);
            Assert.That(dictionary.Remove(new KeyValuePair<int, string>(1, "other")), Is.False);
            Assert.That(dictionary.Count, Is.EqualTo(count));
            Assert.That(dictionary.Remove(new KeyValuePair<int, string>(1, "v1")), Is.True);
        }

        [Test]
        public void KeysAndValues_AreReadOnly()
        {
            var dictionary = Create(2);

            Assert.Throws<NotSupportedException>(() => dictionary.Keys.Add(5));
            Assert.Throws<NotSupportedException>(() => dictionary.Values.Add("x"));
        }

        [Test]
        public void Enumeration_ModifiedInListMode_Throws()
        {
            var dictionary = Create(2);

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var item in dictionary)
                    dictionary[item.Key + 100] = "x";
            });
        }

        [Test]
        public void Border_AddAndRemove_StaysInDictionaryMode()
        {
            //limit 4: 5 items switch to the dictionary, back only at 2 items
            var dictionary = Create(5);

            for (var i = 0; i < 10; i++)
            {
                dictionary.Remove(4);
                dictionary.Add(4, "v4");
            }

            Assert.That(dictionary.Count, Is.EqualTo(5));

            dictionary.Remove(4);
            dictionary.Remove(3);
            dictionary.Remove(2);

            //back in the list mode, the data is kept
            Assert.That(dictionary.Count, Is.EqualTo(2));
            Assert.That(dictionary[0], Is.EqualTo("v0"));
            Assert.That(dictionary[1], Is.EqualTo("v1"));
        }

        [TestCase(2)]
        [TestCase(10)]
        public void TryGetKey_ReturnsStoredInstance(int count)
        {
            var dictionary = new HybridDictionary<string, int>(StringComparer.OrdinalIgnoreCase, listLimit: 4);

            for (var i = 0; i < count; i++)
                dictionary.Add("Key" + i, i);

            Assert.That(dictionary.TryGetKey("KEY1", out var stored), Is.True);
            Assert.That(stored, Is.EqualTo("Key1"));
            Assert.That(dictionary.TryGetKey("missing", out _), Is.False);
        }
    }
}
