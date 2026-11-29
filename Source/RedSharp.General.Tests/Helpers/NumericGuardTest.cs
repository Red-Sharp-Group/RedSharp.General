using System;
using RedSharp.General.Helpers;

namespace RedSharp.General.Tests.Helpers
{
    public class NumericGuardTest
    {
        [Test]
        public void ThrowIfNotEqual_DifferentValues_MessageSaysValueHasToBeEqual()
        {
            // Arrange
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfNotEqual(1L, 2L, "value"));

            // Assert
            Assert.That(exception!.Message, Does.Not.Contain("cannot be equal"));
        }

        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        [TestCase(1.5)]
        public void ThrowIfEqual_SameDoubleValues_Throws(double value)
        {
            // Arrange
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfEqual(value, value, "value"));
        }

        [TestCase(double.PositiveInfinity)]
        [TestCase(1.5)]
        public void ThrowIfNotEqual_SameDoubleValues_DoesNotThrow(double value)
        {
            // Arrange
            // Act
            // Assert
            Assert.DoesNotThrow(() => NumericGuard.ThrowIfNotEqual(value, value, "value"));
        }

        [Test]
        public void ThrowIfNotEqual_NaN_Throws()
        {
            // Arrange
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfNotEqual(double.NaN, double.NaN, "value"));
        }

        [Test]
        public void DoubleComparisonGuards_NaN_Throw()
        {
            // Arrange
            var value = double.NaN;

            // Act
            // Assert
            Assert.Multiple(() =>
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLess(value, 0.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLessOrEqual(value, 0.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfGreater(value, 0.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfGreaterOrEqual(value, 0.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLessZero(value, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLessOrEqualZero(value, "value"));
            });
        }

        [Test]
        public void DoubleComparisonGuards_ValidValues_DoNotThrow()
        {
            // Arrange
            // Act
            // Assert
            Assert.Multiple(() =>
            {
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfLess(1.0, 1.0, "value"));
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfLessOrEqual(1.1, 1.0, "value"));
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfGreater(1.0, 1.0, "value"));
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfGreaterOrEqual(0.9, 1.0, "value"));
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfLessZero(0.0, "value"));
                Assert.DoesNotThrow(() => NumericGuard.ThrowIfLessOrEqualZero(double.Epsilon, "value"));
            });
        }

        [Test]
        public void DoubleComparisonGuards_EqualValues_ThrowForOrEqualVariants()
        {
            // Arrange
            // Act
            // Assert
            Assert.Multiple(() =>
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLessOrEqual(1.0, 1.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfGreaterOrEqual(1.0, 1.0, "value"));
                Assert.Throws<ArgumentOutOfRangeException>(() => NumericGuard.ThrowIfLessOrEqualZero(0.0, "value"));
            });
        }
    }
}
