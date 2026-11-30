namespace RedSharp.General.Collections.Enums
{
    /// <summary>
    /// Defines how a value is placed to a cell of the grid, the cell index is <c>value / step</c> rounded by this mode.
    /// </summary>
    /// <remarks>
    /// Division of doubles is not exact: <c>0.3 / 0.1</c> is <c>2.9999999999999996</c>.
    /// With <see cref="Floor"/> and <see cref="Ceiling"/> the cell borders lie on multiples of the step,
    /// so "round" values like 0.3 can fall into the neighbour cell.
    /// With <see cref="Nearest"/> such values lie in the centers of cells, far from borders.
    /// </remarks>
    public enum GridRounding
    {
        /// <summary>
        /// To the nearest cell, midpoints go away from zero: with step 0.1 the cell 1 is [0.05, 0.15).
        /// </summary>
        Nearest,

        /// <summary>
        /// Down to the negative infinity: with step 0.1 the cell 1 is [0.1, 0.2).
        /// </summary>
        Floor,

        /// <summary>
        /// Up to the positive infinity: with step 0.1 the cell 1 is (0.0, 0.1].
        /// </summary>
        Ceiling,
    }
}
