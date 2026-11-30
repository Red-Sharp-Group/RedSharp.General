using System;
using RedSharp.General.Collections.Abstracts;
using RedSharp.General.Collections.Enums;
using RedSharp.General.Helpers;

namespace RedSharp.General.Collections.Utils
{
    /// <summary>
    /// Compares <see cref="double"/> values exactly or by cells of a grid.
    /// </summary>
    /// <remarks>
    /// With a non-zero <see cref="Step"/> values are equal if they fall into the same cell of the grid,
    /// see <see cref="GridRounding"/>. Such equality is transitive, so the comparer can be used
    /// both for sorting and as a key comparer of hash collections.
    /// <br/>But it is NOT "the difference is less than the step": with step 0.1 and <see cref="GridRounding.Nearest"/>
    /// the values 0.149 and 0.151 are in different cells (not equal), while 0.051 and 0.149 are in the same one (equal).
    /// <br/>NaN is equal to NaN and smaller than any number, equal infinities are equal (as in <see cref="double.CompareTo(double)"/>).
    /// <br/>Values bigger than about <c>double.MaxValue * Step</c> fall into the infinite cell,
    /// and above about <c>2^53 * Step</c> cell indices lose precision and the comparison becomes exact.
    /// </remarks>
    public class DoubleComparer : ComparerBase<double>
    {
        /// <summary>
        /// Default instance with exact comparison and ascending order.
        /// </summary>
        public static readonly DoubleComparer Ascending = new DoubleComparer(0, true);

        /// <summary>
        /// Default instance with exact comparison and descending order.
        /// </summary>
        public static readonly DoubleComparer Descending = new DoubleComparer(0, false);

        /// <param name="step">The size of a grid cell. 0 means exact comparison.</param>
        /// <param name="isAscending">The order of comparison.</param>
        /// <param name="rounding">Defines how values are placed to cells, see <see cref="GridRounding"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">If the step is less than zero, NaN, infinity or the rounding is unknown.</exception>
        public DoubleComparer(double step, bool isAscending = true, GridRounding rounding = GridRounding.Nearest) : base(isAscending)
        {
            NumericGuard.ThrowIfLessZero(step, nameof(step));

            //x / infinity is 0 for any finite x, so all numbers would be equal
            if (double.IsInfinity(step))
                throw new ArgumentOutOfRangeException(nameof(step));

            if (rounding != GridRounding.Nearest && rounding != GridRounding.Floor && rounding != GridRounding.Ceiling)
                throw new ArgumentOutOfRangeException(nameof(rounding));

            Step = step;
            Rounding = rounding;
        }

        /// <summary>
        /// The size of a grid cell, 0 means exact comparison.
        /// </summary>
        public double Step { get; }

        /// <summary>
        /// Defines how values are placed to cells.
        /// </summary>
        public GridRounding Rounding { get; }

        /// <summary>
        /// Returns the index of the grid cell for the value, or the value itself for exact comparison.
        /// </summary>
        /// <remarks>
        /// Indices are compared directly, multiplying them back by the step would add a rounding error.
        /// </remarks>
        private double ToCell(double value)
        {
            if (Step == 0)
                return value;

            var scaled = value / Step;

            switch (Rounding)
            {
                case GridRounding.Floor:
                    return Math.Floor(scaled);
                case GridRounding.Ceiling:
                    return Math.Ceiling(scaled);
                default:
                    //the default ToEven rounds 2.5 to 2 but 3.5 to 4, so half of the borders would behave differently
                    return Math.Round(scaled, MidpointRounding.AwayFromZero);
            }
        }

        protected override int InternalCompare(double first, double second)
        {
            //NaN is equal to NaN and smaller than any number, the same as double.CompareTo
            if (double.IsNaN(first) || double.IsNaN(second))
                return first.CompareTo(second);

            return ToCell(first).CompareTo(ToCell(second));
        }

        protected override int InternalGetHashCode(double item)
        {
            //all NaNs are equal by comparison, but on .Net Framework they can have different hashes
            if (double.IsNaN(item))
                return double.NaN.GetHashCode();

            var cell = ToCell(item);

            //-0.0 and 0.0 are the same cell
            if (cell == 0)
                return 0;

            return cell.GetHashCode();
        }
    }
}
