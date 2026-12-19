namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// How a client says a measured rate: one number when enough was counted, the likely range when it was not (AG-7.15). The
    /// dashboard, the mobile app and VS Code have the same rules in <c>lib/trackRecord.ts</c>.
    /// </summary>
    public static class TrackRecordWords
    {
        /// <summary>
        /// An interval wider than this says more than the rate in the middle of it.
        /// </summary>
        public const double FewSamplesWidth = 0.2;

        /// <summary>
        /// Whether too few were counted for one number.
        /// </summary>
        /// <param name="rate">Measured rate.</param>
        /// <returns>True when the likely range is to be shown first.</returns>
        /// <exception cref="ArgumentNullException">rate is null.</exception>
        public static bool IsFew(TrackRecordRate rate)
        {
            ArgumentNullException.ThrowIfNull(rate);
            return (rate.Upper ?? 1) - (rate.Lower ?? 0) > FewSamplesWidth;
        }

        /// <summary>
        /// A share in whole percent. Only a share of all or of nothing reads as 100% or 0%.
        /// </summary>
        /// <param name="share">Share, 0 to 1.</param>
        /// <returns>Percent with its sign.</returns>
        public static string Percent(double share)
        {
            double percent = Math.Round(share * 100, MidpointRounding.AwayFromZero);
            if (percent >= 100 && share < 1) percent = 99;
            if (percent <= 0 && share > 0) percent = 1;
            return percent.ToString(CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// The name of a measured model, or null when the captain ran the default model of its runtime.
        /// </summary>
        /// <param name="identity">Identity from the Judge strength rule.</param>
        /// <returns>Name or null.</returns>
        /// <exception cref="ArgumentNullException">identity is null.</exception>
        public static string? Model(string identity)
        {
            ArgumentNullException.ThrowIfNull(identity);
            return identity.StartsWith("model:", StringComparison.Ordinal) ? identity.Substring("model:".Length) : null;
        }

        /// <summary>
        /// Whether an employee checks the work of others, so that a reviewer battery can measure it.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>True when one of its duties verifies.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static bool ChecksWork(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return employee.Duties.Any(duty => DutyCatalog.For(duty).Verifies);
        }
    }
}
