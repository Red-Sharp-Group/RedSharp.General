using System;
using System.Reflection;
using RedSharp.General.Abstracts;
using RedSharp.General.Models;

namespace RedSharp.General.Tests.Entities
{
    public class NotifyingDisposableBaseSlimTest
    {
        private class SimpleDisposable : NotifyingDisposableBaseSlim
        { }

        private class FinalizableDisposable : NotifyingDisposableBase
        { }

        private class DisposableWithException : NotifyingDisposableBaseSlim
        {
            protected override void InternalDispose(bool manual) => throw new Exception();
        }

        private static Type GetFinalizerOwner(Type type)
        {
            return type.GetMethod("Finalize", BindingFlags.Instance | BindingFlags.NonPublic)!.DeclaringType!;
        }

        [Test]
        public void Finalizer_SlimHasNone_NotifyingDisposableBaseHasOne()
        {
            // Arrange
            // Act
            // Assert
            Assert.That(GetFinalizerOwner(typeof(SimpleDisposable)), Is.EqualTo(typeof(object)));
            Assert.That(GetFinalizerOwner(typeof(FinalizableDisposable)), Is.EqualTo(typeof(NotifyingDisposableBase)));
        }

        [Test]
        public void Hierarchy_NotifyingDisposableBase_IsSlimButNotDisposableBase()
        {
            // Arrange
            var item = new FinalizableDisposable();

            // Act
            // Assert
            Assert.That(item, Is.InstanceOf<NotifyingDisposableBaseSlim>());
            Assert.That(item, Is.Not.InstanceOf<DisposableBase>());
        }

        [Test]
        public void Events_DisposeObject_CalledInOrderAndManually()
        {
            // Arrange
            var item = new SimpleDisposable();
            var disposingArguments = (DisposeEventArgs?)null;
            var disposedArguments = (DisposeEventArgs?)null;
            var isDisposedInDisposing = true;
            var isDisposedInDisposed = false;

            item.Disposing += (sender, arguments) =>
            {
                disposingArguments = arguments;
                isDisposedInDisposing = item.IsDisposed;
            };

            item.Disposed += (sender, arguments) =>
            {
                disposedArguments = arguments;
                isDisposedInDisposed = item.IsDisposed;
            };

            // Act
            item.Dispose();

            // Assert
            Assert.That(disposingArguments?.IsManual, Is.True);
            Assert.That(disposedArguments?.IsManual, Is.True);
            Assert.That(isDisposedInDisposing, Is.False);
            Assert.That(isDisposedInDisposed, Is.True);
        }

        [Test]
        public void Events_DisposeTwice_CalledOnce()
        {
            // Arrange
            var item = new SimpleDisposable();
            var disposingCount = 0;
            var disposedCount = 0;

            item.Disposing += (sender, arguments) => disposingCount++;
            item.Disposed += (sender, arguments) => disposedCount++;

            // Act
            item.Dispose();
            item.Dispose();

            // Assert
            Assert.That(disposingCount, Is.EqualTo(1));
            Assert.That(disposedCount, Is.EqualTo(1));
        }

        [Test]
        public void Events_DisposeObjectWithException_BothCalled()
        {
            // Arrange
            var item = new DisposableWithException();
            var isDisposingCalled = false;
            var isDisposedCalled = false;

            item.Disposing += (sender, arguments) => isDisposingCalled = true;
            item.Disposed += (sender, arguments) => isDisposedCalled = true;

            // Act
            item.Dispose();

            // Assert
            Assert.That(isDisposingCalled, Is.True);
            Assert.That(isDisposedCalled, Is.True);
        }

        [Test]
        public void Events_SubscriberThrows_DisposeIsNotStopped()
        {
            // Arrange
            var item = new SimpleDisposable();

            item.Disposing += (sender, arguments) => throw new Exception();

            // Act
            // Assert
            Assert.DoesNotThrow(item.Dispose);
            Assert.That(item.IsDisposed, Is.True);
        }
    }
}
