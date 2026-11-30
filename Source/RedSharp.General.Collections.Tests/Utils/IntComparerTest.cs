using System.Collections;
using System.Linq;
using RedSharp.General.Collections.Utils;

namespace RedSharp.General.Collections.Tests.Utils
{
    public class IntComparerTest
    {
        [TestCase(int.MinValue, 1, -1)]
        [TestCase(int.MaxValue, -1, 1)]
        [TestCase(5, 5, 0)]
        public void Ascending_DoesNotOverflow(int first, int second, int expected)
        {
            Assert.That(IntComparer.Ascending.Compare(first, second), Is.EqualTo(expected));
        }

        [Test]
        public void Descending_ReversesOrder()
        {
            var items = new[] { int.MinValue, 0, int.MaxValue, -1, 1 };

            var sorted = items.OrderBy(x => x, IntComparer.Descending).ToArray();

            Assert.That(sorted, Is.EqualTo(new[] { int.MaxValue, 1, 0, -1, int.MinValue }));
        }

        [Test]
        public void NonGeneric_HandlesNullAndWrongType()
        {
            IComparer comparer = IntComparer.Ascending;
            IEqualityComparer equality = IntComparer.Ascending;

            Assert.That(comparer.Compare(null, 5), Is.EqualTo(-1));
            Assert.That(comparer.Compare(5, null), Is.EqualTo(1));
            Assert.That(comparer.Compare(null, null), Is.EqualTo(0));
            Assert.That(((IComparer)IntComparer.Descending).Compare(null, 5), Is.EqualTo(1));

            Assert.That(equality.Equals(null, null), Is.True);
            Assert.That(equality.GetHashCode(null!), Is.EqualTo(0));

            Assert.Throws<System.ArgumentException>(() => comparer.Compare("5", 5));
        }
    }
}
