namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui.Services;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// What the screens of publishing say about registries, stages, approvals and publish intents.
    /// </summary>
    public static class PublishingText
    {
        #region Public-Members

        /// <summary>
        /// The stages of a release in the order they pass. Never null.
        /// </summary>
        public static IReadOnlyList<ReleaseStageEnum> Stages { get; } = new List<ReleaseStageEnum>
        {
            ReleaseStageEnum.Prepare, ReleaseStageEnum.ApproveVersion, ReleaseStageEnum.BuildAndTest, ReleaseStageEnum.Verify, ReleaseStageEnum.Publish, ReleaseStageEnum.Confirm, ReleaseStageEnum.TagAndNotes, ReleaseStageEnum.Propagate
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of a stage.
        /// </summary>
        /// <param name="stage">Stage.</param>
        /// <returns>English catalog text.</returns>
        public static string Stage(ReleaseStageEnum stage)
        {
            switch (stage)
            {
                case ReleaseStageEnum.Prepare: return "Prepare";
                case ReleaseStageEnum.ApproveVersion: return "Approve the version";
                case ReleaseStageEnum.BuildAndTest: return "Build and test";
                case ReleaseStageEnum.Verify: return "Check";
                case ReleaseStageEnum.Publish: return "Publish";
                case ReleaseStageEnum.Confirm: return "Confirm";
                case ReleaseStageEnum.TagAndNotes: return "Tag";
                case ReleaseStageEnum.Propagate: return "Update dependents";
                case ReleaseStageEnum.Finished: return "Finished";
                default: return "Not started";
            }
        }

        /// <summary>
        /// How a whole run stands.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>English catalog text.</returns>
        public static string RunState(ReleaseRunStateEnum state)
        {
            switch (state)
            {
                case ReleaseRunStateEnum.WaitingForPerson: return "Waits for a person";
                case ReleaseRunStateEnum.Completed: return "Finished";
                case ReleaseRunStateEnum.Failed: return "Failed";
                case ReleaseRunStateEnum.Cancelled: return "Cancelled";
                default: return "Under way";
            }
        }

        /// <summary>
        /// The severity a run is drawn with.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(ReleaseRunStateEnum state)
        {
            switch (state)
            {
                case ReleaseRunStateEnum.WaitingForPerson: return StatusSeverityEnum.Warning;
                case ReleaseRunStateEnum.Completed: return StatusSeverityEnum.Success;
                case ReleaseRunStateEnum.Failed: return StatusSeverityEnum.Error;
                case ReleaseRunStateEnum.Running: return StatusSeverityEnum.Running;
                default: return StatusSeverityEnum.Info;
            }
        }

        /// <summary>
        /// How one stage of a run stands: passed, now, or still to come.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="stage">Stage.</param>
        /// <param name="severity">Severity it is drawn with.</param>
        /// <returns>English catalog text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public static string StageState(ReleaseRun run, ReleaseStageEnum stage, out StatusSeverityEnum severity)
        {
            ArgumentNullException.ThrowIfNull(run);
            bool skipped = run.DryRun && (stage == ReleaseStageEnum.Confirm || stage == ReleaseStageEnum.TagAndNotes || stage == ReleaseStageEnum.Propagate);
            severity = StatusSeverityEnum.Info;
            if (skipped) return "Left out";
            bool nothing = run.State == ReleaseRunStateEnum.Completed && run.Stage == ReleaseStageEnum.Prepare;
            if (nothing && stage != ReleaseStageEnum.Prepare) return "Not reached";
            if (run.State == ReleaseRunStateEnum.Completed || run.Stage > stage)
            {
                severity = StatusSeverityEnum.Success;
                return "Done";
            }

            if (run.Stage < stage) return run.State == ReleaseRunStateEnum.Failed || run.State == ReleaseRunStateEnum.Cancelled ? "Not reached" : "Later";
            severity = Severity(run.State);
            return run.State == ReleaseRunStateEnum.Failed || run.State == ReleaseRunStateEnum.Cancelled ? "Stopped here" : run.State == ReleaseRunStateEnum.Running ? "Now" : RunState(run.State);
        }

        /// <summary>
        /// The name of a kind of registry.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="kind">Kind.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Kind(ITextLocalizer loc, RegistryKindEnum kind)
        {
            ArgumentNullException.ThrowIfNull(loc);
            return kind == RegistryKindEnum.Oci ? loc.T("Container registry") : RegistryKindRules.For(kind).Name;
        }

        /// <summary>
        /// How the key of a registry stands.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="severity">Severity it is drawn with.</param>
        /// <returns>Display text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Key(ITextLocalizer loc, PackageRegistry registry, DateTime nowUtc, out StatusSeverityEnum severity)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(registry);
            severity = StatusSeverityEnum.Info;
            if (registry.Key == null) return loc.T("No key");
            severity = StatusSeverityEnum.Error;
            if (registry.Key.State == RegistryKeyStateEnum.Suspect) return loc.T("Refused by the registry");
            if (registry.Key.Window == RegistryKeyWindowEnum.Expired) return loc.T("Expired");
            severity = registry.Key.Window == RegistryKeyWindowEnum.Decision || registry.Key.Window == RegistryKeyWindowEnum.Notice ? StatusSeverityEnum.Warning : registry.Key.State == RegistryKeyStateEnum.Good ? StatusSeverityEnum.Success : StatusSeverityEnum.Info;
            if (registry.Key.ExpiresUtc.HasValue) return loc.T("Expires {{when}}", LocalizationArgs.Of("when", SecretText.Until(loc, registry.Key.ExpiresUtc.Value, nowUtc)));
            return loc.T(registry.Key.State == RegistryKeyStateEnum.Good ? "Works" : "Not used yet");
        }

        /// <summary>
        /// What a registry answered about one version.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>English catalog text.</returns>
        public static string Answer(RegistryVersionStateEnum state)
        {
            switch (state)
            {
                case RegistryVersionStateEnum.Present: return "Published already";
                case RegistryVersionStateEnum.Withdrawn: return "Withdrawn";
                case RegistryVersionStateEnum.NeedsCredential: return "Needs a key to answer";
                case RegistryVersionStateEnum.Unreachable: return "No answer";
                default: return "Free";
            }
        }

        /// <summary>
        /// How one publish intent stands.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>English catalog text.</returns>
        public static string Intent(PublishIntentStateEnum state)
        {
            switch (state)
            {
                case PublishIntentStateEnum.Pushed: return "Pushed";
                case PublishIntentStateEnum.Confirmed: return "Published";
                case PublishIntentStateEnum.Abandoned: return "Given up";
                case PublishIntentStateEnum.Burned: return "Used up";
                case PublishIntentStateEnum.Partial: return "Partly pushed";
                default: return "Held";
            }
        }

        /// <summary>
        /// The severity a publish intent is drawn with.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(PublishIntentStateEnum state)
        {
            switch (state)
            {
                case PublishIntentStateEnum.Confirmed: return StatusSeverityEnum.Success;
                case PublishIntentStateEnum.Pushed: return StatusSeverityEnum.Running;
                case PublishIntentStateEnum.Burned: return StatusSeverityEnum.Error;
                case PublishIntentStateEnum.Partial: return StatusSeverityEnum.Warning;
                default: return StatusSeverityEnum.Info;
            }
        }

        /// <summary>
        /// How the update of one dependent repository stands.
        /// </summary>
        /// <param name="target">Dependent.</param>
        /// <param name="severity">Severity it is drawn with.</param>
        /// <returns>English catalog text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> is null.</exception>
        public static string Dependent(PropagationTarget target, out StatusSeverityEnum severity)
        {
            ArgumentNullException.ThrowIfNull(target);
            severity = StatusSeverityEnum.Info;
            switch (target.State)
            {
                case PropagationTargetStateEnum.Running:
                    severity = StatusSeverityEnum.Running;
                    return "Under way";
                case PropagationTargetStateEnum.Updated:
                    severity = StatusSeverityEnum.Success;
                    return "Updated";
                case PropagationTargetStateEnum.Failed:
                    severity = StatusSeverityEnum.Error;
                    return "Failed";
                case PropagationTargetStateEnum.Skipped: return "Left out";
                case PropagationTargetStateEnum.LeftForPerson: break;
                default: return "Waits";
            }

            severity = StatusSeverityEnum.Warning;
            switch (target.HoldReason)
            {
                case PropagationHoldReasonEnum.Cycle: return "Left for you: the repositories use each other in a circle";
                case PropagationHoldReasonEnum.PropagatesBack: return "Left for you: its own release would come back here";
                case PropagationHoldReasonEnum.PipelinePublishes: return "Left for you: landing there publishes by itself";
                default: return "Left for you";
            }
        }

        /// <summary>
        /// What cannot be undone, in the reader's language. What the server says and the catalog does not know is shown as it came.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="note">The note of the card or the preview.</param>
        /// <returns>Display text, each sentence once with the kinds it is about.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Permanence(ITextLocalizer loc, string? note)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (String.IsNullOrWhiteSpace(note)) return "";
            string rest = note.Trim();
            Dictionary<string, List<string>> said = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (RegistryKindEnum kind in Enum.GetValues<RegistryKindEnum>())
            {
                RegistryKindRule rule = RegistryKindRules.For(kind);
                string sentence = rule.Name + ": " + rule.Permanence;
                if (!rest.Contains(sentence, StringComparison.Ordinal)) continue;
                rest = rest.Replace(sentence, "", StringComparison.Ordinal).Trim();
                if (!said.ContainsKey(rule.Permanence)) said[rule.Permanence] = new List<string>();
                said[rule.Permanence].Add(Kind(loc, kind));
            }

            List<string> lines = said.Select(s => String.Join(", ", s.Value) + ": " + loc.T(s.Key)).ToList();

            if (rest.Length > 0) lines.Add(loc.T(rest));
            return String.Join("\n", lines);
        }

        /// <summary>
        /// The heading of a group of lines on an approval card.
        /// </summary>
        /// <param name="kind">Kind of line.</param>
        /// <returns>English catalog text.</returns>
        public static string Lines(ReleaseApprovalLineKindEnum kind)
        {
            switch (kind)
            {
                case ReleaseApprovalLineKindEnum.Alternative: return "Other numbers";
                case ReleaseApprovalLineKindEnum.Breaking: return "Breaking changes";
                case ReleaseApprovalLineKindEnum.Feature: return "New";
                case ReleaseApprovalLineKindEnum.Fix: return "Fixed";
                case ReleaseApprovalLineKindEnum.Package: return "Where it goes";
                case ReleaseApprovalLineKindEnum.File: return "Files that change";
                case ReleaseApprovalLineKindEnum.Note: return "Good to know";
                default: return "Other changes";
            }
        }

        /// <summary>
        /// The size of a step between versions.
        /// </summary>
        /// <param name="bump">Step, or null when the number follows none.</param>
        /// <returns>English catalog text.</returns>
        public static string Bump(VersionBumpEnum? bump)
        {
            switch (bump)
            {
                case VersionBumpEnum.Major: return "Breaks callers";
                case VersionBumpEnum.Minor: return "Something new";
                case VersionBumpEnum.Patch: return "Fixes only";
                default: return "Another number";
            }
        }

        /// <summary>
        /// What a condition of publishing is about.
        /// </summary>
        /// <param name="condition">Condition.</param>
        /// <returns>English catalog text.</returns>
        public static string Condition(ReleaseConditionEnum condition)
        {
            switch (condition)
            {
                case ReleaseConditionEnum.PublishAuthority: return "Permission to publish";
                case ReleaseConditionEnum.ApprovedVersion: return "Approved version";
                case ReleaseConditionEnum.VerifyPass: return "Verified result";
                case ReleaseConditionEnum.SeparateEmployees: return "A second employee verifies";
                case ReleaseConditionEnum.ArtifactHashes: return "Unchanged files";
                case ReleaseConditionEnum.RegistryGrant: return "Granted registry key";
                case ReleaseConditionEnum.PublishIntent: return "Free version number";
                case ReleaseConditionEnum.RegistryUsable: return "Usable registry";
                case ReleaseConditionEnum.PublishingHost: return "Host that can publish";
                case ReleaseConditionEnum.CommandPolicy: return "Allowed commands";
                default: return "Not a dry run";
            }
        }

        /// <summary>
        /// The page where an unmet condition is put right, or null when no single page does it.
        /// </summary>
        /// <param name="condition">What did not hold.</param>
        /// <param name="employeeId">Employee that would publish, or null.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <returns>Address, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="condition"/> is null.</exception>
        public static string? FixedAt(ReleaseConditionResult condition, string? employeeId, string? vesselId)
        {
            ArgumentNullException.ThrowIfNull(condition);
            switch (condition.Condition)
            {
                case ReleaseConditionEnum.PublishAuthority: return String.IsNullOrEmpty(employeeId) ? Routing.TabLinks.EmployeesPath : "/employees/" + Uri.EscapeDataString(employeeId);
                case ReleaseConditionEnum.SeparateEmployees: return Routing.TabLinks.EmployeesPath;
                case ReleaseConditionEnum.RegistryGrant: return Routing.TabLinks.SecretGrantsPath;
                case ReleaseConditionEnum.RegistryUsable: return String.IsNullOrEmpty(condition.RegistryId) ? Routing.TabLinks.RegistriesPath : Routing.TabLinks.Registry(condition.RegistryId);
                case ReleaseConditionEnum.PublishingHost: return "/configuration?tab=harbors";
                case ReleaseConditionEnum.CommandPolicy: return String.IsNullOrEmpty(vesselId) ? null : "/vessels/" + Uri.EscapeDataString(vesselId);
                default: return null;
            }
        }

        /// <summary>
        /// A style for a severity, for rows of a detail view.
        /// </summary>
        /// <param name="severity">Severity.</param>
        /// <returns>The style.</returns>
        public static Func<ArmadaTheme, CellStyle> Style(StatusSeverityEnum severity)
        {
            return t => StatusBadge.Style(severity, t);
        }

        /// <summary>
        /// A short form of a hash.
        /// </summary>
        /// <param name="hash">Hash, or null.</param>
        /// <returns>At most 12 characters, or a dash.</returns>
        public static string Short(string? hash)
        {
            if (String.IsNullOrEmpty(hash)) return "-";
            // A digest names its kind first, as in sha256:... and nupkg-sha256:...
            string plain = hash.Substring(hash.IndexOf(':', StringComparison.Ordinal) + 1);
            return plain.Length > 12 ? plain.Substring(0, 12) : plain;
        }

        /// <summary>
        /// The packages that a vessel publishes at a registry.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <returns>Names, or a dash.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> is null.</exception>
        public static string Packages(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            return registry.Packages.Count == 0 ? "-" : String.Join(", ", registry.Packages.Select(p => p.Package));
        }

        #endregion
    }
}
