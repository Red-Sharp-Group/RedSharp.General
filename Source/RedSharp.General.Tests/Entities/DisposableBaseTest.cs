using System;
using RedSharp.General.Abstracts;

namespace RedSharp.General.Tests.Entities
{
    public class DisposableBaseTest
    {
        private class SimpleDisposable : DisposableBase
        {
            public void ExampleMethod() => ThrowIfDisposed();
        }

        private class DisposableWithException : DisposableBase
        {
            protected override void InternalDispose(bool manual) => throw new Exception();
        }

        [Test]
        public void IsDisposed_DoNotDisposeObject_IsDisposedEqualsTrue()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            //NOTHING

            // Assert
            Assert.That(item.IsDisposed, Is.False);
        }

        [Test]
        public void IsDisposed_DisposeObject_IsDisposedEqualsTrue()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            item.Dispose();

            // Assert
            Assert.That(item.IsDisposed, Is.True);
        }

        [Test]
        public void ThrowIfDisposed_CallExampleMethod_DoesNotThrow()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            // Assert
            Assert.DoesNotThrow(item.ExampleMethod);
        }

        [Test]
        public void ThrowIfDisposed_DisposeAndCallExampleMethod_ThrowObjectDisposedException()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            item.Dispose();

            // Assert
            Assert.Throws<ObjectDisposedException>(item.ExampleMethod);
        }

        [Test]
        public void Dispose_DisposeObjectWithException_DoesNotThrow()
        {
            // Arrange
            var item = new DisposableWithException();

            // Act
            // Assert
            Assert.DoesNotThrow(item.Dispose);
        }

        [Test]
        public void IsDisposed_DisposeObjectWithException_IsDisposedEqualsTrue()
        {
            // Arrange
            var item = new DisposableWithException();

            // Act
            item.Dispose();

            // Assert
            Assert.That(item.IsDisposed, Is.True);
        }
    }
}