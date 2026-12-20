namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The one rule on a command that a person chooses to run on a host (O-26). A command reads what the account of its host
    /// can read: on a Harbor its credential and the work and secrets sent to it, on the Admiral host the database and the master
    /// key. So it is the act RunHostCommand of <see cref="PersonOnlyActs"/>: a signed-in person with an elevation, at the
    /// Admiral itself, whose account nobody outside the tenant just changed. A route that always runs one is held in front by
    /// <see cref="AuthorityDecisionTable"/>; a service where only the stored record says so calls <see cref="RequireAsync"/>.
    /// On the Admiral host, while it holds more than one tenant, only a server administrator runs one. A command that a record
    /// stores and Armada runs later (a workflow profile's, a vessel's, a fleet action's, a tool server's, a registry package's,
    /// a merge test command) is held the same way when it is created or changed (<see cref="RequireStoreAsync"/>); running it
    /// later is not held, so unattended pipelines and standing orders keep working.
    /// </summary>
    public static class HostCommandRule
    {
        #region Public-Members

        /// <summary>
        /// The act, as the end of "Only a signed-in person may ...".
        /// </summary>
        public const string Act = "run a command on a host";

        /// <summary>
        /// Code of a command on the Admiral host that a server administrator has to run.
        /// </summary>
        public const string AdmiralHostAdminOnlyCode = "AdmiralHostAdminOnly";

        /// <summary>
        /// The rule in a sentence, for the description of each route it holds.
        /// </summary>
        public const string Note = " The act of a signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more than one tenant, server admins only (403 AdmiralHostAdminOnly).";

        /// <summary>
        /// The act of storing a command, as the end of "Only a signed-in person may ...".
        /// </summary>
        public const string StoreAct = "store a command that runs on a host";

        /// <summary>
        /// The rule on stored commands in a sentence, for the description of each route it holds.
        /// </summary>
        public const string StoreNote = " Creating or changing a stored command takes a signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the Admiral's own host, while it holds more than one tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are not held.";

        #endregion

        #region Private-Members

        private static readonly HashSet<string> _StoreTools = new HashSet<string>(StringComparer.Ordinal)
        {
            "create_workflow_profile", "update_workflow_profile", "add_vessel", "update_vessel", "create_fleet_action", "update_fleet_action",
            "register_tool_server", "update_tool_server", "add_registry", "update_registry", "enqueue_merge"
        };

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Refuse a caller that may not run a chosen command on a host. Call it before anything runs.
        /// </summary>
        /// <param name="database">Database, which holds the accounts that are held back.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static Task RequireAsync(DatabaseDriver database, AuthContext caller, CancellationToken token = default)
        {
            return PersonProof.RequireAtAdmiralAsync(database, caller, Act, token);
        }

        /// <summary>
        /// Refuse a command on the Admiral's own host to a caller that is no server administrator while the Admiral holds more
        /// than one tenant: the host holds every tenant's records.
        /// </summary>
        /// <param name="database">Database, which holds the tenants.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown with <see cref="AdmiralHostAdminOnlyCode"/> when the caller is refused.</exception>
        public static async Task RequireAdmiralHostAsync(DatabaseDriver database, AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            if (caller.IsAdmin || !await IsSharedAsync(database, token).ConfigureAwait(false)) return;
            throw new PersonOnlyException("This Admiral holds more than one tenant, and a command on its own host can read the records of every tenant, so only a server administrator may run one there. Set the vessel's preferred Harbor to run it on a Harbor, or ask a server administrator.", AdmiralHostAdminOnlyCode);
        }

        /// <summary>
        /// Refuse a change that sets a command a record stores and Armada later runs on a host, unless the caller may store one:
        /// a signed-in person with an elevation, at the Admiral, whose account nobody outside the tenant just changed, and where
        /// the command can run on the Admiral's own host of several tenants a server administrator. A change that sets no new
        /// command (it keeps them, or only takes one away) stays with the role. Call it before anything is stored.
        /// </summary>
        /// <param name="database">Database, which holds the accounts that are held back and the tenants.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="before">The stored record's commands, or null for a new record.</param>
        /// <param name="after">The commands as they would be stored.</param>
        /// <param name="mayRunOnAdmiralHost">Whether the commands can run on the Admiral's own host: see <see cref="MayRunOnAdmiralHost"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database, the caller or after is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static async Task RequireStoreAsync(DatabaseDriver database, AuthContext caller, StoredCommands? before, StoredCommands after, bool mayRunOnAdmiralHost, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(after);
            if (after.NewSince(before).Count == 0) return;
            await PersonProof.RequireAtAdmiralAsync(database, caller, StoreAct, token).ConfigureAwait(false);
            if (mayRunOnAdmiralHost) await RequireAdmiralHostAsync(database, caller, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a merge entry whose own test command the caller may not store (<see cref="RequireStoreAsync"/>). The command runs
        /// where the entry's vessel runs, when the entry is tested. An entry without one runs the queue's test command.
        /// </summary>
        /// <param name="database">Database, which holds the vessel, the accounts that are held back and the tenants.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="entry">Entry as it would be stored.</param>
        /// <param name="hostedMode">Whether the Admiral runs in hosted mode.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static async Task RequireMergeTestAsync(DatabaseDriver database, AuthContext caller, MergeEntry entry, bool hostedMode, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(entry);
            if (String.IsNullOrWhiteSpace(entry.TestCommand)) return;
            Vessel? vessel = String.IsNullOrWhiteSpace(entry.VesselId) ? null : await database.Vessels.ReadAsync(entry.VesselId, token).ConfigureAwait(false);
            await RequireStoreAsync(database, caller, null, StoredCommands.Named(nameof(MergeEntry.TestCommand), entry.TestCommand), MayRunOnAdmiralHost(hostedMode, vessel), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a stored command can run on the Admiral's own host: not on a hosted Admiral, which runs none there, and not for
        /// a record of one vessel that names a preferred Harbor. A record of no single vessel can reach one on the Admiral host.
        /// </summary>
        /// <param name="hostedMode">Whether the Admiral runs in hosted mode.</param>
        /// <param name="vessel">The one vessel the record belongs to, or null.</param>
        /// <returns>True when it can.</returns>
        public static bool MayRunOnAdmiralHost(bool hostedMode, Vessel? vessel)
        {
            return !hostedMode && (vessel == null || String.IsNullOrWhiteSpace(vessel.PreferredHarborId));
        }

        /// <summary>
        /// Refuse the approval of a proposal that runs a command on a host or stores one, before the approval is used up, when
        /// the person who approves may not do that act: the person is then asked for their password and approves again
        /// (ElevationRequired), or told why not. Arguments that cannot be read count as such a call.
        /// </summary>
        /// <param name="database">Database, which holds the records a proposal names.</param>
        /// <param name="caller">Who approves.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database, the caller or the proposal is null.</exception>
        public static async Task<ActRefusal?> CheckApprovalAsync(DatabaseDriver database, AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(proposal);
            string? act = await ActOfAsync(database, proposal, token).ConfigureAwait(false);
            if (act == null) return null;
            try
            {
                await PersonProof.RequireAtAdmiralAsync(database, caller, act, token).ConfigureAwait(false);
                return null;
            }
            catch (PersonOnlyException ex)
            {
                return new ActRefusal(ex.Code, ex.Message);
            }
        }

        /// <summary>
        /// Whether the Admiral holds more than one tenant.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public static async Task<bool> IsSharedAsync(DatabaseDriver database, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            List<TenantMetadata> tenants = await database.Tenants.EnumerateAsync(token).ConfigureAwait(false);
            return tenants.Count(t => !String.Equals(t.Id, Constants.SystemTenantId, StringComparison.Ordinal)) > 1;
        }

        #endregion

        #region Private-Methods

        // The act a proposed call performs: running a command on a host, storing one, or neither (null).
        private static async Task<string?> ActOfAsync(DatabaseDriver database, Proposal proposal, CancellationToken token)
        {
            string tool = proposal.ToolName ?? String.Empty;
            PersonOnlyAct? declared = PersonOnlyActs.Match(PersonOnlyActs.ForTool(tool), proposal.ArgumentsText);
            if (declared != null && declared.Area == Enums.PersonOnlyAreaEnum.Hosts) return Act;
            bool stores = _StoreTools.Contains(tool);
            bool runsAction = String.Equals(tool, "run_fleet_action", StringComparison.Ordinal);
            bool retries = String.Equals(tool, "retry_check_run", StringComparison.Ordinal);
            if (!stores && !runsAction && !retries) return null;

            HostCommandArguments? named = Read(proposal.ArgumentsText);
            string tenantId = proposal.TenantId ?? Constants.DefaultTenantId;
            if (stores) return named == null || named.NamesCommand ? StoreAct : null;
            if (named == null) return Act;
            if (retries)
            {
                if (String.IsNullOrWhiteSpace(named.CheckRunId)) return null;
                CheckRun? prior = await database.CheckRuns.ReadAsync(named.CheckRunId.Trim(), new CheckRunQuery { TenantId = tenantId }, token).ConfigureAwait(false);
                return prior != null && prior.CommandOverridden != false ? Act : null;
            }

            if (String.IsNullOrWhiteSpace(named.ActionId)) return named.IsMission && String.IsNullOrWhiteSpace(named.ApplicabilityCommand) && String.IsNullOrWhiteSpace(named.ApplicabilityCommandWindows) ? null : Act;
            FleetAction? action = await database.FleetActions.ReadAsync(tenantId, named.ActionId.Trim(), token).ConfigureAwait(false);
            return action != null && StoredCommands.Of(action).Commands.Count > 0 ? Act : null;
        }

        private static HostCommandArguments? Read(string? arguments)
        {
            if (String.IsNullOrWhiteSpace(arguments)) return new HostCommandArguments();
            try
            {
                return JsonSerializer.Deserialize<HostCommandArguments>(arguments, _Json);
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is NotSupportedException || ex is InvalidOperationException)
            {
                return null;
            }
        }

        #endregion
    }
}
