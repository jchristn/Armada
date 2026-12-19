namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Decides what the answer of a registry means for a publish intent (AG-8.13). A push is allowed only when nothing can have
    /// been pushed. It reads no clock and no store, so every case is a row of a test.
    /// </summary>
    public static class PublishIntentRules
    {
        /// <summary>
        /// Decide.
        /// </summary>
        /// <param name="kind">Kind of the registry.</param>
        /// <param name="intent">The intent.</param>
        /// <param name="probe">What the registry answered.</param>
        /// <param name="now">The time.</param>
        /// <param name="settle">How long after a push began an absent version is not believed.</param>
        /// <param name="consent">Whether a person said to go on although the digests cannot be shown to be equal.</param>
        /// <returns>What to do and why.</returns>
        public static PublishDecision Decide(RegistryKindEnum kind, PublishIntent intent, RegistryProbeResult probe, DateTime now, TimeSpan settle, bool consent = false)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(probe);
            RegistryKindRule rule = RegistryKindRules.For(kind);
            string what = intent.Package + " " + intent.Version;
            if (intent.State == PublishIntentStateEnum.Burned) return new PublishDecision(PublishSettlementEnum.Burned, what + " was deleted at a registry that never takes it again. Release another version.");
            if (intent.State == PublishIntentStateEnum.Abandoned) return new PublishDecision(PublishSettlementEnum.Unanswered, "This claim was given up. Claim the version again.");

            switch (probe.State)
            {
                case RegistryVersionStateEnum.Present:
                case RegistryVersionStateEnum.Withdrawn:
                    return DecidePresent(rule, intent, probe, now, settle, consent, what);
                case RegistryVersionStateEnum.Absent:
                    return DecideAbsent(rule, intent, probe, now, settle, what);
                default:
                    return new PublishDecision(PublishSettlementEnum.Unanswered, probe.Message);
            }
        }

        /// <summary>
        /// Compare what was built with what the registry holds.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="probe">The answer.</param>
        /// <returns>True when all of it is there with the same digests, false when something there differs, null when it cannot be said or some of it is missing.</returns>
        public static bool? Matches(PublishIntent intent, RegistryProbeResult probe)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(probe);
            if (probe.Digest != null) return intent.ExpectedDigest == null ? null : String.Equals(probe.Digest, intent.ExpectedDigest, StringComparison.Ordinal);
            if (intent.Parts.Count == 0) return null;
            bool unknown = false;
            foreach (PublishIntentPart part in intent.Parts)
            {
                RegistryFile? file = probe.Files.FirstOrDefault(f => String.Equals(f.Name, part.Name, StringComparison.OrdinalIgnoreCase));
                if (file == null || file.Digest == null || part.Digest == null) unknown = true;
                else if (!String.Equals(file.Digest, part.Digest, StringComparison.Ordinal)) return false;
            }

            return unknown ? null : true;
        }

        /// <summary>
        /// The parts the registry holds with the digest that was built.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="probe">The answer.</param>
        /// <returns>Their names.</returns>
        public static List<string> PartsThere(PublishIntent intent, RegistryProbeResult probe)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(probe);
            return intent.Parts.Where(p => p.Digest != null && probe.Files.Any(f => String.Equals(f.Name, p.Name, StringComparison.OrdinalIgnoreCase) && f.Digest == p.Digest)).Select(p => p.Name).ToList();
        }

        private static PublishDecision DecidePresent(RegistryKindRule rule, PublishIntent intent, RegistryProbeResult probe, DateTime now, TimeSpan settle, bool consent, string what)
        {
            bool? same = Matches(intent, probe);
            if (same == true) return new PublishDecision(PublishSettlementEnum.AlreadyPublished, rule.Name + " holds " + what + " with the digest that was built.");
            if (same == false)
            {
                if (rule.VersionMoves && consent) return new PublishDecision(PublishSettlementEnum.Publish, "A person said to move " + what + " to what was built.");
                return new PublishDecision(PublishSettlementEnum.WrongDigest, rule.Name + " holds " + what + " with other content than was built (" + (probe.Digest ?? "its files differ") + " and not " + (intent.ExpectedDigest ?? "the files of this release") + ").");
            }

            bool pushed = intent.PushStartedUtc.HasValue || intent.State == PublishIntentStateEnum.Pushed || intent.State == PublishIntentStateEnum.Partial;
            bool missing = rule.ManyFiles && intent.Parts.Any(p => !probe.Files.Any(f => String.Equals(f.Name, p.Name, StringComparison.OrdinalIgnoreCase)));
            if (missing)
            {
                // Each file is taken once, so the missing ones can follow. A version that holds files nobody of this release uploaded is somebody else's.
                bool foreign = probe.Files.Any(f => !intent.Parts.Any(p => String.Equals(p.Name, f.Name, StringComparison.OrdinalIgnoreCase)));
                if (!pushed && !consent && (foreign || PartsThere(intent, probe).Count == 0))
                    return new PublishDecision(PublishSettlementEnum.WrongDigest, rule.Name + " already holds files of " + what + " that this release did not upload.");
                if (StillSettling(intent, now, settle)) return new PublishDecision(PublishSettlementEnum.WaitForRegistry, rule.Name + " holds some files of " + what + " and may still take the others.");
                if (intent.State == PublishIntentStateEnum.Pushed) return new PublishDecision(PublishSettlementEnum.WaitForRegistry, rule.Name + " does not list every file of " + what + " yet.");
                return new PublishDecision(PublishSettlementEnum.Publish, rule.Name + " holds some files of " + what + ". The others can be uploaded.");
            }

            if (consent) return new PublishDecision(PublishSettlementEnum.AlreadyPublished, "A person said that " + what + " at " + rule.Name + " is this release.");
            if (pushed) return new PublishDecision(PublishSettlementEnum.WaitForRegistry, rule.Name + " lists " + what + " and does not report its digest yet.");
            return new PublishDecision(PublishSettlementEnum.WrongDigest, rule.Name + " already holds " + what + " and reports no digest, so it cannot be told from another build.");
        }

        private static PublishDecision DecideAbsent(RegistryKindRule rule, PublishIntent intent, RegistryProbeResult probe, DateTime now, TimeSpan settle, string what)
        {
            if (probe.RemovedForever || intent.State == PublishIntentStateEnum.Confirmed && !rule.DeletedVersionReturns)
                return new PublishDecision(PublishSettlementEnum.Burned, what + " was deleted at " + rule.Name + ", which never takes it again. Release another version.");
            if (intent.State == PublishIntentStateEnum.Pushed)
                return new PublishDecision(PublishSettlementEnum.WaitForRegistry, what + " was pushed and " + rule.Name + " does not list it yet. It is not pushed again.");
            if (StillSettling(intent, now, settle))
                return new PublishDecision(PublishSettlementEnum.WaitForRegistry, "A push of " + what + " began and may still arrive. " + rule.Name + " is asked again before anything is pushed.");
            return new PublishDecision(PublishSettlementEnum.Publish, rule.Name + " does not hold " + what + ".");
        }

        private static bool StillSettling(PublishIntent intent, DateTime now, TimeSpan settle)
        {
            return intent.PushStartedUtc.HasValue && now - intent.PushStartedUtc.Value < settle;
        }
    }
}
