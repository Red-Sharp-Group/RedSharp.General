using System;
using System.Collections.Generic;
using System.Linq;

namespace RedSharp.General.Unmanaged.Tests.Helpers
{
    public class UnmanagedLinqTest
    {
        private static IEnumerable<int> OneShot(int count, Action onEnumerate)
        {
            onEnumerate();

            for (int i = 0; i < count; i++)
                yield return i * 10;
        }

        [Test]
        public void ToUnmanagedList_CopiesItems_AndEnumeratesOnce()
        {
            //the old code wrote via the indexer while Count was 0 and threw on the first item
            var enumerations = 0;

            using var list = OneShot(5, () => enumerations++).ToUnmanagedList();

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(list.Count, Is.EqualTo(5));
            Assert.That(list.ToArray(), Is.EqualTo(new[] { 0, 10, 20, 30, 40 }));
        }

        [Test]
        public void ToUnmanagedList_Empty_GivesEmptyList()
        {
            using var list = Enumerable.Empty<int>().ToUnmanagedList();

            Assert.That(list.Count, Is.EqualTo(0));

            list.Add(7);

            Assert.That(list[0], Is.EqualTo(7));
        }

        [Test]
        public void ToUnmanagedBuffer_CopiesItems_AndEnumeratesOnce()
        {
            var enumerations = 0;

            using var buffer = OneShot(4, () => enumerations++).ToUnmanagedBuffer();

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 0, 10, 20, 30 }));
        }

        [Test]
        public void InvalidInput_Throws()
        {
            Assert.Throws<ArgumentException>(() => Enumerable.Empty<int>().ToUnmanagedBuffer());
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<int>)null!).ToUnmanagedBuffer());
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<int>)null!).ToUnmanagedList());
        }
    }
}
