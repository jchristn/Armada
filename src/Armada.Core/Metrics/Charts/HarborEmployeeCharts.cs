namespace Armada.Core.Metrics.Charts
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Turns the breakdown by employee of a Harbor's metrics into the charts and table rows of the Harbor app's Employees tab
    /// (AG-9.19). An employee has the same color in both charts.
    /// </summary>
    public static class HarborEmployeeCharts
    {
        #region Public-Members

        /// <summary>
        /// Employees drawn apart. The others share one gray series, and the table lists every entry.
        /// </summary>
        public const int MaxSeries = 5;

        /// <summary>
        /// Column headers of the table.
        /// </summary>
        public static readonly IReadOnlyList<string> Columns = new[] { "Employee", "Jobs", "Running", "Seat time", "Peak seats", "Tokens", "First output (median)", "First output (p95)" };

        #endregion

        #region Private-Members

        private static readonly ChartColorEnum[] _Colors = new[] { ChartColorEnum.Series1, ChartColorEnum.Series2, ChartColorEnum.Series3, ChartColorEnum.Series4, ChartColorEnum.Series5 };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Slots held on average per bucket, stacked by employee. The legend gives the time each held slots.
        /// </summary>
        /// <param name="metrics">Metrics.</param>
        /// <returns>The chart.</returns>
        /// <exception cref="ArgumentNullException">metrics is null.</exception>
        public static BucketChartModel Seats(HarborMetrics metrics)
        {
            BucketChartModel model = HarborChartMapper.Base(metrics, "Seats in use by employee", BucketChartKindEnum.StackedBar, ChartValueFormatEnum.Decimal);
            Add(model, metrics, e => e.AverageSeatsByBucket.Select(v => (double?)v), e => e.Sum(x => x.SeatMs), ChartValueFormatEnum.DurationMs);
            model.AxisCeiling = Math.Max(1, Math.Ceiling(model.DataMax()));
            return model;
        }

        /// <summary>
        /// Tokens per bucket, stacked by employee.
        /// </summary>
        /// <param name="metrics">Metrics.</param>
        /// <returns>The chart.</returns>
        /// <exception cref="ArgumentNullException">metrics is null.</exception>
        public static BucketChartModel Tokens(HarborMetrics metrics)
        {
            BucketChartModel model = HarborChartMapper.Base(metrics, "Tokens by employee", BucketChartKindEnum.StackedBar, ChartValueFormatEnum.Tokens);
            Add(model, metrics, e => e.TotalTokensByBucket.Select(v => (double?)v), e => e.Sum(x => x.TotalTokens), ChartValueFormatEnum.Tokens);
            return model;
        }

        /// <summary>
        /// The cells of an employee's table row, in the order of <see cref="Columns"/>.
        /// </summary>
        /// <param name="employee">Entry.</param>
        /// <returns>The cells.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static List<string> Cells(HarborEmployeeMetrics employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return new List<string>
            {
                NameOf(employee),
                Number(employee.JobCount),
                Number(employee.Running),
                ChartFormat.Duration(employee.SeatMs),
                Number(employee.PeakSeats),
                ChartFormat.Tokens(employee.TotalTokens),
                employee.FirstOutputMedianMs.HasValue ? ChartFormat.Duration(employee.FirstOutputMedianMs) : "None measured",
                employee.FirstOutputP95Ms.HasValue ? ChartFormat.Duration(employee.FirstOutputP95Ms) : employee.FirstOutputCount == 0 ? "-" : "Too few (" + Number(employee.FirstOutputCount) + ")"
            };
        }

        /// <summary>
        /// Name of an entry, with how many employees it combines.
        /// </summary>
        /// <param name="employee">Entry.</param>
        /// <returns>The name.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static string NameOf(HarborEmployeeMetrics employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return employee.IsOther ? "Others (" + Number(employee.EmployeeCount) + ")" : employee.EmployeeName;
        }

        /// <summary>
        /// Trend of an employee's median time to first output.
        /// </summary>
        /// <param name="employee">Entry.</param>
        /// <returns>The sparkline.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static SparklineModel LaunchTrend(HarborEmployeeMetrics employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return new SparklineModel
            {
                Name = "First output trend for " + NameOf(employee),
                Format = ChartValueFormatEnum.DurationMs,
                Color = ChartColorEnum.Accent,
                Values = employee.FirstOutputMedianMsByBucket.Select(v => v.HasValue ? (double?)v.Value : null).ToList()
            };
        }

        #endregion

        #region Private-Methods

        private static void Add(BucketChartModel model, HarborMetrics metrics, Func<HarborEmployeeMetrics, IEnumerable<double?>> values, Func<List<HarborEmployeeMetrics>, long> total, ChartValueFormatEnum format)
        {
            List<HarborEmployeeMetrics> apart = metrics.Employees.Where(e => !e.IsOther).Take(MaxSeries).ToList();
            List<HarborEmployeeMetrics> rest = metrics.Employees.Except(apart).ToList();
            for (int i = 0; i < apart.Count; i++)
            {
                long sum = total(new List<HarborEmployeeMetrics> { apart[i] });
                model.Series.Add(new ChartSeriesData(apart[i].EmployeeId ?? "none", apart[i].EmployeeName, _Colors[i], values(apart[i])) { TotalText = ChartFormat.Value(sum, format), TotalValue = sum, TotalFormat = format });
            }

            if (rest.Count == 0) return;

            List<double?> sums = Enumerable.Range(0, model.BucketCount).Select(i => rest.Sum(e => values(e).ElementAtOrDefault(i) ?? 0)).Select(v => (double?)v).ToList();
            long rested = total(rest);
            int combined = rest.Sum(e => e.EmployeeCount);
            model.Series.Add(new ChartSeriesData("others", "Others (" + Number(combined) + ")", ChartColorEnum.Idle, sums) { TotalText = ChartFormat.Value(rested, format), TotalValue = rested, TotalFormat = format, CombinedCount = combined });
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }

        #endregion
    }
}
