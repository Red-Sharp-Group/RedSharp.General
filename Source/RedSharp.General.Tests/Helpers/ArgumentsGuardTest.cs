using System;
using RedSharp.General.Helpers;

namespace RedSharp.General.Tests.Helpers
{
    public class ArgumentsGuardTest
    {
        [TestCase(null)]
        [TestCase("")]
        public void ThrowIfNullOrEmpty_EmptyString_ParamNameIsArgumentName(string? text)
        {
            // Arrange
            // Act
            var exception = Assert.Throws<ArgumentException>(() => ArgumentsGuard.ThrowIfNullOrEmpty(text!, "text"));

            // Assert
            Assert.That(exception!.ParamName, Is.EqualTo("text"));
        }

        [TestCase(null)]
        [TestCase("   ")]
        public void ThrowIfNullOrWhiteSpace_WhiteSpaceString_ParamNameIsArgumentName(string? text)
        {
            // Arrange
            // Act
            var exception = Assert.Throws<ArgumentException>(() => ArgumentsGuard.ThrowIfNullOrWhiteSpace(text!, "text"));

            // Assert
            Assert.That(exception!.ParamName, Is.EqualTo("text"));
        }

        [Test]
        public void ThrowIfNullOrEmpty_EmptyCollection_ParamNameIsArgumentName()
        {
            // Arrange
            var items = Array.Empty<int>();

            // Act
            var exception = Assert.Throws<ArgumentException>(() => ArgumentsGuard.ThrowIfNullOrEmpty(items, "items"));

            // Assert
            Assert.That(exception!.ParamName, Is.EqualTo("items"));
        }

        [Test]
        public void ThrowIfNullOrWhiteSpace_CollectionOfNulls_ParamNameIsArgumentName()
        {
            // Arrange
            var items = new object?[] { null, null };

            // Act
            var exception = Assert.Throws<ArgumentException>(() => ArgumentsGuard.ThrowIfNullOrWhiteSpace(items!, "items"));

            // Assert
            Assert.That(exception!.ParamName, Is.EqualTo("items"));
        }

        [Test]
        public void ThrowIfNullOrEmpty_CallerArgumentExpression_ParamNameIsVariableName()
        {
            // Arrange
            var someText = string.Empty;

            // Act
            var exception = Assert.Throws<ArgumentException>(() => ArgumentsGuard.ThrowIfNullOrEmpty(someText));

            // Assert
            Assert.That(exception!.ParamName, Is.EqualTo(nameof(someText)));
        }
    }
}
