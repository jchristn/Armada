namespace Armada.Tui.Widgets
{
    using System;

    /// <summary>
    /// The letter keys every <see cref="ArmadaGrid{T}"/> handles itself (sort, columns, page, page size and mark). A screen
    /// with a grid gives its own acts other keys: the grid has the focus and takes these first, and its paging bar names them.
    /// </summary>
    public static class GridKeys
    {
        /// <summary>
        /// The keys.
        /// </summary>
        public const string All = " sSc<>zZ";

        /// <summary>
        /// True when the grid handles the key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>True for a key of the grid.</returns>
        public static bool Contains(char key)
        {
            return All.Contains(key, StringComparison.Ordinal);
        }
    }
}
