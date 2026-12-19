namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The weekly digest (AG-9.23): five sentences that answer an owner's five questions about the week that ended, sent to the
    /// tenant's notification endpoints on Monday morning. It holds numbers and employee names, and no text of any work.
    /// </summary>
    public sealed class InsightsDigestService
    {
        /// <summary>
        /// Hour of Monday, in the tenant's time zone, from which the digest is sent.
        /// </summary>
        public const int SendHour = 8;

        private readonly string _Header = "[InsightsDigestService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly InsightsService _Insights;
        private readonly INotificationEvents _Notifications;
        private readonly Func<DateTime> _UtcNow;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="insights">Insights.</param>
        /// <param name="notifications">Where the digest is raised.</param>
        /// <param name="utcNow">Clock; null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public InsightsDigestService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, InsightsService insights, INotificationEvents notifications, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Insights = insights ?? throw new ArgumentNullException(nameof(insights));
            _Notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Raise the digest of last week for every tenant where it is Monday morning. Each endpoint takes a week's digest once, so a
        /// pass can run any number of times.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Deliveries queued.</returns>
        public async Task<int> RunAsync(CancellationToken token = default)
        {
            if (!_Settings.Insights.WeeklyDigest) return 0;
            int queued = 0;
            foreach (TenantMetadata tenant in await _Database.Tenants.EnumerateByStateAsync(TenantStateEnum.Active, token).ConfigureAwait(false))
            {
                DateTime local = TimeZoneInfo.ConvertTimeFromUtc(_UtcNow(), InsightDays.OrUtc(tenant.TimeZone));
                if (local.DayOfWeek != DayOfWeek.Monday || local.Hour < SendHour) continue;
                // Nothing is counted for a tenant that takes no digest.
                if ((await _Database.NotificationEndpoints.EnumerateSubscribedAsync(tenant.Id, NotificationEventCatalog.InsightsDigest, token).ConfigureAwait(false)).Count == 0) continue;
                try
                {
                    DateOnly monday = DateOnly.FromDateTime(local);
                    string? text = await ComposeAsync(tenant, monday.AddDays(-7), token).ConfigureAwait(false);
                    if (text == null) continue;
                    string week = InsightDays.Text(monday.AddDays(-7));
                    queued += await _Notifications.RaiseAsync(new NotificationOccurrence
                    {
                        TenantId = tenant.Id, EventName = NotificationEventCatalog.InsightsDigest, SubjectType = "insights", SubjectId = week, Title = "Insights for the week of " + week, Detail = text, Link = "/insights?from=" + week + "&to=" + InsightDays.Text(monday.AddDays(-1)),
                        DedupeKey = NotificationEventCatalog.InsightsDigest + ":" + week
                    }, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "digest of tenant " + tenant.Id + " failed: " + ex.Message);
                }
            }

            return queued;
        }

        /// <summary>
        /// Write the digest of a week.
        /// </summary>
        /// <param name="tenant">Tenant.</param>
        /// <param name="monday">First day of the week.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text, or null when the week had no work and took nothing from anyone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenant is null.</exception>
        public async Task<string?> ComposeAsync(TenantMetadata tenant, DateOnly monday, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenant);
            AuthContext reader = new AuthContext { IsAuthenticated = true, TenantId = tenant.Id, IsTenantAdmin = true, AuthMethod = "Digest" };
            InsightsReport attention = await _Insights.ReadAsync(reader, InsightViewEnum.Attention, Week(monday, "by_kind"), token).ConfigureAwait(false);
            InsightsReport organization = await _Insights.ReadAsync(reader, InsightViewEnum.Organization, Week(monday, "retunes"), token).ConfigureAwait(false);
            if ((attention.Values[InsightCatalog.AttentionActs].Numerator ?? 0) == 0 && (organization.Values[InsightCatalog.MissionsFinished].Numerator ?? 0) == 0) return null;

            List<string> lines = new List<string>
            {
                "Attention. " + attention.Comparisons.First(c => c.DefinitionId == InsightCatalog.AttentionPerChange).Text + ".",
                "Waiting. " + WaitText(attention)
            };
            InsightsReport people = await _Insights.ReadAsync(reader, InsightViewEnum.People, Week(monday, "by_employee"), token).ConfigureAwait(false);
            lines.Add("Work. " + organization.Values[InsightCatalog.MissionsFinished].Text + " missions finished, " + organization.Values[InsightCatalog.ChangesLanded].Text + " changes landed. " + StrugglingText(people));
            lines.Add("Retunes. " + await RetunesTextAsync(reader, organization.Tables[0], token).ConfigureAwait(false));
            InsightsReport capacity = await _Insights.ReadAsync(reader, InsightViewEnum.Capacity, Week(monday, "by_executive"), token).ConfigureAwait(false);
            lines.Add("Allowance. " + AllowanceText(capacity));
            lines.Add("Days are those of " + attention.TimeZone + ".");
            return String.Join("\n", lines);
        }

        /// <summary>
        /// Measures of a view that a root executive's brief carries.
        /// </summary>
        internal static List<InsightDefinition> BriefMeasures(InsightViewEnum view)
        {
            string[] ids = view == InsightViewEnum.Attention ? new[] { InsightCatalog.AttentionPerChange, InsightCatalog.AttentionActs, InsightCatalog.ChangesShipped }
                : view == InsightViewEnum.Organization ? new[] { InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.RetunesApplied }
                : new[] { InsightCatalog.Tokens };
            return ids.Select(i => InsightCatalog.Get(i).Definition).ToList();
        }

        private static InsightsQuery Week(DateOnly monday, string table)
        {
            return new InsightsQuery { From = InsightDays.Text(monday), To = InsightDays.Text(monday.AddDays(6)), Table = table };
        }

        private static string WaitText(InsightsReport attention)
        {
            InsightValue wait = attention.Values[InsightCatalog.AttentionWait];
            if (wait.Unavailable) return "No answered item recorded how long it waited.";
            InsightRow? slowest = attention.Tables[0].Rows.Where(r => r.Values.TryGetValue(InsightCatalog.AttentionWait, out InsightValue? v) && v.Value.HasValue).OrderByDescending(r => r.Values[InsightCatalog.AttentionWait].Value).ThenBy(r => r.Key, StringComparer.Ordinal).FirstOrDefault();
            return "An item waited " + wait.Text + " for its answer." + (slowest == null ? "" : " " + slowest.Key + " items waited longest.");
        }

        // Somebody stands out only when the interval of their rate lies wholly below everyone's.
        private static string StrugglingText(InsightsReport people)
        {
            InsightValue all = people.Values[InsightCatalog.FirstPassRate];
            List<InsightRow> below = all.Lower == null ? new List<InsightRow>() : people.Tables[0].Rows.Where(r => r.Values[InsightCatalog.FirstPassRate].Upper < all.Lower).OrderBy(r => r.Values[InsightCatalog.FirstPassRate].Value).Take(3).ToList();
            return below.Count == 0 ? "No employee's first-pass rate stands out." : "Below the others at the first review: " + String.Join("; ", below.Select(r => (r.Name ?? r.Key) + ", " + r.Values[InsightCatalog.FirstPassRate].Text)) + ".";
        }

        private async Task<string> RetunesTextAsync(AuthContext reader, InsightTable retunes, CancellationToken token)
        {
            if (retunes.TotalRows == 0) return retunes.Note != null && retunes.Rows.Count == 0 && retunes.Note == InsightsReader.NotRolled ? retunes.Note : "None.";
            List<string> texts = new List<string>();
            foreach (InsightRow row in retunes.Rows.Take(3))
            {
                EmployeeRevision? revision = await _Database.EmployeeRevisions.ReadAsync(reader.TenantId!, row.Key, token).ConfigureAwait(false);
                if (revision == null) continue;
                RevisionEffect effect = await _Insights.ReadEffectAsync(reader, revision.EmployeeId, revision.Number, null, token).ConfigureAwait(false);
                texts.Add(effect.EmployeeName + " revision " + effect.Number.ToString(CultureInfo.InvariantCulture) + ": " + effect.Summary);
            }

            int more = retunes.TotalRows - texts.Count;
            return String.Join(" ", texts) + (more > 0 ? " And " + more.ToString(CultureInfo.InvariantCulture) + " more." : "");
        }

        private static string AllowanceText(InsightsReport capacity)
        {
            InsightValue tokens = capacity.Values[InsightCatalog.Tokens];
            if (tokens.Unavailable) return tokens.Text + ".";
            List<InsightRow> top = capacity.Tables[0].Rows.Where(r => (r.Values[InsightCatalog.Tokens].Numerator ?? 0) > 0).OrderByDescending(r => r.Values[InsightCatalog.Tokens].Numerator).ThenBy(r => r.Key, StringComparer.Ordinal).Take(3).ToList();
            string parts = String.Join(", ", top.Select(r => (r.Name ?? r.Key) + " " + r.Values[InsightCatalog.Tokens].Text));
            return tokens.Text + " tokens" + (parts.Length > 0 ? ": " + parts : "") + ". Missions waited " + capacity.Values[InsightCatalog.CapacityWait].Text + " for a seat or allowance.";
        }
    }
}
