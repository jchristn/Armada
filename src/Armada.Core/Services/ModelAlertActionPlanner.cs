namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Works out the suggested actions of a model alert and whether each can be applied now (docs/MODEL_HETEROGENEITY.md,
    /// Alerts). Read only: it never changes an employee, captain, template or routing.
    /// </summary>
    public class ModelAlertActionPlanner
    {
        #region Public-Members

        /// <summary>
        /// Why the compact template action is unavailable: there is no prompt variant per model profile and employee.
        /// </summary>
        public const string CompactUnavailableReason = "Armada has no prompt variant per model profile and employee: the variant comes from a voyage captain override or from the captain's promptVariant runtime option, which applies to every employee the captain serves, and the profile's Rendering.Template is not applied at launch yet. Compare variants with run_battery (promptVariant Compact), then set promptVariant on the captain if it helps.";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ModelAlertActionPlanner(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the plan of an alert.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <param name="viewer">Caller whose employee visibility applies, or null to accept the alert tenant's employees.</param>
        /// <param name="defaultIgnoreDays">Days an Ignore hides the alert by default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when alert is null.</exception>
        public async Task<ModelAlertActionPlan> PlanAsync(ModelAlert alert, AuthContext? viewer, int defaultIgnoreDays, CancellationToken token = default)
        {
            if (alert == null) throw new ArgumentNullException(nameof(alert));
            ModelAlertActionPlan plan = new ModelAlertActionPlan();
            if (alert.Rule == ModelAlertRuleEnum.TierSuggestion) return await PlanTierAsync(alert, plan, defaultIgnoreDays, token).ConfigureAwait(false);

            List<Captain> tenantCaptains = String.IsNullOrEmpty(alert.TenantId)
                ? await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)
                : await _Database.Captains.EnumerateAsync(alert.TenantId!, token).ConfigureAwait(false);
            plan.ProfileCaptains = tenantCaptains
                .Where(c => String.Equals(c.ModelProfileId, alert.ProfileId, StringComparison.Ordinal))
                .OrderBy(c => c.State == CaptainStateEnum.Idle ? 0 : 1).ThenBy(c => c.Id, StringComparer.Ordinal)
                .ToList();
            HashSet<string> onProfile = new HashSet<string>(plan.ProfileCaptains.Select(c => c.Id), StringComparer.Ordinal);
            List<Captain> others = tenantCaptains.Where(c => !onProfile.Contains(c.Id)).ToList();

            Employee? employee = await EmployeeScopeLookup.ReadAsync(_Database, alert.TenantId, alert.EmployeeId ?? alert.EmployeeName, viewer?.UserId, token).ConfigureAwait(false);
            if (employee != null && !Visible(employee, alert, viewer)) employee = null;
            plan.Employee = employee;
            if (employee != null)
            {
                for (int i = 0; i < employee.CaptainPriorities.Count; i++)
                {
                    EmployeeCaptainPriority entry = employee.CaptainPriorities[i];
                    if (String.IsNullOrWhiteSpace(entry.Model)) continue;
                    if (!plan.ProfileCaptains.Any(c => EmployeeCaptainPrioritySelector.Matches(entry, c))) continue;
                    if (others.Any(c => EmployeeCaptainPrioritySelector.Matches(entry, c))) continue;
                    plan.EntryIndexes.Add(i);
                }
                plan.DefaultCaptainOnProfile = !String.IsNullOrEmpty(employee.DefaultCaptainId) && onProfile.Contains(employee.DefaultCaptainId!);
            }

            string employeeName = String.IsNullOrWhiteSpace(alert.EmployeeName) ? "employee" : alert.EmployeeName;
            string model = String.IsNullOrWhiteSpace(alert.Model) ? alert.ProfileId : alert.Model!;
            string? routingReason = RoutingUnavailableReason(plan, employeeName);

            ModelAlertSuggestedAction moveDown = new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.MoveDown,
                Label = "Move down in " + employeeName + " priorities",
                Description = "Moves the " + employeeName + " captain priority entries that select only " + model + " captains to the bottom of the list."
            };
            int count = employee?.CaptainPriorities.Count ?? 0;
            bool alreadyLast = plan.EntryIndexes.Count > 0 && plan.EntryIndexes.SequenceEqual(Enumerable.Range(count - plan.EntryIndexes.Count, plan.EntryIndexes.Count));
            string? moveReason = routingReason ?? (plan.EntryIndexes.Count == 0
                ? "No " + employeeName + " captain priority entry selects only " + model + " captains."
                : (alreadyLast ? "The entries are already at the bottom of the " + employeeName + " priorities." : null));
            SetAvailability(moveDown, moveReason);
            plan.Actions.Add(moveDown);

            ModelAlertSuggestedAction remove = new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.RemoveFromEmployee,
                Label = "Remove from " + employeeName,
                Description = "Removes the " + employeeName + " captain priority entries that select only " + model + " captains, and clears the default captain when it is on this profile."
            };
            SetAvailability(remove, routingReason ?? (plan.EntryIndexes.Count == 0 && !plan.DefaultCaptainOnProfile
                ? "No " + employeeName + " captain priority entry or default captain selects only " + model + " captains."
                : null));
            plan.Actions.Add(remove);

            plan.Actions.Add(new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.CompactTemplate,
                Label = "Switch to the compact template",
                Description = "Render the Compact prompt variant for " + model + " as " + employeeName + ".",
                Available = false,
                UnavailableReason = CompactUnavailableReason,
                Recommended = alert.Rule == ModelAlertRuleEnum.ProtocolRepairRate
            });

            Captain? evaluateCaptain = plan.ProfileCaptains.FirstOrDefault();
            ModelAlertSuggestedAction reevaluate = new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.Reevaluate,
                Label = "Re-evaluate",
                Description = evaluateCaptain == null
                    ? "Starts a Quick Evaluate of a captain on this profile, within the evaluation budgets."
                    : "Starts a Quick Evaluate of captain " + evaluateCaptain.Name + " (" + evaluateCaptain.Id + "), within the evaluation budgets."
            };
            SetAvailability(reevaluate, evaluateCaptain == null ? "No captain is linked to this profile." : null);
            plan.Actions.Add(reevaluate);

            plan.Actions.Add(new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.Ignore,
                Label = "Ignore for " + defaultIgnoreDays + " days",
                Description = "Hides this alert from the inbox for " + defaultIgnoreDays + " days (or the days given); it shows again afterwards if the condition still holds."
            });
            return plan;
        }

        #endregion

        #region Private-Methods

        private async Task<ModelAlertActionPlan> PlanTierAsync(ModelAlert alert, ModelAlertActionPlan plan, int defaultIgnoreDays, CancellationToken token)
        {
            ModelProfile? profile = await _Database.ModelProfiles.ReadAsync(alert.ProfileId, token).ConfigureAwait(false);
            if (profile != null && !String.Equals(profile.TenantId, alert.TenantId, StringComparison.Ordinal)) profile = null;
            plan.Profile = profile;
            CaptainTierEnum? suggested = profile?.Tiering.SuggestedTier;
            string model = String.IsNullOrWhiteSpace(alert.Model) ? alert.ProfileId : alert.Model!;
            ModelAlertSuggestedAction apply = new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.ApplyTier,
                Label = suggested.HasValue ? "Apply tier " + suggested.Value : "Apply tier",
                Description = "Sets the tier of model profile " + model + " to the suggested tier, so routing uses it for captains on this profile that set no tier of their own.",
                Recommended = true
            };
            SetAvailability(apply, profile == null ? "The model profile was not found."
                : !suggested.HasValue ? "The profile has no tier suggestion now."
                : profile.Tiering.Tier == suggested ? "The profile already has tier " + suggested.Value + "." : null);
            plan.Actions.Add(apply);
            plan.Actions.Add(new ModelAlertSuggestedAction
            {
                Action = ModelAlertActionEnum.Ignore,
                Label = "Dismiss for " + defaultIgnoreDays + " days",
                Description = "Hides this suggestion from the inbox for " + defaultIgnoreDays + " days (or the days given); it shows again afterwards if the data still suggests it, or at once if the data suggests another tier."
            });
            return plan;
        }

        private static string? RoutingUnavailableReason(ModelAlertActionPlan plan, string employeeName)
        {
            if (plan.Employee == null) return "Employee " + employeeName + " was not found.";
            if (plan.ProfileCaptains.Count == 0) return "No captain is linked to this profile.";
            return null;
        }

        private static void SetAvailability(ModelAlertSuggestedAction action, string? reason)
        {
            action.Available = reason == null;
            action.UnavailableReason = reason;
        }

        private static bool Visible(Employee employee, ModelAlert alert, AuthContext? viewer)
        {
            if (viewer != null) return ScopedVisibility.CanView(viewer, employee.Scope, employee.TenantId, employee.UserId);
            return String.IsNullOrEmpty(employee.TenantId) || String.Equals(employee.TenantId, alert.TenantId, StringComparison.Ordinal);
        }

        #endregion
    }
}
