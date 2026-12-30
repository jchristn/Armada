namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Gives a run the value of a secret its employee was granted, when it asks (get_secret). Whether it may have it is decided
    /// by <see cref="SecretDeliveryPlanner"/>, as for a launch. A value that only a Harbor holds never comes here: the run has it
    /// in its environment. Thread safe.
    /// </summary>
    public sealed class SecretFetchService
    {
        #region Private-Members

        private readonly string _Header = "[SecretFetchService] ";
        private readonly DatabaseDriver _Database;
        private readonly ISecretDeliveryPlanner _Planner;
        private readonly ISecretDeliveryService _Delivery;
        private readonly SecretRunHosts _Hosts;
        private readonly LoggingModule _Logging;
        private readonly IReleaseSecretGate? _Release;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="planner">Decides.</param>
        /// <param name="delivery">Reads and records.</param>
        /// <param name="hosts">Where the runs under way are.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="release">Names the registry a mission publishes to, or null when there is no release pipeline.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public SecretFetchService(DatabaseDriver database, ISecretDeliveryPlanner planner, ISecretDeliveryService delivery, SecretRunHosts hosts, LoggingModule logging, IReleaseSecretGate? release = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _Delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            _Hosts = hosts ?? throw new ArgumentNullException(nameof(hosts));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Release = release;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Get a secret for the run that calls.
        /// </summary>
        /// <param name="caller">The caller, known by its run token.</param>
        /// <param name="secret">The secret, by id or name.</param>
        /// <param name="reason">What it is for, for the log, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or why not and what to change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<AuthorityResult<FetchedSecret>> GetAsync(AuthContext caller, string? secret, string? reason = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string wanted = secret?.Trim() ?? String.Empty;
            if (wanted.Length == 0) return Refuse(EmployeeWriteStatusEnum.Invalid, "secret is required: the id (sec_ prefix) or the name of the secret.");
            if (String.IsNullOrEmpty(caller.TenantId) || String.IsNullOrEmpty(caller.RunTokenId) || String.IsNullOrEmpty(caller.EmployeeId))
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "get_secret gives a value to an employee at work. A person reveals a secret in the vault.");

            SecretRun? run = await ReadRunAsync(caller, token).ConfigureAwait(false);
            if (run == null) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Armada does not know on which host this run is, so it gives it no secret. Try again in a new turn.");
            if (run.Kind == SecretRunKindEnum.Turn && !run.StartedByPerson) return Refuse(EmployeeWriteStatusEnum.Forbidden, run.NotByPerson!);

            List<SecretGrant> held = await _Database.SecretGrants.ListByEmployeeAsync(run.TenantId, caller.EmployeeId, token).ConfigureAwait(false);
            Secret? found = await _Database.VaultSecrets.ReadAsync(run.TenantId, wanted, token).ConfigureAwait(false) ?? await _Database.VaultSecrets.ReadByNameAsync(run.TenantId, wanted, token).ConfigureAwait(false);
            // Whether a secret exists that the employee holds no grant of is not said.
            if (found == null || !held.Any(g => g.SecretId == found.Id)) return Refuse(EmployeeWriteStatusEnum.Forbidden, NotGranted(wanted, run, held));

            SecretDeliveryPlan plan = await _Planner.PlanSecretAsync(run, found.Id, token).ConfigureAwait(false);
            SecretDelivery? delivery = plan.Deliveries.FirstOrDefault();
            if (delivery == null)
            {
                foreach (SecretWithheld withheld in plan.Withheld) SecretDeliveryTelemetry.RecordWithheld(withheld.Reason, run.Kind);
                List<string> why = plan.Withheld.Select(w => Explain(w, run.Kind)).Distinct(StringComparer.Ordinal).ToList();
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "The secret " + found.Name + " is not available here. " + (why.Count > 0 ? String.Join(" ", why) : NotGranted(found.Name, run, held)));
            }

            if (!delivery.FromAdmiral) return await PointAsync(run, delivery, token).ConfigureAwait(false);
            SecretResolution resolution = await _Delivery.FetchAsync(plan, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null)
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "The value of " + found.Name + " could not be read. " + DeliveredSecrets.Redact(resolution.Message ?? "Its source did not answer.") + " An admin can test the secret in the vault.");
            _Logging.Info(_Header + "employee " + caller.EmployeeId + " fetched secret " + found.Id + " in " + run.Kind + " " + run.RunId + (String.IsNullOrWhiteSpace(reason) ? "" : ": " + Clip(reason)));
            return AuthorityResult<FetchedSecret>.Success(new FetchedSecret
            {
                SecretId = found.Id, Name = found.Name, Value = resolution.Value,
                Message = "Use the value for this request only. Do not write it into a reply, a file, a commit or a memory. Armada replaces it with [REDACTED] wherever it is stored or shown."
            });
        }

        #endregion

        #region Private-Methods

        // The run behind the token, or null when nobody knows where its process is.
        private async Task<SecretRun?> ReadRunAsync(AuthContext caller, CancellationToken token)
        {
            string? harborId;
            if (!String.IsNullOrEmpty(caller.MissionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(caller.TenantId!, caller.MissionId, token).ConfigureAwait(false);
                if (mission == null || mission.EmployeeId != caller.EmployeeId) return null;
                if (!_Hosts.TryRead(mission.Id, out harborId)) harborId = mission.AssignedHarborId;
                SecretRun run = await SecretRunReader.ReadAsync(_Database, _Release, mission, harborId, token).ConfigureAwait(false);
                run.OnDemand = true;
                run.LineageId = caller.LineageId;
                return run;
            }

            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TenantId!, caller.TurnId, token).ConfigureAwait(false);
            if (turn == null || turn.EmployeeId != caller.EmployeeId || !_Hosts.TryRead(turn.Id, out harborId)) return null;
            return await SecretTurnReader.ReadAsync(_Database, turn, harborId, token).ConfigureAwait(false);
        }

        // Only a Harbor has the value, and it gave it to the process when that started.
        private async Task<AuthorityResult<FetchedSecret>> PointAsync(SecretRun run, SecretDelivery delivery, CancellationToken token)
        {
            EnumerationResult<SecretUse> uses = await _Database.SecretUses.EnumerateAsync(new SecretUseQuery { TenantId = run.TenantId, RunId = run.RunId, GrantId = delivery.GrantId }, token).ConfigureAwait(false);
            SecretUse? use = uses.Objects.FirstOrDefault(u => u.EndedUtc == null && u.HarborId == run.HarborId && u.ToolServerId == null && u.VariableName != null);
            if (use == null)
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "The value of " + delivery.SecretName + " lives on this Harbor only and is handed over when a run starts, but this run did not receive it. "
                    + (run.Kind == SecretRunKindEnum.Turn ? "Ask the person to write again: the next turn receives it. " : "Report it in your result. ") + "If it stays away, an admin can check the secret and the Harbor in the vault.");
            string variable = use.VariableName!;
            return AuthorityResult<FetchedSecret>.Success(new FetchedSecret
            {
                SecretId = use.SecretId, Name = delivery.SecretName, VariableName = variable,
                Message = (delivery.Mode == SecretDeliveryModeEnum.File ? "The environment variable " + variable + " of this run holds the path of a file with the value." : "The environment variable " + variable + " of this run holds the value.")
                    + " The Harbor put it there and does not send it to Armada. Use it from a command, and do not print it."
            });
        }

        private static string Explain(SecretWithheld withheld, SecretRunKindEnum kind)
        {
            switch (withheld.Reason)
            {
                case SecretWithheldEnum.GrantEnded: return withheld.Message + " An admin can grant the secret again in the vault.";
                case SecretWithheldEnum.SecretExpired: return withheld.Message + " An admin can renew it in the vault.";
                // The planner already says what to change for a conversation.
                case SecretWithheldEnum.WrongVessel: return kind == SecretRunKindEnum.Turn ? withheld.Message : withheld.Message + " An admin can grant it for this vessel in the vault.";
                case SecretWithheldEnum.WrongDuty: return withheld.Message + " An admin can widen the grant in the vault.";
                case SecretWithheldEnum.WrongHost: return withheld.Message + " Run this work on the right host, or let an admin name this Harbor in the grant.";
                case SecretWithheldEnum.ShadowRun: return withheld.Message + " Do this work in a normal mission.";
                case SecretWithheldEnum.EmployeeInactive: return withheld.Message + " An admin can make the employee active again.";
                case SecretWithheldEnum.RemoteEmployee: return withheld.Message + " Give this work to an employee that runs in Armada.";
                case SecretWithheldEnum.Brokered: return withheld.Message + " An admin can grant it as a variable or a file in the vault.";
                default: return withheld.Message;
            }
        }

        private static string NotGranted(string wanted, SecretRun run, List<SecretGrant> held)
        {
            string names = String.Join(", ", held.Where(g => g.RevokedUtc == null).Select(g => g.SecretName).Where(n => !String.IsNullOrEmpty(n)).Distinct(StringComparer.OrdinalIgnoreCase).Take(20));
            return "You hold no grant of a secret named " + Clip(wanted) + ". An admin grants it to you in the vault"
                + (run.Kind == SecretRunKindEnum.Turn ? ", for every vessel (*) so that it covers conversations." : ", for the vessel of this mission.")
                + (names.Length > 0 ? " You hold grants of: " + names + "." : "");
        }

        private static string Clip(string text)
        {
            string line = SecretRedactor.Redact(text.ReplaceLineEndings(" ").Trim()) ?? "";
            return line.Length <= 200 ? line : line.Substring(0, 200);
        }

        private static AuthorityResult<FetchedSecret> Refuse(EmployeeWriteStatusEnum status, string message)
        {
            return AuthorityResult<FetchedSecret>.Fail(status, message);
        }

        #endregion
    }
}
