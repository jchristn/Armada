namespace Armada.Core.Models
{
    using System;
    using System.Linq;

    /// <summary>
    /// A dispatch whose slices do not pass the plan validator or the fit check (AG-6.3, AG-6.15). Data.Code is
    /// PlanDoesNotFit and Data.Report holds every slice and finding.
    /// </summary>
    public class PlanDoesNotFitException : ArgumentException
    {
        /// <summary>
        /// The error code.
        /// </summary>
        public const string ErrorCode = "PlanDoesNotFit";

        private const int _MaxFindings = 20;

        /// <summary>
        /// The fit report.
        /// </summary>
        public PlanFitReport Report { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public PlanDoesNotFitException(PlanFitReport report)
            : base(report == null ? throw new ArgumentNullException(nameof(report)) : Describe(report))
        {
            Report = report;
        }

        private static string Describe(PlanFitReport report)
        {
            return "The plan does not fit. " + report.Summary + String.Concat(report.Findings.Take(_MaxFindings).Select(f => "\n- " + f.ToString()));
        }
    }
}
