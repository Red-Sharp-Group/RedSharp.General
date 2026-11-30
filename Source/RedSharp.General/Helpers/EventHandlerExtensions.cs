using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace RedSharp.General.Helpers
{
    public static class EventHandlerExtensions
    {
        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// </summary>
        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this EventHandler @event, object sender)
        {
            if (@event == null)
                return;

            foreach (EventHandler handler in @event.GetInvocationList())
            {
                try
                {
                    handler.Invoke(sender, EventArgs.Empty);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// </summary>
        /// <remarks>
        /// The method receives the argument creation function, that will not be called if there is no subscribers to the event.
        /// <br/>Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe<TArgument>(this EventHandler<TArgument> @event, object sender, Func<TArgument> argumentsCreator)
        {
            if (@event == null)
                return;

            TArgument argument;

            try
            {
                argument = argumentsCreator.Invoke();
            }
            catch (Exception exception)
            {
                TraceException(exception);

                return;
            }

            InvokeSafe(@event, sender, argument);
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// </summary>
        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe<TArgument>(this EventHandler<TArgument> @event, object sender, TArgument argument)
        {
            if (@event == null)
                return;

            foreach (EventHandler<TArgument> handler in @event.GetInvocationList())
            {
                try
                {
                    handler.Invoke(sender, argument);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// <br/>Specially optimized version for the <see cref="PropertyChangingEventHandler"/>
        /// </summary>
        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangingEventHandler @event, object sender, string property)
        {
            if (@event != null && property != null)
                InvokeSafe(@event, sender, new PropertyChangingEventArgs(property));
        }

        /// <inheritdoc cref="InvokeSafe(PropertyChangingEventHandler, object, string)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangingEventHandler @event, object sender, PropertyChangingEventArgs arguments)
        {
            if (@event == null)
                return;

            foreach (PropertyChangingEventHandler handler in @event.GetInvocationList())
            {
                try
                {
                    handler.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// <br/>Specially optimized version for the <see cref="PropertyChangedEventHandler"/>
        /// </summary>
        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangedEventHandler @event, object sender, string property)
        {
            if (@event != null && property != null)
                InvokeSafe(@event, sender, new PropertyChangedEventArgs(property));
        }

        /// <inheritdoc cref="InvokeSafe(PropertyChangedEventHandler, object, string)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangedEventHandler @event, object sender, PropertyChangedEventArgs arguments)
        {
            if (@event == null)
                return;

            foreach (PropertyChangedEventHandler handler in @event.GetInvocationList())
            {
                try
                {
                    handler.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }

        private static void TraceException(Exception exception)
        {
            Trace.WriteLine(exception.Message);
            Trace.WriteLine(exception.StackTrace);
        }
    }
}
