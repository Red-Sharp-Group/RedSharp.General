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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this EventHandler @event, object sender)
        {
            if (@event != null)
            {
                try
                {
                    @event.Invoke(sender, EventArgs.Empty);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// </summary>
        /// <remarks>
        /// The method receives the argument creation function, that will not be called if there is no subscribers to the event
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe<TArgument>(this EventHandler<TArgument> @event, object sender, Func<TArgument> argumentsCreator)
        {
            if (@event != null)
                InvokeSafe(@event, sender, argumentsCreator.Invoke());
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe<TArgument>(this EventHandler<TArgument> @event, object sender, TArgument argument)
        {
            if (@event != null)
            {
                try
                {
                    @event.Invoke(sender, argument);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }

        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// <br/>Specially optimized version for the <see cref="PropertyChangingEventHandler"/>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangingEventHandler @event, object sender, string property)
        {
            if (@event != null && property != null)
            {
                try
                {
                    var arguments = new PropertyChangingEventArgs(property);

                    @event.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }

        /// <inheritdoc cref="InvokeSafe(PropertyChangingEventHandler, object, string)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangingEventHandler @event, object sender, PropertyChangingEventArgs arguments)
        {
            if (@event != null)
            {
                try
                {
                    @event.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }


        /// <summary>
        /// Calls the event in the try {...} catch {...}
        /// <br/>Specially optimized version for the <see cref="PropertyChangedEventHandler"/>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangedEventHandler @event, object sender, string property)
        {
            if (@event != null && property != null)
            {
                try
                {
                    var arguments = new PropertyChangedEventArgs(property);

                    @event.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }

        /// <inheritdoc cref="InvokeSafe(PropertyChangedEventHandler, object, string)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void InvokeSafe(this PropertyChangedEventHandler @event, object sender, PropertyChangedEventArgs arguments)
        {
            if (@event != null)
            {
                try
                {
                    @event.Invoke(sender, arguments);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine(exception.Message);
                    Trace.WriteLine(exception.StackTrace);
                }
            }
        }
    }
}
