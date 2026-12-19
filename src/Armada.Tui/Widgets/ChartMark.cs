namespace Armada.Tui.Widgets
{
    using System;

    /// <summary>
    /// Marks drawn with text in one line, for a chart row or a grid cell: a bar, and a rate in the interval it lies in. Both
    /// are told apart by their signs and not by color.
    /// </summary>
    public static class ChartMark
    {
        #region Public-Methods

        /// <summary>
        /// A bar that says how large a value is beside the largest one.
        /// </summary>
        /// <param name="value">Value. <c>Double.NaN</c> means there is none, and nothing is drawn.</param>
        /// <param name="maximum">Value of a whole bar.</param>
        /// <param name="cells">Cells of a whole bar.</param>
        /// <param name="ascii">True to use ASCII signs only.</param>
        /// <returns>The bar, without trailing space; empty for a value that is zero or missing.</returns>
        public static string Bar(double value, double maximum, int cells, bool ascii)
        {
            if (Double.IsNaN(value) || value <= 0 || maximum <= 0 || cells < 1) return "";
            return new string(ascii ? '#' : '\u2588', Math.Clamp((int)Math.Round(value / maximum * cells), 1, cells));
        }

        /// <summary>
        /// A rate on a scale from 0 to 1: the dot is the rate, the brackets are the ends of its interval. A wide interval says
        /// that few were counted.
        /// </summary>
        /// <param name="rate">Rate from 0 to 1. <c>Double.NaN</c> means there is none, and nothing is drawn.</param>
        /// <param name="lower">Lower end, or <c>Double.NaN</c>.</param>
        /// <param name="upper">Upper end, or <c>Double.NaN</c>.</param>
        /// <param name="cells">Cells of the scale.</param>
        /// <param name="ascii">True to use ASCII signs only.</param>
        /// <returns>The scale with its marks, as wide as <paramref name="cells"/>; empty without a rate.</returns>
        public static string Interval(double rate, double lower, double upper, int cells, bool ascii)
        {
            if (Double.IsNaN(rate) || cells < 1) return "";
            char[] line = new string(ascii ? '.' : '\u00b7', cells).ToCharArray();
            int at = Cell(rate, cells);
            int from = Double.IsNaN(lower) ? at : Cell(lower, cells);
            int to = Double.IsNaN(upper) ? at : Cell(upper, cells);
            for (int i = from; i <= to; i++) line[i] = ascii ? '-' : '\u2500';
            if (from < at) line[from] = '[';
            if (to > at) line[to] = ']';
            line[at] = ascii ? 'O' : '\u25cf';
            return new string(line);
        }

        #endregion

        #region Private-Methods

        private static int Cell(double share, int cells)
        {
            return (int)Math.Round(Math.Clamp(share, 0, 1) * (cells - 1));
        }

        #endregion
    }
}
