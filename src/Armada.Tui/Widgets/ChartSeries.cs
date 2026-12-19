namespace Armada.Tui.Widgets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// One named data series for <see cref="ChartView"/>.
    /// </summary>
    public class ChartSeries
    {
        #region Public-Members

        /// <summary>
        /// English series name (legend).
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Values in order. <c>Double.NaN</c> means there is no value: nothing is drawn, never a zero. Never null.
        /// </summary>
        public List<double> Values { get; set; } = new List<double>();

        /// <summary>
        /// What the legend says after the name (already translated). Null adds the values up, which suits counts only; empty
        /// says nothing.
        /// </summary>
        public string? Total { get; set; } = null;

        /// <summary>
        /// The values added up, without the missing ones.
        /// </summary>
        public double Sum
        {
            get { return Values.Where(v => !Double.IsNaN(v)).Sum(); }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="values">Values.</param>
        public ChartSeries(string name, IEnumerable<double>? values = null)
        {
            Name = name ?? "";
            if (values != null) Values = new List<double>(values);
        }

        #endregion
    }
}
