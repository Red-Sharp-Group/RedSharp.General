using System;
using System.Collections;
using System.Collections.Generic;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections.Abstracts
{
    /// <summary>
    /// Base class that accumulates comparing functionality in one object.
    /// </summary>
    /// <remarks>
    /// Null is always the smallest value (as in <see cref="Comparer{T}.Default"/>),
    /// so in the descending order nulls go last.
    /// <br/><see cref="InternalCompare"/> and <see cref="InternalGetHashCode"/> never receive null.
    /// <br/>Inheritors have to keep <see cref="InternalGetHashCode"/> consistent with <see cref="InternalCompare"/>:
    /// items that are equal by comparison must have the same hash code.
    /// </remarks>
    public abstract class ComparerBase<TItem> : IComparer<TItem>, IEqualityComparer<TItem>, IComparer, IEqualityComparer
    {
        public bool IsAscending { get; }

        //=========================================================================//
        //COMPARING

        /// <inheritdoc/>
        public int Compare(TItem first, TItem second)
        {
            //for value types the JIT removes these checks
            if (first == null || second == null)
                return CompareNulls(first == null, second == null);

            //swapping instead of negation: -int.MinValue overflows and stays negative
            return IsAscending ? InternalCompare(first, second) : InternalCompare(second, first);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentException">If an argument is not null and not <typeparamref name="TItem"/>.</exception>
        int IComparer.Compare(object first, object second)
        {
            if (first == null || second == null)
                return CompareNulls(first == null, second == null);

            ArgumentsGuard.ThrowIfNotType(first, out TItem firstItem, nameof(first));
            ArgumentsGuard.ThrowIfNotType(second, out TItem secondItem, nameof(second));

            return Compare(firstItem, secondItem);
        }

        //=========================================================================//
        //EQUALITY

        /// <inheritdoc/>
        public bool Equals(TItem first, TItem second)
        {
            return Compare(first, second) == 0;
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentException">If an argument is not null and not <typeparamref name="TItem"/>.</exception>
        bool IEqualityComparer.Equals(object first, object second)
        {
            return ((IComparer)this).Compare(first, second) == 0;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Returns 0 for null, as <see cref="EqualityComparer{T}.Default"/> does.
        /// </remarks>
        public int GetHashCode(TItem item)
        {
            if (item == null)
                return 0;

            return InternalGetHashCode(item);
        }

        /// <inheritdoc/>
        /// <exception cref="ArgumentException">If the argument is not null and not <typeparamref name="TItem"/>.</exception>
        int IEqualityComparer.GetHashCode(object item)
        {
            if (item == null)
                return 0;

            ArgumentsGuard.ThrowIfNotType(item, out TItem casted, nameof(item));

            return GetHashCode(casted);
        }

        //=========================================================================//
        //PRIVATE

        /// <summary>
        /// Null is the smallest value, the order is applied after.
        /// </summary>
        private int CompareNulls(bool firstIsNull, bool secondIsNull)
        {
            int result;

            if (firstIsNull && secondIsNull)
                result = 0;
            else if (firstIsNull)
                result = -1;
            else
                result = 1;

            //result is only -1, 0 or 1, so the negation is safe here
            return IsAscending ? result : -result;
        }

        //=========================================================================//
        //PROTECTED

        protected ComparerBase(bool isAscending = true)
        {
            IsAscending = isAscending;
        }

        /// <summary>
        /// Compares two items in the ascending order, the descending order is applied by the base class.
        /// </summary>
        /// <remarks>
        /// Never receives null.
        /// </remarks>
        protected abstract int InternalCompare(TItem first, TItem second);

        /// <summary>
        /// Returns the hash code of the item, it has to be consistent with <see cref="InternalCompare"/>.
        /// </summary>
        /// <remarks>
        /// Never receives null.
        /// </remarks>
        protected virtual int InternalGetHashCode(TItem item)
        {
            return item.GetHashCode();
        }
    }
}
