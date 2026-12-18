namespace Armada.Core.Services.Triggers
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
    /// The objective side of an intake rule (AG-5.8): an issue or pull request becomes an objective owned by the trigger's
    /// executive, found again by its source id so a second delivery updates it, with its kind and priority set by the label
    /// mappings. Thread safe.
    /// </summary>
    public sealed class TriggerIntake
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ObjectiveService _Objectives;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="objectives">Objective service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TriggerIntake(DatabaseDriver database, ObjectiveService objectives)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Objectives = objectives ?? throw new ArgumentNullException(nameof(objectives));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The kind and priority an objective gets from its labels: the first mapping that matches a label sets each.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="labels">The labels.</param>
        /// <param name="kind">The kind, or null when no mapping sets one.</param>
        /// <param name="priority">The priority, or null when no mapping sets one.</param>
        public static void Map(Trigger trigger, IEnumerable<string> labels, out ObjectiveKindEnum? kind, out ObjectivePriorityEnum? priority)
        {
            kind = null;
            priority = null;
            if (trigger == null || labels == null) return;
            HashSet<string> present = new HashSet<string>(labels, StringComparer.OrdinalIgnoreCase);
            foreach (TriggerLabelMapping mapping in trigger.LabelMappings)
            {
                if (!present.Contains(mapping.Label)) continue;
                if (kind == null && mapping.Kind != null) kind = mapping.Kind;
                if (priority == null && mapping.Priority != null) priority = mapping.Priority;
            }
        }

        /// <summary>
        /// Create the objective an issue or pull request stands for, or update the one with the same source id.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="delivery">What arrived; its SourceType must be issue or pull_request.</param>
        /// <param name="lineageId">Lineage of the fire, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The objective, and whether it was created.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="InvalidOperationException">The trigger's employee or its creator is gone.</exception>
        public async Task<TriggerIntakeResult> UpsertAsync(Trigger trigger, TriggerDelivery delivery, string? lineageId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(delivery);
            if (String.IsNullOrEmpty(delivery.SourceId)) throw new ArgumentException("The delivery names no source.", nameof(delivery));
            Employee owner = await _Database.Employees.ReadAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The trigger's executive no longer exists.");
            AuthContext caller = await CallerAsync(trigger, token).ConfigureAwait(false);

            Objective? existing = await _Database.Objectives.ReadBySourceAsync(trigger.TenantId, Objective.GitHubSourceProvider, delivery.SourceId, token).ConfigureAwait(false);
            bool created = existing == null;
            Objective objective = existing ?? new Objective
            {
                TenantId = trigger.TenantId,
                UserId = caller.UserId,
                LineageId = lineageId,
                Status = ObjectiveStatusEnum.Draft,
                CreatedUtc = DateTime.UtcNow
            };

            Map(trigger, delivery.Labels, out ObjectiveKindEnum? kind, out ObjectivePriorityEnum? priority);
            objective.Title = TriggerDeliveryReader.Clip(String.IsNullOrWhiteSpace(delivery.Title) ? delivery.SourceId : delivery.Title, 200);
            objective.Description = delivery.Body;
            objective.Owner = owner.Name;
            if (kind != null) objective.Kind = kind.Value;
            if (priority != null) objective.Priority = priority.Value;
            objective.SourceProvider = Objective.GitHubSourceProvider;
            objective.SourceType = delivery.SourceType == "pull_request" ? GitHubObjectiveSourceTypeEnum.PullRequest.ToString() : GitHubObjectiveSourceTypeEnum.Issue.ToString();
            objective.SourceId = delivery.SourceId;
            objective.SourceUrl = delivery.Url;
            objective.SourceUpdatedUtc = DateTime.UtcNow;
            objective.Tags = objective.Tags.Union(delivery.Labels, StringComparer.OrdinalIgnoreCase).Take(CollectionLimits.MaxConfigItems).ToList();
            if (!String.IsNullOrEmpty(delivery.Url) && !objective.EvidenceLinks.Contains(delivery.Url, StringComparer.Ordinal)) objective.EvidenceLinks.Add(delivery.Url);
            if (!String.IsNullOrEmpty(trigger.VesselId) && !objective.VesselIds.Contains(trigger.VesselId, StringComparer.Ordinal)) objective.VesselIds.Add(trigger.VesselId);
            if (delivery.Closed && objective.Status != ObjectiveStatusEnum.Completed) objective.Status = ObjectiveStatusEnum.Cancelled;

            Objective saved = await _Objectives.PersistImportedAsync(caller, objective, token).ConfigureAwait(false);
            return new TriggerIntakeResult { Objective = saved, Created = created };
        }

        /// <summary>
        /// The person a trigger's work is done for: the one who created it, with the roles that person has now.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The caller.</returns>
        /// <exception cref="InvalidOperationException">The person is gone.</exception>
        internal async Task<AuthContext> CallerAsync(Trigger trigger, CancellationToken token)
        {
            UserMaster? user = String.IsNullOrEmpty(trigger.CreatedByUserId) ? null : await _Database.Users.ReadByIdAsync(trigger.CreatedByUserId, token).ConfigureAwait(false);
            if (user == null) throw new InvalidOperationException("The person who created the trigger no longer exists; a person must create it again.");
            return AuthContext.Authenticated(trigger.TenantId, user.Id, user.IsAdmin, user.IsTenantAdmin, "Trigger", null, user.Email);
        }

        #endregion
    }
}
