namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How an employee envelope is named and chosen (AG-6.1). An envelope is named by its duty, tier and captain target.
    /// For a slice, the most specific envelope that matches wins: a matching captain target, then a matching tier, then
    /// the duty alone, then one for every duty.
    /// </summary>
    public static class EnvelopeScopes
    {
        /// <summary>
        /// The key that names an envelope's scope.
        /// </summary>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="tier">Tier, or null.</param>
        /// <param name="target">Target, or null.</param>
        /// <returns>The key.</returns>
        public static string KeyOf(DutyEnum? duty, CaptainTierEnum? tier, CaptainTarget? target)
        {
            string targetKey = target == null ? "-" : target.Kind + ":" + (target.CaptainId ?? target.LoginId ?? target.Runtime?.ToString() ?? "") + (target.Model == null ? "" : "/" + target.Model.ToLowerInvariant());
            return (duty?.ToString() ?? "*") + "|" + (tier?.ToString() ?? "*") + "|" + targetKey;
        }

        /// <summary>
        /// The key of an envelope.
        /// </summary>
        /// <param name="envelope">Envelope.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the envelope is null.</exception>
        public static string KeyOf(EmployeeEnvelope envelope)
        {
            if (envelope == null) throw new ArgumentNullException(nameof(envelope));
            return KeyOf(envelope.Duty, envelope.Tier, envelope.CaptainTarget);
        }

        /// <summary>
        /// The envelope that applies to a slice, or null when none does.
        /// </summary>
        /// <param name="envelopes">The employee's envelopes.</param>
        /// <param name="duty">The slice's duty.</param>
        /// <param name="tier">The slice's tier, or null.</param>
        /// <param name="target">The slice's captain target, or null.</param>
        /// <returns>The most specific match, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when envelopes is null.</exception>
        public static EmployeeEnvelope? Choose(IEnumerable<EmployeeEnvelope> envelopes, DutyEnum duty, CaptainTierEnum? tier, CaptainTarget? target)
        {
            if (envelopes == null) throw new ArgumentNullException(nameof(envelopes));
            EmployeeEnvelope? best = null;
            int bestScore = -1;
            foreach (EmployeeEnvelope envelope in envelopes)
            {
                int score = Score(envelope, duty, tier, target);
                if (score > bestScore)
                {
                    best = envelope;
                    bestScore = score;
                }
            }

            return best;
        }

        /// <summary>
        /// Describe an envelope's scope in plain words, for example "Build on Economy captains".
        /// </summary>
        /// <param name="envelope">Envelope.</param>
        /// <returns>The words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the envelope is null.</exception>
        public static string Describe(EmployeeEnvelope envelope)
        {
            if (envelope == null) throw new ArgumentNullException(nameof(envelope));
            string what = envelope.Duty?.ToString() ?? "every duty";
            if (envelope.CaptainTarget != null) return what + " on " + envelope.CaptainTarget.Describe();
            if (envelope.Tier.HasValue) return what + " on " + envelope.Tier.Value + " captains";
            return what + " on any captain";
        }

        /// <summary>
        /// The limits of an envelope in plain words, for example "3 files, 12 steps, 32000 tokens".
        /// </summary>
        /// <param name="maxFiles">Most files.</param>
        /// <param name="maxSteps">Most steps.</param>
        /// <param name="maxContextTokens">Most context.</param>
        /// <returns>The words, or "no limit".</returns>
        public static string DescribeLimits(int? maxFiles, int? maxSteps, int? maxContextTokens)
        {
            List<string> parts = new List<string>();
            if (maxFiles.HasValue) parts.Add(maxFiles.Value + " files");
            if (maxSteps.HasValue) parts.Add(maxSteps.Value + " steps");
            if (maxContextTokens.HasValue) parts.Add(maxContextTokens.Value + " context tokens");
            return parts.Count == 0 ? "no limit" : String.Join(", ", parts);
        }

        // -1 when the envelope does not apply; otherwise higher is more specific.
        private static int Score(EmployeeEnvelope envelope, DutyEnum duty, CaptainTierEnum? tier, CaptainTarget? target)
        {
            if (envelope.Duty.HasValue && envelope.Duty.Value != duty) return -1;
            int score = envelope.Duty.HasValue ? 1 : 0;
            if (envelope.CaptainTarget != null)
            {
                if (target == null || !SameTarget(envelope.CaptainTarget, target)) return -1;
                score += 8;
            }

            if (envelope.Tier.HasValue)
            {
                if (!tier.HasValue || tier.Value != envelope.Tier.Value) return -1;
                score += 4;
            }

            return score;
        }

        private static bool SameTarget(CaptainTarget first, CaptainTarget second)
        {
            if (first.Kind != second.Kind) return false;
            if (!String.Equals(first.CaptainId, second.CaptainId, StringComparison.Ordinal)) return false;
            if (!String.Equals(first.LoginId, second.LoginId, StringComparison.Ordinal)) return false;
            if (first.Runtime != second.Runtime) return false;
            return first.Model == null || String.Equals(first.Model, second.Model, StringComparison.OrdinalIgnoreCase);
        }
    }
}
