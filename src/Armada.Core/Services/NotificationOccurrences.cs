namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Writes the notification occurrences of changes to employees, releases and credentials (AG-5.11), so every place that
    /// makes such a change names it the same way and a change told twice is delivered once. Stateless.
    /// </summary>
    public static class NotificationOccurrences
    {
        #region Public-Members

        /// <summary>
        /// How long before its expiry a credential is called near it.
        /// </summary>
        public static readonly TimeSpan KeyLead = TimeSpan.FromDays(7);

        #endregion

        #region Public-Methods

        /// <summary>
        /// A hire that was applied.
        /// </summary>
        /// <param name="hired">The employee.hired event.</param>
        /// <returns>The occurrence, or null when the event names no tenant or employee.</returns>
        public static NotificationOccurrence? Hired(ArmadaEvent? hired)
        {
            if (String.IsNullOrEmpty(hired?.TenantId) || String.IsNullOrEmpty(hired.EntityId)) return null;
            return Write(hired.TenantId, NotificationEventCatalog.HireApplied, "employee", hired.EntityId, hired.Message, "/employees/" + hired.EntityId, hired.EntityId);
        }

        /// <summary>
        /// A retune that took effect, or a trial that rolled its change back.
        /// </summary>
        /// <param name="change">The retune or trial change.</param>
        /// <param name="employeeName">Name of the employee, or null.</param>
        /// <returns>The occurrence, or null when nothing was applied or rolled back.</returns>
        public static NotificationOccurrence? Organization(OrganizationChangeEvent? change, string? employeeName)
        {
            if (String.IsNullOrEmpty(change?.TenantId) || String.IsNullOrEmpty(change.EmployeeId)) return null;
            string name = String.IsNullOrEmpty(employeeName) ? change.EmployeeId : employeeName;
            string link = "/employees/" + change.EmployeeId + "?tab=history";
            if (change.EventType == OrganizationChangeEvent.TrialChangedEventType)
            {
                if (change.TrialState != RetuneTrialStateEnum.Finished || String.IsNullOrEmpty(change.TrialId)) return null;
                if (change.Outcome == RetuneTrialOutcomeEnum.Worse)
                    return Write(change.TenantId, NotificationEventCatalog.TrialRolledBack, "trial", change.TrialId, "The trial of a change to " + name + " did worse and was rolled back", link, change.TrialId);
                return change.Outcome == RetuneTrialOutcomeEnum.Better
                    ? Write(change.TenantId, NotificationEventCatalog.RetuneApplied, "employee", change.EmployeeId, name + " was retuned: its trial did better", link, change.TrialId)
                    : null;
            }

            if (change.EventType != OrganizationChangeEvent.RetunedEventType) return null;
            if (change.Effect != RetuneEffectEnum.Activates && change.Effect != RetuneEffectEnum.WritesProjectOverride) return null;
            string key = change.RevisionId ?? change.EmployeeId + ":" + change.ChangedUtc.Ticks.ToString(CultureInfo.InvariantCulture);
            return Write(change.TenantId, NotificationEventCatalog.RetuneApplied, "employee", change.EmployeeId, name + " was retuned (" + String.Join(", ", change.Classes) + ")", link, key);
        }

        /// <summary>
        /// A release that shipped.
        /// </summary>
        /// <param name="release">The release.</param>
        /// <returns>The occurrence, or null when it has no tenant.</returns>
        public static NotificationOccurrence? Published(Release? release)
        {
            if (String.IsNullOrEmpty(release?.TenantId)) return null;
            return Write(release.TenantId, NotificationEventCatalog.ReleasePublished, "release", release.Id, "Release published: " + release.Title, "/releases/" + release.Id, release.Id);
        }

        /// <summary>
        /// A credential that expires within <see cref="KeyLead"/>. A sign-in session, which renews itself, is not told.
        /// </summary>
        /// <param name="credential">The credential.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>The occurrence, or null when it is not near its expiry.</returns>
        public static NotificationOccurrence? NearExpiry(Credential? credential, DateTime nowUtc)
        {
            if (credential == null || !credential.Active || credential.Kind == CredentialKindEnum.Session || !credential.ExpiresUtc.HasValue) return null;
            DateTime expires = credential.ExpiresUtc.Value;
            if (expires <= nowUtc || expires - nowUtc > KeyLead) return null;
            return Write(credential.TenantId, NotificationEventCatalog.KeyNearExpiry, "credential", credential.Id,
                "Key " + (String.IsNullOrWhiteSpace(credential.Name) ? credential.Id : credential.Name) + " expires on " + expires.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC",
                "/server?tab=access", credential.Id + ":" + expires.Ticks.ToString(CultureInfo.InvariantCulture));
        }

        #endregion

        #region Private-Methods

        private static NotificationOccurrence Write(string tenantId, string eventName, string subjectType, string subjectId, string title, string link, string key)
        {
            return new NotificationOccurrence
            {
                TenantId = tenantId,
                EventName = eventName,
                SubjectType = subjectType,
                SubjectId = subjectId,
                Title = title.Length > 300 ? title.Substring(0, 300) : title,
                Link = link,
                DedupeKey = eventName + ":" + key
            };
        }

        #endregion
    }
}
