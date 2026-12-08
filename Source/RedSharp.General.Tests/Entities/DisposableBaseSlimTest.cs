using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using RedSharp.General.Abstracts;

namespace RedSharp.General.Tests.Entities
{
    public class DisposableBaseSlimTest
    {
        private class SimpleDisposable : DisposableBaseSlim
        {
            public void ExampleMethod() => ThrowIfDisposed();
        }

        private class DisposableWithException : DisposableBaseSlim
        {
            protected override void InternalDispose(bool manual) => throw new Exception();
        }

        private class CountingDisposable : DisposableBaseSlim
        {
            public int DisposeCount;

            public bool? LastManual;

            protected override void InternalDispose(bool manual)
            {
                Interlocked.Increment(ref DisposeCount);

                LastManual = manual;
            }
        }

        private class FinalizableDisposable : DisposableBase
        { }

        /// <summary>
        /// Returns the class that declares the finalizer, <see cref="object"/> if there is no own finalizer in the hierarchy.
        /// </summary>
        private static Type GetFinalizerOwner(Type type)
        {
            return type.GetMethod("Finalize", BindingFlags.Instance | BindingFlags.NonPublic)!.DeclaringType!;
        }

        [Test]
        public void Finalizer_SlimHasNone_DisposableBaseHasOne()
        {
            // Arrange
            // Act
            // Assert
            Assert.That(GetFinalizerOwner(typeof(SimpleDisposable)), Is.EqualTo(typeof(object)));
            Assert.That(GetFinalizerOwner(typeof(FinalizableDisposable)), Is.EqualTo(typeof(DisposableBase)));
        }

        [Test]
        public void Hierarchy_DisposableBase_IsSlim()
        {
            // Arrange
            var item = new FinalizableDisposable();

            // Act
            // Assert
            Assert.That(item, Is.InstanceOf<DisposableBaseSlim>());
        }

        [Test]
        public void Dispose_CallTwice_InternalDisposeCalledOnceAndManually()
        {
            // Arrange
            var item = new CountingDisposable();

            // Act
            item.Dispose();
            item.Dispose();

            // Assert
            Assert.That(item.DisposeCount, Is.EqualTo(1));
            Assert.That(item.LastManual, Is.True);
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
        public void IsDisposed_DisposeObject_IsDisposedEqualsTrue()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            var before = item.IsDisposed;

            item.Dispose();

            // Assert
            Assert.That(before, Is.False);
            Assert.That(item.IsDisposed, Is.True);
        }

        [Test]
        public void ThrowIfDisposed_DisposeAndCallExampleMethod_ThrowObjectDisposedException()
        {
            // Arrange
            var item = new SimpleDisposable();

            // Act
            Assert.DoesNotThrow(item.ExampleMethod);

            item.Dispose();

            // Assert
            Assert.Throws<ObjectDisposedException>(item.ExampleMethod);
        }

        [Test]
        public void Dispose_DisposeObjectWithException_DoesNotThrowAndIsDisposed()
        {
            // Arrange
            var item = new DisposableWithException();

            // Act
            // Assert
            Assert.DoesNotThrow(item.Dispose);
            Assert.That(item.IsDisposed, Is.True);
        }
    }
}
