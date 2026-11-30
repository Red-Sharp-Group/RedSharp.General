using System;
using System.Collections.Generic;
using System.Linq;
using RedSharp.General.Collections.Enums;
using RedSharp.General.Collections.Utils;

namespace RedSharp.General.Collections.Tests.Utils
{
    public class DoubleComparerTest
    {
        [Test]
        public void Exact_NaNAndInfinity_AsCompareTo()
        {
            var comparer = DoubleComparer.Ascending;

            var values = new[] { double.NaN, double.NegativeInfinity, -1, 0, 1, double.PositiveInfinity };

            foreach (var first in values)
                foreach (var second in values)
                    Assert.That(Math.Sign(comparer.Compare(first, second)), Is.EqualTo(first.CompareTo(second)), $"{first} vs {second}");
        }

        [Test]
        public void Exact_ZeroAndNegativeZero_SameHash()
        {
            var comparer = DoubleComparer.Ascending;

            Assert.That(comparer.Equals(0.0, -0.0), Is.True);
            Assert.That(comparer.GetHashCode(0.0), Is.EqualTo(comparer.GetHashCode(-0.0)));
        }

        [TestCase(GridRounding.Nearest, 0.051, 0.149, true)]
        [TestCase(GridRounding.Nearest, 0.149, 0.151, false)]
        [TestCase(GridRounding.Floor, 0.10, 0.19, true)]
        [TestCase(GridRounding.Floor, 0.19, 0.21, false)]
        [TestCase(GridRounding.Ceiling, 0.149, 0.2, true)]
        [TestCase(GridRounding.Ceiling, 0.09999, 0.1, true)]
        public void Grid_EqualityBySameCell(GridRounding rounding, double first, double second, bool expected)
        {
            var comparer = new DoubleComparer(0.1, true, rounding);

            Assert.That(comparer.Equals(first, second), Is.EqualTo(expected));

            if (expected)
                Assert.That(comparer.GetHashCode(first), Is.EqualTo(comparer.GetHashCode(second)));
        }

        [Test]
        public void Nearest_RoundValues_AreNotBrokenByDivisionError()
        {
            //0.3 / 0.1 is 2.9999999999999996, Nearest still puts it into the cell 3
            var comparer = new DoubleComparer(0.1, true, GridRounding.Nearest);

            Assert.That(comparer.Equals(0.3, 0.31), Is.True);
            Assert.That(comparer.Equals(0.3, 0.29), Is.True);
        }

        [Test]
        public void Grid_WorksAsDictionaryKey()
        {
            var dictionary = new Dictionary<double, string>(new DoubleComparer(0.1));

            dictionary[0.101] = "A";

            Assert.That(dictionary.ContainsKey(0.099), Is.True);
            Assert.That(dictionary.ContainsKey(0.151), Is.False);
        }

        [Test]
        public void Grid_SortingIsConsistent()
        {
            var random = new Random(42);
            var values = Enumerable.Range(0, 1000).Select(_ => random.NextDouble()).ToArray();

            Assert.DoesNotThrow(() => Array.Sort(values, new DoubleComparer(0.1)));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidStep_Throws(double step)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoubleComparer(step));
        }

        [Test]
        public void UnknownRounding_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoubleComparer(0.1, true, (GridRounding)42));
        }
    }
}
