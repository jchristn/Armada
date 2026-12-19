namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The checks of a plan's v5 slice fields that need no database (AG-6.2): a known duty, a known tier, an estimate in
    /// range and a captain target of a valid shape. Each finding names the slice and the field. The checks that read the
    /// organization (an unknown employee, a missing duty, a captain outside the executive's scope, a verifier that builds)
    /// are in <see cref="PlanFitService"/>.
    /// </summary>
    public static class PlanSliceRules
    {
        /// <summary>
        /// The first contract version that carries slice fields.
        /// </summary>
        public const int SliceFieldsVersion = 5;

        /// <summary>
        /// Largest files or steps estimate.
        /// </summary>
        public const int MaxCount = WorkerEnvelopeRules.MaxCount;

        /// <summary>
        /// Largest context estimate in tokens.
        /// </summary>
        public const int MaxContextTokens = WorkerEnvelopeRules.MaxContextTokens;

        /// <summary>
        /// Whether a slice sets any v5 field.
        /// </summary>
        /// <param name="mission">The slice.</param>
        /// <returns>True when it does.</returns>
        public static bool HasSliceFields(ArchitectPlanMission? mission)
        {
            if (mission == null) return false;
            return !String.IsNullOrWhiteSpace(mission.Duty) || !String.IsNullOrWhiteSpace(mission.Employee) || mission.CaptainTarget != null
                || !String.IsNullOrWhiteSpace(mission.Tier) || mission.Estimate != null || !String.IsNullOrWhiteSpace(mission.Verifier);
        }

        /// <summary>
        /// The duty a slice names, Build when it names none, or null when the name is not a duty a slice can have.
        /// </summary>
        /// <param name="value">The plan's value.</param>
        /// <returns>The duty, or null.</returns>
        public static DutyEnum? DutyOf(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return DutyEnum.Build;
            if (!Enum.TryParse(value.Trim(), false, out DutyEnum duty) || !Enum.IsDefined(typeof(DutyEnum), duty)) return null;
            if (Int32.TryParse(value.Trim(), out _)) return null;
            // A release is started by a person, never by a plan.
            if (duty == DutyEnum.Plan || duty == DutyEnum.Converse || duty == DutyEnum.Release) return null;
            return duty;
        }

        /// <summary>
        /// The tier a slice names, or null when it names none or one that does not exist.
        /// </summary>
        /// <param name="value">The plan's value.</param>
        /// <param name="valid">False when a value was given and is not a tier.</param>
        /// <returns>The tier, or null.</returns>
        public static CaptainTierEnum? TierOf(string? value, out bool valid)
        {
            valid = true;
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (Enum.TryParse(value.Trim(), false, out CaptainTierEnum tier) && Enum.IsDefined(typeof(CaptainTierEnum), tier) && !Int32.TryParse(value.Trim(), out _))
                return tier;
            valid = false;
            return null;
        }

        /// <summary>
        /// Check the v5 fields of every slice of a plan. A plan of an earlier version that sets one gets a finding for
        /// each, since only contract 5 carries them.
        /// </summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The findings, in plan order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the plan is null.</exception>
        public static List<PlanSliceFinding> Check(ArchitectPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            List<PlanSliceFinding> findings = new List<PlanSliceFinding>();
            if (plan.Missions == null) return findings;
            bool v5 = (plan.ContractVersion ?? 0) >= SliceFieldsVersion;
            for (int i = 0; i < plan.Missions.Count; i++)
            {
                ArchitectPlanMission? mission = plan.Missions[i];
                if (mission == null) continue;
                int slice = i + 1;
                if (!v5)
                {
                    if (HasSliceFields(mission))
                        findings.Add(Finding(slice, "contractVersion", PlanSliceFindingCodeEnum.NeedsContractV5,
                            "duty, employee, captainTarget, tier, estimate and verifier need contractVersion " + SliceFieldsVersion + "; set it, or leave the fields out"));
                    continue;
                }

                CheckSlice(slice, mission, findings);
            }

            return findings;
        }

        /// <summary>
        /// Check the v5 fields of one slice.
        /// </summary>
        /// <param name="slice">Its number, from 1.</param>
        /// <param name="mission">The slice.</param>
        /// <param name="findings">Where findings go.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission or findings is null.</exception>
        public static void CheckSlice(int slice, ArchitectPlanMission mission, List<PlanSliceFinding> findings)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (findings == null) throw new ArgumentNullException(nameof(findings));
            if (DutyOf(mission.Duty) == null)
                findings.Add(Finding(slice, "duty", PlanSliceFindingCodeEnum.UnknownDuty,
                    "\"" + mission.Duty + "\" is not a duty a slice can have; use one of " + String.Join(", ", SliceDuties()) + " (exact case)"));
            TierOf(mission.Tier, out bool tierValid);
            if (!tierValid)
                findings.Add(Finding(slice, "tier", PlanSliceFindingCodeEnum.InvalidTier, "\"" + mission.Tier + "\" is not a tier; use Economy, Standard or Premium"));
            if (mission.Estimate != null)
            {
                CheckCount(slice, "estimate.files", mission.Estimate.Files, MaxCount, findings);
                CheckCount(slice, "estimate.steps", mission.Estimate.Steps, MaxCount, findings);
                CheckCount(slice, "estimate.contextTokens", mission.Estimate.ContextTokens, MaxContextTokens, findings);
            }

            if (mission.CaptainTarget != null)
            {
                try { mission.CaptainTarget.Validate(); }
                catch (ArgumentException ex)
                {
                    string message = ex.Message;
                    int cut = message.IndexOf(" (Parameter", StringComparison.Ordinal);
                    if (cut > 0) message = message.Substring(0, cut);
                    findings.Add(Finding(slice, "captainTarget", PlanSliceFindingCodeEnum.InvalidCaptainTarget, message.TrimEnd('.')));
                }
            }

            string? notIndependent = Armada.Core.Services.Routing.VerifierIndependence.SliceFinding(mission.Employee, mission.Verifier);
            if (notIndependent != null) findings.Add(Finding(slice, "verifier", PlanSliceFindingCodeEnum.VerifierIsBuilder, notIndependent));
        }

        /// <summary>
        /// The duties a slice may name.
        /// </summary>
        /// <returns>Duty names.</returns>
        public static List<string> SliceDuties()
        {
            List<string> names = new List<string>();
            foreach (DutyEnum duty in Enum.GetValues(typeof(DutyEnum)))
                if (duty != DutyEnum.Plan && duty != DutyEnum.Converse && duty != DutyEnum.Release) names.Add(duty.ToString());
            return names;
        }

        /// <summary>
        /// Build a finding.
        /// </summary>
        /// <param name="slice">Slice number, from 1.</param>
        /// <param name="field">Field of the slice, for example <c>employee</c>.</param>
        /// <param name="code">What is wrong.</param>
        /// <param name="message">In plain words.</param>
        /// <returns>The finding.</returns>
        public static PlanSliceFinding Finding(int slice, string field, PlanSliceFindingCodeEnum code, string message)
        {
            return new PlanSliceFinding
            {
                Slice = slice,
                Field = field == "contractVersion" ? field : "missions[" + slice + "]." + field,
                Code = code,
                Message = message
            };
        }

        private static void CheckCount(int slice, string field, int? value, int max, List<PlanSliceFinding> findings)
        {
            if (value.HasValue && (value.Value < 1 || value.Value > max))
                findings.Add(Finding(slice, field, PlanSliceFindingCodeEnum.InvalidEstimate, "must be between 1 and " + max + ", or left out"));
        }
    }
}
