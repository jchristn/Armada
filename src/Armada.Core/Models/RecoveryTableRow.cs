namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One row of the recovery decision table (R17-2.2): the situations it covers, the action, the event it emits and
    /// the failure reason it writes when the mission fails or is held.
    /// </summary>
    public sealed class RecoveryTableRow
    {
        #region Public-Members

        /// <summary>Stable row name, used in events, logs and the table test.</summary>
        public string Name { get; }

        /// <summary>Statuses the row covers.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<MissionStatusEnum> Statuses { get; }

        /// <summary>Landing modes the row covers.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<LandingModeEnum> LandingModes { get; }

        /// <summary>Causes the row covers.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<RecoveryCauseEnum> Causes { get; }

        /// <summary>Allowance states the row covers.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<RecoveryBudgetStateEnum> Budgets { get; }

        /// <summary>Stage kinds the row covers.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<RecoveryDutyKindEnum> DutyKinds { get; }

        /// <summary>
        /// Admission states the row covers.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<RecoveryAdmissionStateEnum> Admissions { get; }

        /// <summary>
        /// Workspace kinds the row covers (AG-6.7).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyCollection<WorkspaceKindEnum> Workspaces { get; }

        /// <summary>What to do.</summary>
        public WorkRecoveryActionEnum Action { get; }

        /// <summary>Event type emitted when the action is taken, or null for no event.</summary>
        public string? EventType { get; }

        /// <summary>
        /// Reason written when the mission is failed or held, with the placeholders {cause}, {used}, {limit} and
        /// {history}; null when the action never writes one.
        /// </summary>
        public string? ReasonTemplate { get; }

        #endregion

        #region Private-Members

        private static readonly RecoveryAdmissionStateEnum[] _AnyAdmission = Enum.GetValues<RecoveryAdmissionStateEnum>();
        private static readonly WorkspaceKindEnum[] _AnyWorkspace = Enum.GetValues<WorkspaceKindEnum>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Row name.</param>
        /// <param name="statuses">Statuses covered.</param>
        /// <param name="landingModes">Landing modes covered.</param>
        /// <param name="causes">Causes covered.</param>
        /// <param name="budgets">Allowance states covered.</param>
        /// <param name="dutyKinds">Stage kinds covered.</param>
        /// <param name="action">Action.</param>
        /// <param name="eventType">Event type, or null.</param>
        /// <param name="reasonTemplate">Reason template, or null.</param>
        /// <param name="admissions">Admission states the row covers, or null for every state.</param>
        /// <param name="workspaces">Workspace kinds the row covers, or null for every kind.</param>
        /// <exception cref="ArgumentNullException">Thrown when name or any set is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a set is empty.</exception>
        public RecoveryTableRow(
            string name,
            IReadOnlyCollection<MissionStatusEnum> statuses,
            IReadOnlyCollection<LandingModeEnum> landingModes,
            IReadOnlyCollection<RecoveryCauseEnum> causes,
            IReadOnlyCollection<RecoveryBudgetStateEnum> budgets,
            IReadOnlyCollection<RecoveryDutyKindEnum> dutyKinds,
            WorkRecoveryActionEnum action,
            string? eventType,
            string? reasonTemplate,
            IReadOnlyCollection<RecoveryAdmissionStateEnum>? admissions = null,
            IReadOnlyCollection<WorkspaceKindEnum>? workspaces = null)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Name = name;
            Statuses = NotEmpty(statuses, nameof(statuses));
            LandingModes = NotEmpty(landingModes, nameof(landingModes));
            Causes = NotEmpty(causes, nameof(causes));
            Budgets = NotEmpty(budgets, nameof(budgets));
            DutyKinds = NotEmpty(dutyKinds, nameof(dutyKinds));
            Action = action;
            EventType = eventType;
            ReasonTemplate = reasonTemplate;
            Admissions = admissions == null ? _AnyAdmission : NotEmpty(admissions, nameof(admissions));
            Workspaces = workspaces == null ? _AnyWorkspace : NotEmpty(workspaces, nameof(workspaces));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the row covers a situation.
        /// </summary>
        /// <param name="key">The situation.</param>
        /// <returns>True when every dimension of the key is covered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null.</exception>
        public bool Matches(RecoveryTableKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return Contains(Statuses, key.Status) && Contains(LandingModes, key.LandingMode) && Contains(Causes, key.Cause)
                && Contains(Budgets, key.Budget) && Contains(DutyKinds, key.DutyKind) && Contains(Admissions, key.Admission)
                && Contains(Workspaces, key.Workspace);
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyCollection<T> NotEmpty<T>(IReadOnlyCollection<T> values, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            if (values.Count == 0) throw new ArgumentException(name + " must not be empty.", name);
            return values;
        }

        private static bool Contains<T>(IReadOnlyCollection<T> values, T value)
        {
            foreach (T candidate in values)
                if (EqualityComparer<T>.Default.Equals(candidate, value)) return true;
            return false;
        }

        #endregion
    }
}
