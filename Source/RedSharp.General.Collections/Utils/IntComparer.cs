using RedSharp.General.Collections.Abstracts;

namespace RedSharp.General.Collections.Utils
{
    /// <summary>
    /// Compares <see cref="int"/> values in the ascending or descending order.
    /// </summary>
    public class IntComparer : ComparerBase<int>
    {
        /// <summary>
        /// Default instance with ascending order.
        /// </summary>
        public static readonly IntComparer Ascending = new IntComparer(true);

        /// <summary>
        /// Default instance with descending order.
        /// </summary>
        public static readonly IntComparer Descending = new IntComparer(false);

        public IntComparer(bool isAscending = true) : base(isAscending)
        { }

        protected override int InternalCompare(int first, int second)
        {
            //not "first - second": it overflows, for example int.MinValue - 1 becomes int.MaxValue
            return first.CompareTo(second);
        }
    }
}
