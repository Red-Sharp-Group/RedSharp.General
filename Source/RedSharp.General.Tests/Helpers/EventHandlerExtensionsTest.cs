using System;
using System.ComponentModel;
using RedSharp.General.Helpers;

namespace RedSharp.General.Tests.Helpers
{
    public class EventHandlerExtensionsTest
    {
        [Test]
        public void InvokeSafe_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            var isCalled = false;
            EventHandler? handler = null;

            handler += (sender, arguments) => throw new Exception();
            handler += (sender, arguments) => isCalled = true;

            // Act
            handler.InvokeSafe(this);

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void InvokeSafeGeneric_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            var isCalled = false;
            EventHandler<EventArgs>? handler = null;

            handler += (sender, arguments) => throw new Exception();
            handler += (sender, arguments) => isCalled = true;

            // Act
            handler.InvokeSafe(this, EventArgs.Empty);

            // Assert
            Assert.That(isCalled, Is.True);
        }

        [Test]
        public void InvokeSafeGeneric_NoSubscribers_ArgumentsCreatorIsNotCalled()
        {
            // Arrange
            var isCalled = false;
            EventHandler<EventArgs>? handler = null;

            // Act
            handler!.InvokeSafe(this, () =>
            {
                isCalled = true;
                return EventArgs.Empty;
            });

            // Assert
            Assert.That(isCalled, Is.False);
        }

        [Test]
        public void InvokeSafePropertyChanged_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            string? propertyName = null;
            PropertyChangedEventHandler? handler = null;

            handler += (sender, arguments) => throw new Exception();
            handler += (sender, arguments) => propertyName = arguments.PropertyName;

            // Act
            handler.InvokeSafe(this, "Name");

            // Assert
            Assert.That(propertyName, Is.EqualTo("Name"));
        }

        [Test]
        public void InvokeSafePropertyChanging_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            string? propertyName = null;
            PropertyChangingEventHandler? handler = null;

            handler += (sender, arguments) => throw new Exception();
            handler += (sender, arguments) => propertyName = arguments.PropertyName;

            // Act
            handler.InvokeSafe(this, "Name");

            // Assert
            Assert.That(propertyName, Is.EqualTo("Name"));
        }
    }
}
