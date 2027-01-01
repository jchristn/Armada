namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;

    /// <summary>
    /// The messages of other people that no captain may answer, for the administrators who can change that. The person who
    /// wrote is told in the conversation whom to ask; this tells the ones asked.
    /// </summary>
    public static class WaitingTurnInbox
    {
        /// <summary>Minutes a message waits for a captain nobody may give it before it is a Needs You item.</summary>
        public const int Minutes = 5;

        /// <summary>The most waiting turns read at once.</summary>
        public const int MaxRead = 500;

        /// <summary>
        /// Why a turn waits that only an administrator can end, or false.
        /// </summary>
        /// <param name="reason">The turn's wait reason, or null.</param>
        /// <returns>True for no captain that may answer, or a login that is signed out or turned off.</returns>
        public static bool NeedsAdministrator(MissionAssignmentBlockerReasonEnum? reason)
        {
            return reason == MissionAssignmentBlockerReasonEnum.NoEligibleCaptain || reason == MissionAssignmentBlockerReasonEnum.LoginSignedOut || reason == MissionAssignmentBlockerReasonEnum.LoginInactive;
        }

        /// <summary>
        /// Whether the caller is asked about this turn: an administrator of its tenant, and not the person who wrote it.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="turn">Turn.</param>
        /// <returns>True when the turn is on the caller's list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Asks(AuthContext auth, Turn turn)
        {
            ArgumentNullException.ThrowIfNull(auth);
            ArgumentNullException.ThrowIfNull(turn);
            if (CallerKinds.IsRun(auth) || String.IsNullOrEmpty(auth.UserId) || String.Equals(turn.UserId, auth.UserId, StringComparison.Ordinal)) return false;
            return auth.IsAdmin || auth.IsTenantAdmin && String.Equals(turn.TenantId, auth.TenantId, StringComparison.Ordinal);
        }

        /// <summary>
        /// The items of the caller: one for each message that has waited at least <see cref="Minutes"/> for a captain nobody
        /// may give it, oldest first.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="auth">Caller.</param>
        /// <param name="settings">Settings, to say when the server setting limits who answers, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<InboxItem>> ReadAsync(DatabaseDriver database, AuthContext auth, ArmadaSettings? settings = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(auth);
            List<InboxItem> items = new List<InboxItem>();
            if (!auth.IsAdmin && !auth.IsTenantAdmin) return items;
            DateTime since = DateTime.UtcNow.AddMinutes(-Minutes);
            List<Turn> waiting = (await database.Turns.EnumerateByStateAsync(TurnStateEnum.Queued, MaxRead, token).ConfigureAwait(false))
                .Where(t => NeedsAdministrator(t.WaitReason) && t.CreatedUtc <= since && Asks(auth, t)).OrderBy(t => t.CreatedUtc).ThenBy(t => t.Id, StringComparer.Ordinal).ToList();
            Dictionary<string, string> people = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, Employee?> employees = new Dictionary<string, Employee?>(StringComparer.Ordinal);
            foreach (Turn turn in waiting)
            {
                if (!people.TryGetValue(turn.UserId, out string? person))
                {
                    person = PersonName.InRecords(await database.Users.ReadByIdAsync(turn.UserId, token).ConfigureAwait(false), turn.UserId);
                    people[turn.UserId] = person;
                }

                Employee? asked = null;
                if (turn.EmployeeId != null && !employees.TryGetValue(turn.EmployeeId, out asked))
                {
                    asked = await database.Employees.ReadAsync(turn.TenantId, turn.EmployeeId, token).ConfigureAwait(false);
                    employees[turn.EmployeeId] = asked;
                }

                string employee = asked?.Name ?? turn.EmployeeId ?? "";
                bool signedOut = turn.WaitReason != MissionAssignmentBlockerReasonEnum.NoEligibleCaptain;
                bool limited = settings != null && String.IsNullOrEmpty(turn.CaptainId) && ExecutiveCaptainRouter.IsLimitedByServerSetting(asked, settings);
                items.Add(new InboxItem
                {
                    WaitingSinceUtc = turn.CreatedUtc,
                    Kind = InboxItemKinds.TurnWaiting,
                    Severity = InboxSeverityEnum.Warning,
                    EntityName = person,
                    EntityType = "turn",
                    EntityId = turn.Id,
                    EmployeeId = turn.EmployeeId,
                    EmployeeName = employee.Length == 0 ? null : employee,
                    LineageId = turn.LineageId,
                    WaitsKey = ServerMessages.InboxWaitsConversation,
                    // The conversation is the person's own; what an administrator changes is the captains.
                    Href = "/captains"
                }.Say(new ServerMessage(ServerMessages.InboxTurnWaiting, "person", person, "employee", employee),
                    new ServerMessage(signedOut ? ServerMessages.InboxTurnWaitingSignedOut : limited ? ServerMessages.InboxTurnWaitingServerCaptains : ServerMessages.InboxTurnWaitingNoCaptain)));
            }

            return items;
        }
    }
}
