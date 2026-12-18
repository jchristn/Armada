namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// Takes the measured envelope from an employee's attempts (AG-6.1): for each duty and tier, the largest size band it
    /// passed first time in at least <see cref="RequiredPasses"/> of its last <see cref="Window"/> attempts at that band.
    /// </summary>
    public static class EnvelopeMeasurer
    {
        /// <summary>
        /// Attempts at a band that are counted, newest first.
        /// </summary>
        public const int Window = 10;

        /// <summary>
        /// First passes among them that a band needs.
        /// </summary>
        public const int RequiredPasses = 8;

        /// <summary>
        /// Measure every duty and tier the attempts cover.
        /// </summary>
        /// <param name="attempts">Attempts in any order.</param>
        /// <returns>One measurement per duty and tier, ordered by duty and tier.</returns>
        /// <exception cref="ArgumentNullException">Thrown when attempts is null.</exception>
        public static List<EnvelopeMeasurement> Measure(IEnumerable<EnvelopeAttempt> attempts)
        {
            if (attempts == null) throw new ArgumentNullException(nameof(attempts));
            List<EnvelopeMeasurement> measured = new List<EnvelopeMeasurement>();
            IEnumerable<IGrouping<string, EnvelopeAttempt>> groups = attempts.Where(a => a != null)
                .GroupBy(a => (a.Duty?.ToString() ?? "") + "|" + (a.Tier?.ToString() ?? ""));
            foreach (IGrouping<string, EnvelopeAttempt> group in groups.OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                List<EnvelopeAttempt> newestFirst = group.OrderByDescending(a => a.EndedUtc).ToList();
                measured.Add(MeasureOne(newestFirst[0].Duty, newestFirst[0].Tier, newestFirst));
            }

            return measured;
        }

        /// <summary>
        /// Measure one duty and tier.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <param name="tier">Tier.</param>
        /// <param name="newestFirst">Its attempts, newest first.</param>
        /// <returns>The measurement.</returns>
        /// <exception cref="ArgumentNullException">Thrown when newestFirst is null.</exception>
        public static EnvelopeMeasurement MeasureOne(DutyEnum? duty, CaptainTierEnum? tier, IReadOnlyList<EnvelopeAttempt> newestFirst)
        {
            if (newestFirst == null) throw new ArgumentNullException(nameof(newestFirst));
            EnvelopeMeasurement measurement = new EnvelopeMeasurement { Duty = duty, Tier = tier, AttemptsRead = newestFirst.Count };
            foreach (SizeBandEnum band in Enum.GetValues<SizeBandEnum>().OrderByDescending(b => b))
            {
                List<EnvelopeAttempt> window = newestFirst.Where(a => a.SizeBand == band).Take(Window).ToList();
                int passes = window.Count(a => a.FirstPass);
                if (passes < RequiredPasses) continue;
                SizeBandLimit? limits = SizeBands.Limits.FirstOrDefault(l => l.Band == band);
                measurement.SizeBand = band;
                measurement.MaxFiles = limits?.MaxFiles;
                measurement.MaxSteps = limits?.MaxSteps;
                measurement.MaxContextTokens = limits?.MaxContextTokens;
                measurement.SampleCount = window.Count;
                measurement.FirstPassCount = passes;
                measurement.Summary = "Passed " + band + " slices first time in " + passes + " of its last " + window.Count + " attempts at that size.";
                return measurement;
            }

            List<EnvelopeAttempt> small = newestFirst.OrderBy(a => a.SizeBand).Take(1).SelectMany(s => newestFirst.Where(a => a.SizeBand == s.SizeBand)).Take(Window).ToList();
            measurement.SampleCount = small.Count;
            measurement.FirstPassCount = small.Count(a => a.FirstPass);
            measurement.Summary = newestFirst.Count == 0
                ? "No attempts with an estimate yet."
                : "No size band passed first time in " + RequiredPasses + " of the last " + Window + " attempts yet (" + newestFirst.Count + " attempts read).";
            return measurement;
        }
    }
}
