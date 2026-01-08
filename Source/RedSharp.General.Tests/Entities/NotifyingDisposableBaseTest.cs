using System;
using RedSharp.General.Abstracts;

namespace RedSharp.General.Tests.Entities
{
    public class NotifyingDisposableBaseTest
    {
        private class SimpleDisposable : NotifyingDisposableBase
        { }

        private class DisposableWithException : NotifyingDisposableBase
        {
            protected override void InternalDispose(bool manual) => throw new Exception();
        }

        [Test]
        public void DisposingEvent_DisposeObject_WasCalled()
        {
            // Arrange
            var item = new SimpleDisposable();
            var isCalled = false;

            // Act
            item.Disposing += (sender, arguments) => isCalled = true;
            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void DisposingEvent_DisposeObjectWithException_WasCalled()
        {
            // Arrange
            var item = new DisposableWithException();
            var isCalled = false;

            // Act
            item.Disposing += (sender, arguments) => isCalled = true;
            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void DisposingEvent_DisposeObject_WasCalledBeforeDisposing()
        {
            // Arrange
            var item = new SimpleDisposable();
            var isCalled = false;
            var isDisposed = false;

            // Act
            item.Disposing += (sender, arguments) =>
            {
                isCalled = true;
                isDisposed = item.IsDisposed;
            };

            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
            Assert.That(isDisposed, Is.False);
        }

        [Test]
        public void DisposedEvent_DisposeObject_WasCalled()
        {
            // Arrange
            var item = new SimpleDisposable();
            var isCalled = false;

            // Act
            item.Disposed += (sender, arguments) => isCalled = true;
            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void DisposedEvent_DisposeObjectWithException_WasCalled()
        {
            // Arrange
            var item = new DisposableWithException();
            var isCalled = false;

            // Act
            item.Disposed += (sender, arguments) => isCalled = true;
            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void DisposedEvent_DisposeObject_WasCalledAfterDisposing()
        {
            // Arrange
            var item = new SimpleDisposable();
            var isCalled = false;
            var isDisposed = false;

            // Act
            item.Disposed += (sender, arguments) =>
            {
                isCalled = true;
                isDisposed = item.IsDisposed;
            };

            item.Dispose();

            // Assert
            Assert.That(isCalled, Is.True);
            Assert.That(isDisposed, Is.True);
        }
    }
}