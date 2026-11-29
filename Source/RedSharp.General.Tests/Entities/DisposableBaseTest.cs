using System;
using System.Threading;
using System.Threading.Tasks;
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

        private class CountingDisposable : DisposableBase
        {
            public int DisposeCount;

            protected override void InternalDispose(bool manual) => Interlocked.Increment(ref DisposeCount);
        }

        private class RecursiveDisposable : DisposableBase
        {
            public int DisposeCount;

            protected override void InternalDispose(bool manual)
            {
                DisposeCount++;

                Dispose();
            }
        }

        private class DependentDisposable : DisposableBase
        {
            private readonly DisposableBase _owner;

            public DependentDisposable(DisposableBase owner) => _owner = owner;

            public bool IsInternalDisposeCalled { get; private set; }

            public override bool IsDisposed => base.IsDisposed || _owner.IsDisposed;

            protected override void InternalDispose(bool manual) => IsInternalDisposeCalled = true;
        }

        [Test]
        public void Dispose_CallTwice_InternalDisposeCalledOnce()
        {
            // Arrange
            var item = new CountingDisposable();

            // Act
            item.Dispose();
            item.Dispose();

            // Assert
            Assert.That(item.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_CallFromInternalDispose_InternalDisposeCalledOnce()
        {
            // Arrange
            var item = new RecursiveDisposable();

            // Act
            item.Dispose();

            // Assert
            Assert.That(item.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_CallConcurrently_InternalDisposeCalledOnce()
        {
            // Arrange
            var item = new CountingDisposable();

            // Act
            Parallel.For(0, 64, _ => item.Dispose());

            // Assert
            Assert.That(item.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_OverriddenIsDisposedAlreadyTrue_InternalDisposeIsCalled()
        {
            // Arrange
            var owner = new SimpleDisposable();
            var item = new DependentDisposable(owner);

            // Act
            owner.Dispose();
            item.Dispose();

            // Assert
            Assert.That(item.IsInternalDisposeCalled, Is.True);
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