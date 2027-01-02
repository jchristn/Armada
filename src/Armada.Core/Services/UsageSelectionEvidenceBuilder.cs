namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Settings;

    // Shared normalization for previews and transaction-time admission checks.
    internal static class UsageSelectionEvidenceBuilder
    {
        internal static void Apply(UsageSelectionCandidate candidate, Captain captain, UsageSelectionAccountEvidence account,
            IReadOnlyList<UsageSelectionBudgetTotals> totals, string tenantId, bool captureEnabled)
        {
            // UT-04: a captain's usage is read by its own capture while the server-wide switch is on, and otherwise, when
            // it is bound to a runtime login, by the login refresh (ML-4.8), which probes in Auto mode. Evidence from
            // either counts; only an unbound captain with capture off has none.
            bool ownCapture = captureEnabled && captain.UsageCaptureActive;
            bool loginRefresh = !ownCapture && !String.IsNullOrEmpty(captain.LoginId);
            string? fingerprint = ownCapture
                ? UsageAccountResolver.CaptureFingerprint(captain)
                : UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, captain.LoginId);
            string revision = UsageAccountResolver.ConfigurationRevision(account.HostId, captain.Runtime, fingerprint);
            string groupKey = UsageAccountResolver.GroupKey(tenantId, account.HostId, captain.Runtime, fingerprint);
            candidate.CooldownUntilUtc = account.CooldownUntilUtc;
            candidate.Provider = account.Provider;
            candidate.IdentityVerified = account.Runtime == captain.Runtime && (ownCapture || loginRefresh);
            MarkCaptureOff(candidate, captain, captureEnabled);
            candidate.ConfigurationMatches = account.ConfigurationRevision == revision && account.CaptureContextKey == UsageAccountResolver.CaptureContextKey(groupKey, revision)
                && (String.IsNullOrEmpty(captain.UsageCaptureHarborId) || captain.UsageCaptureHarborId == account.HostId)
                && SameLogin(account.SnapshotLoginId, captain.LoginId);
            candidate.CapturedUtc = account.CapturedUtc; candidate.Status = account.Status; candidate.Source = account.Source;
            candidate.EffectiveCaptureIntervalSeconds = account.EffectiveIntervalSeconds;
            List<UsageSelectionBudgetTotals> accountTotals = totals.Where(t => t.HostId == account.HostId && t.Runtime == account.Runtime.ToString() && t.AccountKey == account.AccountKey)
                .DistinctBy(t => t.WindowKey + ":" + t.Generation).ToList();
            candidate.HasUncertainDebt = accountTotals.Any(t => t.HasUncertainDebt);
            foreach (UsageWindow window in UsageWindowsJson.Deserialize(account.WindowsJson))
            {
                if (window == null) { candidate.Windows.Add(new UsageSelectionWindowEvidence()); continue; }
                string key = UsageBudgetIdentity.WindowKey(window, CustomRevision(captain, account, captureEnabled));
                candidate.Windows.Add(new UsageSelectionWindowEvidence { Window = window,
                    ScopeApplies = String.IsNullOrEmpty(window.Scope) || String.Equals(window.Scope, "account", StringComparison.OrdinalIgnoreCase)
                        || (AntigravityModelGroups.Of(window) != null && AntigravityModelGroups.Applies(window, candidate.Model)),
                    WindowIdentityConfirmed = !String.IsNullOrWhiteSpace(window.Name)
                        && UsageSelectionEvidenceSanitizer.Label(window.Name) == window.Name
                        && UsageSelectionEvidenceSanitizer.Label(window.Model) == window.Model
                        && UsageSelectionEvidenceSanitizer.Label(window.Scope) == window.Scope
                        && UsageSelectionEvidenceSanitizer.Label(window.Unit) == window.Unit,
                    ActiveReservationPercent = accountTotals.Where(t => t.WindowKey == key).Sum(t => t.ActivePercent),
                    UnsettledPercent = accountTotals.Where(t => t.WindowKey == key).Sum(t => t.UnsettledPercent) });
            }
            foreach (IGrouping<string, UsageSelectionWindowEvidence> duplicate in candidate.Windows.GroupBy(w => UsageBudgetIdentity.WindowKey(w.Window)).Where(g => g.Count() > 1))
                foreach (UsageSelectionWindowEvidence window in duplicate) window.WindowIdentityConfirmed = false;
        }

        // The windows of a custom command are its own; those a login refresh read are shared by every captain on the login.
        internal static string? CustomRevision(Captain captain, UsageSelectionAccountEvidence? account, bool captureEnabled)
        {
            return captureEnabled && captain.UsageCaptureActive && captain.UsageCaptureMode == UsageCaptureModeEnum.Custom ? account?.ConfigurationRevision : null;
        }

        // UT-04: with the server-wide switch off, an unbound captain's usage is not read at all, so lowest usage cannot
        // rank it; the candidate says so (UsageCaptureDisabled) instead of the generic UsageIdentityUnknown.
        internal static void MarkCaptureOff(UsageSelectionCandidate candidate, Captain captain, bool captureEnabled)
        {
            candidate.UsageCaptureOff = !captureEnabled && String.IsNullOrEmpty(captain.LoginId);
        }

        // UX2-T19: evidence counts only when its snapshot was captured under the captain's current login (both null for
        // the host default). A snapshot from before a rebinding belongs to the earlier login and never ranks the captain.
        internal static bool SameLogin(string? snapshotLoginId, string? captainLoginId)
        {
            string? snapshot = String.IsNullOrWhiteSpace(snapshotLoginId) ? null : snapshotLoginId.Trim();
            string? captain = String.IsNullOrWhiteSpace(captainLoginId) ? null : captainLoginId.Trim();
            return String.Equals(snapshot, captain, StringComparison.Ordinal);
        }

        internal static bool CanReserve(UsageSelectionCandidate input, UsageSelectionWindowEvidence evidence, UsageSelectionSettings settings, DateTime nowUtc)
        {
            UsageWindow window = evidence.Window;
            bool known = window.UsedPercent.HasValue ? Double.IsFinite(window.UsedPercent.Value) && window.UsedPercent >= 0
                : window.Used >= 0 && window.Limit > 0 && !String.IsNullOrWhiteSpace(window.Unit);
            bool applicable = evidence.ScopeApplies && evidence.WindowIdentityConfirmed
                && (String.IsNullOrWhiteSpace(window.Model) || String.Equals(window.Model.Trim(), input.Model?.Trim(), StringComparison.OrdinalIgnoreCase));
            return input.IdentityVerified && input.ConfigurationMatches && input.Status == UsageSnapshotStatusEnum.Ok
                && input.Source != UsageCaptureSourceEnum.Derived && Enum.IsDefined(typeof(UsageCaptureSourceEnum), input.Source)
                && applicable && known && input.CapturedUtc.HasValue && input.CapturedUtc <= nowUtc + UsageQuotaPolicy.MaximumFutureSkew
                && (nowUtc - input.CapturedUtc.Value).TotalSeconds <= Math.Min(settings.MaximumFreshnessSeconds,
                    UsageQuotaPolicy.FreshnessHorizon(input.EffectiveCaptureIntervalSeconds).TotalSeconds)
                && (!window.ResetsUtc.HasValue || window.ResetsUtc > nowUtc);
        }
    }
}
