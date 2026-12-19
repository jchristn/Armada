namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The fit check of one slice (AG-6.3): its estimate against its effective limit (the smallest of the employee's
    /// envelope, the vessel's worker envelope and the mission's own) and the model profiles of the captains it may run on.
    /// It answers Fits, TooLarge, NoCandidate or Unknown. It sits beside the slice cap check (<see cref="SliceCapVerdict"/>),
    /// which counts the slices of a plan; this one sizes each slice.
    /// </summary>
    public static class SliceFitChecker
    {
        /// <summary>
        /// The effective limit of a slice.
        /// </summary>
        /// <param name="input">What the check reads.</param>
        /// <returns>The limit with its sources.</returns>
        /// <exception cref="ArgumentNullException">Thrown when input is null.</exception>
        public static SliceLimit EffectiveLimit(SliceFitInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            SliceLimit limit = new SliceLimit();
            EmployeeEnvelope? employee = input.EmployeeEnvelope;
            string employeeLabel = employee == null ? "" : "employee envelope (" + EnvelopeScopes.Describe(employee) + ")";
            Take(limit, "maxFiles", employee?.MaxFiles, employeeLabel, input.VesselEnvelope?.MaxFiles, input.MissionEnvelope?.MaxFiles, (l, v) => l.MaxFiles = v, l => l.MaxFiles);
            Take(limit, "maxSteps", employee?.MaxSteps, employeeLabel, input.VesselEnvelope?.MaxSteps, input.MissionEnvelope?.MaxSteps, (l, v) => l.MaxSteps = v, l => l.MaxSteps);
            if (employee?.MaxContextTokens != null)
            {
                limit.MaxContextTokens = employee.MaxContextTokens;
                limit.Sources.Add("maxContextTokens: " + employeeLabel);
            }

            SortedSet<string> capabilities = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string raw in (employee?.Capabilities ?? new List<string>())
                .Concat(input.VesselEnvelope?.RequiredTools ?? new List<string>())
                .Concat(input.MissionEnvelope?.RequiredTools ?? new List<string>()))
                if (!String.IsNullOrWhiteSpace(raw)) capabilities.Add(raw.Trim().ToLowerInvariant());
            limit.Capabilities = capabilities.ToList();
            return limit;
        }

        /// <summary>
        /// Check one slice.
        /// </summary>
        /// <param name="input">What the check reads.</param>
        /// <param name="fit">The slice's entry, whose limit, result, reasons and candidates are filled in.</param>
        /// <exception cref="ArgumentNullException">Thrown when input or fit is null.</exception>
        public static void Check(SliceFitInput input, SliceFit fit)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            fit.Limit = EffectiveLimit(input);
            fit.Reasons = new List<string>();
            fit.CandidateCaptainIds = new List<string>();
            fit.CandidateCaptainCount = 0;
            SliceEstimate? estimate = input.Estimate;
            bool estimated = estimate != null && (estimate.Files.HasValue || estimate.Steps.HasValue || estimate.ContextTokens.HasValue);

            if (estimated)
            {
                Over(fit, "files", estimate!.Files, fit.Limit.MaxFiles);
                Over(fit, "steps", estimate.Steps, fit.Limit.MaxSteps);
                Over(fit, "context tokens", estimate.ContextTokens, fit.Limit.MaxContextTokens);
                if (fit.Reasons.Count > 0)
                {
                    fit.Result = SliceFitResultEnum.TooLarge;
                    fit.Reasons.Add("Split the slice, or give it to an employee or tier whose envelope is larger.");
                    return;
                }
            }

            int needContext = Math.Max(estimate?.ContextTokens ?? 0, Math.Max(input.VesselEnvelope?.MinServedContextTokens ?? 0, input.MissionEnvelope?.MinServedContextTokens ?? 0));
            if (input.Candidates != null)
            {
                if (input.Candidates.Count == 0)
                {
                    fit.Result = SliceFitResultEnum.NoCandidate;
                    fit.Reasons.Add(input.CandidateNote ?? "No captain matches the slice's captain target, tier and the employee's routing.");
                    return;
                }

                List<string> unknown = new List<string>();
                List<string> excluded = new List<string>();
                foreach (SliceFitCandidate candidate in input.Candidates)
                {
                    string? problem = CandidateProblem(candidate, needContext, estimate?.Files, fit.Limit.Capabilities, out bool known);
                    if (problem == null)
                    {
                        fit.CandidateCaptainCount++;
                        if (fit.CandidateCaptainIds.Count < SliceFit.MaxCandidates) fit.CandidateCaptainIds.Add(candidate.Captain.Id);
                    }
                    else if (known) excluded.Add(candidate.Captain.Name + ": " + problem);
                    else unknown.Add(candidate.Captain.Name + ": " + problem);
                }

                if (fit.CandidateCaptainIds.Count == 0)
                {
                    fit.Result = unknown.Count == 0 ? SliceFitResultEnum.NoCandidate : SliceFitResultEnum.Unknown;
                    fit.Reasons.Add(unknown.Count == 0 ? "No captain the slice may run on can take it." : "No captain is known to take it.");
                    fit.Reasons.AddRange(excluded.Concat(unknown).Take(5));
                    return;
                }
            }

            if (!estimated)
            {
                fit.Result = SliceFitResultEnum.Unknown;
                fit.Reasons.Add("The slice has no estimate, so its size was not checked.");
                return;
            }

            // A captain that can take it is no limit to compare the estimate with, so this is flagged and allowed.
            if (!fit.Limit.MaxFiles.HasValue && !fit.Limit.MaxSteps.HasValue && !fit.Limit.MaxContextTokens.HasValue)
            {
                fit.Result = SliceFitResultEnum.Unknown;
                fit.Reasons.Add("No envelope limits this slice, so its size was not checked.");
                return;
            }

            fit.Result = SliceFitResultEnum.Fits;
            fit.Reasons.Add("Within " + EnvelopeScopes.DescribeLimits(fit.Limit.MaxFiles, fit.Limit.MaxSteps, fit.Limit.MaxContextTokens)
                + (input.Candidates == null ? "." : ", on " + fit.CandidateCaptainCount + " captain(s)."));
        }

        /// <summary>
        /// The worst of two results: TooLarge, then NoCandidate, then Unknown, then Fits.
        /// </summary>
        /// <param name="first">One result.</param>
        /// <param name="second">The other.</param>
        /// <returns>The worse one.</returns>
        public static SliceFitResultEnum Worst(SliceFitResultEnum first, SliceFitResultEnum second)
        {
            return Rank(first) >= Rank(second) ? first : second;
        }

        /// <summary>
        /// Whether a result keeps a plan from being dispatched.
        /// </summary>
        /// <param name="result">Result.</param>
        /// <returns>True for TooLarge and NoCandidate.</returns>
        public static bool Blocks(SliceFitResultEnum result)
        {
            return result == SliceFitResultEnum.TooLarge || result == SliceFitResultEnum.NoCandidate;
        }

        private static int Rank(SliceFitResultEnum result)
        {
            switch (result)
            {
                case SliceFitResultEnum.TooLarge: return 3;
                case SliceFitResultEnum.NoCandidate: return 2;
                case SliceFitResultEnum.Unknown: return 1;
                default: return 0;
            }
        }

        private static void Over(SliceFit fit, string what, int? estimate, int? limit)
        {
            if (estimate.HasValue && limit.HasValue && estimate.Value > limit.Value)
                fit.Reasons.Add("Estimated " + estimate.Value + " " + what + ", over the limit of " + limit.Value + ".");
        }

        private static void Take(SliceLimit limit, string field, int? employee, string employeeLabel, int? vessel, int? mission, Action<SliceLimit, int?> set, Func<SliceLimit, int?> get)
        {
            if (employee.HasValue) Lower(limit, field, employee.Value, employeeLabel, set, get);
            if (vessel.HasValue) Lower(limit, field, vessel.Value, "vessel worker envelope", set, get);
            if (mission.HasValue) Lower(limit, field, mission.Value, "mission worker envelope", set, get);
        }

        private static void Lower(SliceLimit limit, string field, int value, string label, Action<SliceLimit, int?> set, Func<SliceLimit, int?> get)
        {
            int? current = get(limit);
            if (current.HasValue && current.Value <= value) return;
            set(limit, value);
            limit.Sources.RemoveAll(s => s.StartsWith(field + ":", StringComparison.Ordinal));
            limit.Sources.Add(field + ": " + label);
        }

        // Null when the captain can take the slice. known is false when the profile does not record what is needed.
        private static string? CandidateProblem(SliceFitCandidate candidate, int needContext, int? files, List<string> capabilities, out bool known)
        {
            known = true;
            ModelProfile? profile = candidate.Profile;
            if (profile == null)
            {
                if (needContext > 0 || capabilities.Count > 0)
                {
                    known = false;
                    return "no model profile";
                }

                return null;
            }

            if (needContext > 0)
            {
                int? served = profile.Identity.ServedContextTokens;
                if (!served.HasValue)
                {
                    known = false;
                    return "its model profile records no served context";
                }

                if (served.Value < needContext) return "serves " + served.Value + " context tokens, below the " + needContext + " needed";
            }

            if (files.HasValue && profile.Rendering.MaxFilesPerMission.HasValue && files.Value > profile.Rendering.MaxFilesPerMission.Value)
                return "its model profile allows at most " + profile.Rendering.MaxFilesPerMission.Value + " files";

            foreach (string capability in capabilities)
            {
                bool? available = capability == WorkerEnvelopeRules.ToolCalls ? profile.Capabilities.EffectiveToolsAvailable
                    : capability == WorkerEnvelopeRules.Mcp ? profile.Capabilities.EffectiveMcpAvailable
                    : null;
                if (!available.HasValue)
                {
                    known = false;
                    return "its model profile does not record " + capability;
                }

                if (!available.Value) return "its model has no " + capability;
            }

            return null;
        }
    }
}
