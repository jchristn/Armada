namespace Armada.Core.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Run tokens: the credential Armada hands to the process of one turn or mission. The value is random and only its
    /// hash is stored. Every call reads the row and the run behind it, so a token stops working the moment its run ends.
    /// </summary>
    public sealed class RunTokenService
    {
        #region Public-Members

        /// <summary>
        /// What every run token value starts with, so a request that carries one is known to be a run's whatever else it carries.
        /// </summary>
        public const string ValuePrefix = "armada_rt_";

        #endregion

        #region Private-Members

        private static readonly TimeSpan _MinimumLifetime = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan _MaximumLifetime = TimeSpan.FromDays(7);
        private readonly string _Header = "[RunTokenService] ";
        private readonly DatabaseDriver _Database;
        private readonly IFreezeGate _Freezes;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="freezes">Freeze gate, or null when nothing can be frozen.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public RunTokenService(DatabaseDriver database, LoggingModule logging, IFreezeGate? freezes = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Freezes = freezes ?? new OpenFreezeGate();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a presented value is a run token, good or not.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>True when it has the form of one.</returns>
        public static bool IsRunToken(string? value)
        {
            return value != null && value.StartsWith(ValuePrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Mint the token of a mission for the captain launched on it. Tokens of earlier launches of the mission are revoked.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="captain">Captain being launched.</param>
        /// <param name="lifetime">How long the token may live at most.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The token, or null when the mission belongs to no tenant or person.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission or captain is null.</exception>
        public async Task<MintedRunToken?> MintForMissionAsync(Mission mission, Captain captain, TimeSpan lifetime, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(mission.TenantId) || String.IsNullOrEmpty(mission.UserId)) return null;
            Employee? employee = await new StageEmployeeResolver(_Database).ReadForMissionAsync(mission, token).ConfigureAwait(false);
            await _Database.RunTokens.RevokeForMissionAsync(mission.Id, null, "the mission was launched again", token).ConfigureAwait(false);
            return await MintAsync(new RunToken
            {
                TenantId = mission.TenantId!,
                UserId = mission.UserId!,
                EmployeeId = employee?.Id,
                Scope = RunTokenScopeEnum.Mission,
                MissionId = mission.Id,
                CaptainId = captain.Id,
                // A freeze of the mission's lineage reaches its run through this: the gate refuses its acts, and a freeze that
                // cancels ends the token.
                LineageId = mission.LineageId
            }, lifetime, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Mint the token of a running turn and record it on the turn.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="lifetime">How long the token may live at most.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The token.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<MintedRunToken> MintForTurnAsync(Turn turn, TimeSpan lifetime, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            MintedRunToken minted = await MintAsync(new RunToken
            {
                TenantId = turn.TenantId,
                UserId = turn.UserId,
                EmployeeId = turn.EmployeeId,
                Scope = RunTokenScopeEnum.Turn,
                TurnId = turn.Id,
                CaptainId = turn.CaptainId,
                LineageId = turn.LineageId
            }, lifetime, token).ConfigureAwait(false);
            await _Database.Turns.SetRunTokenAsync(turn.Id, minted.Token.Id, token).ConfigureAwait(false);
            turn.RunTokenId = minted.Token.Id;
            return minted;
        }

        /// <summary>
        /// Find who is calling with a run token. The token is refused when it is unknown, expired or revoked, when its
        /// turn is not running or its mission is no longer with the captain it was minted for, when its person or tenant
        /// may no longer sign in, and when a freeze cancels running work.
        /// </summary>
        /// <param name="value">Presented value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The caller, or the refusal.</returns>
        public async Task<RunTokenResolution> ResolveAsync(string value, CancellationToken token = default)
        {
            RunToken? row = IsRunToken(value) ? await _Database.RunTokens.ReadByHashAsync(Hash(value), token).ConfigureAwait(false) : null;
            if (row == null) return RunTokenResolution.Refuse(null, "Invalid or expired credential");
            if (row.RevokedUtc.HasValue)
                return RunTokenResolution.Refuse(RunTokenResolution.RunEndedCode, "The run this token belongs to is over: " + (row.RevokedReason ?? "it was revoked") + ".");
            if (row.ExpiresUtc <= DateTime.UtcNow)
                return RunTokenResolution.Refuse(RunTokenResolution.RunEndedCode, "The run this token belongs to is over: the token expired.");

            UserMaster? user = await _Database.Users.ReadByIdAsync(row.UserId, token).ConfigureAwait(false);
            if (user == null || !user.Active) return RunTokenResolution.Refuse(null, "Invalid or expired credential");
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(row.TenantId, token).ConfigureAwait(false);
            if (tenant == null || !tenant.AllowsAccess) return RunTokenResolution.Refuse(null, "Invalid or expired credential");

            AuthContext? caller = row.Scope == RunTokenScopeEnum.Turn
                ? await ForTurnAsync(row, user, token).ConfigureAwait(false)
                : await ForMissionAsync(row, user, token).ConfigureAwait(false);
            if (caller == null) return RunTokenResolution.Refuse(RunTokenResolution.RunEndedCode, "The run this token belongs to is over.");

            FreezeHold? hold = await _Freezes.FindHoldAsync(row.TenantId, row.EmployeeId, row.LineageId, token).ConfigureAwait(false);
            if (hold != null && hold.CancelsRunningWork)
            {
                await _Database.RunTokens.RevokeAsync(row.Id, "a freeze stopped the run", token).ConfigureAwait(false);
                _Logging.Info(_Header + "revoked run token " + row.Id + ": freeze " + hold.FreezeId + " cancels running work");
                return RunTokenResolution.Refuse(RunTokenResolution.FrozenCode, "A freeze stopped this run" + (String.IsNullOrWhiteSpace(hold.Reason) ? "." : ": " + hold.Reason));
            }

            return RunTokenResolution.For(caller);
        }

        /// <summary>
        /// Revoke the tokens of a mission, for instance when its process exited.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="captainId">Only the tokens minted for this captain, or null for all.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of tokens revoked.</returns>
        public Task<int> RevokeForMissionAsync(string missionId, string? captainId, string reason, CancellationToken token = default)
        {
            return _Database.RunTokens.RevokeForMissionAsync(missionId, captainId, reason, token);
        }

        #endregion

        #region Private-Methods

        private static string Hash(string value)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        }

        private async Task<MintedRunToken> MintAsync(RunToken row, TimeSpan lifetime, CancellationToken token)
        {
            if (lifetime < _MinimumLifetime) lifetime = _MinimumLifetime;
            if (lifetime > _MaximumLifetime) lifetime = _MaximumLifetime;
            string value = ValuePrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            row.TokenHash = Hash(value);
            row.ExpiresUtc = DateTime.UtcNow.Add(lifetime);
            return new MintedRunToken(await _Database.RunTokens.CreateAsync(row, token).ConfigureAwait(false), value);
        }

        // A conversation turn acts for the conversation's owner with the owner's permissions; every change it asks for still becomes a
        // proposal, because the call carries the conversation.
        private async Task<AuthContext?> ForTurnAsync(RunToken row, UserMaster user, CancellationToken token)
        {
            Turn? turn = String.IsNullOrEmpty(row.TurnId) ? null : await _Database.Turns.ReadAsync(row.TenantId, row.TurnId!, token).ConfigureAwait(false);
            if (turn == null || turn.State != TurnStateEnum.Running) return null;
            AuthContext caller = Caller(row, user);
            caller.IsAdmin = user.IsAdmin;
            caller.IsTenantAdmin = user.IsAdmin || user.IsTenantAdmin;
            caller.TurnId = turn.Id;
            caller.ConversationId = turn.ConversationId;
            return caller;
        }

        // A mission acts as its employee. The person it works for lends it no role.
        private async Task<AuthContext?> ForMissionAsync(RunToken row, UserMaster user, CancellationToken token)
        {
            Mission? mission = String.IsNullOrEmpty(row.MissionId) ? null : await _Database.Missions.ReadAsync(row.TenantId, row.MissionId!, token).ConfigureAwait(false);
            if (mission == null) return null;
            if (mission.Status != MissionStatusEnum.Assigned && mission.Status != MissionStatusEnum.InProgress) return null;
            if (!String.Equals(mission.CaptainId, row.CaptainId, StringComparison.Ordinal)) return null;
            if (!String.Equals(mission.UserId, row.UserId, StringComparison.Ordinal)) return null;
            AuthContext caller = Caller(row, user);
            caller.MissionId = mission.Id;
            caller.MissionCaptainId = mission.CaptainId;
            return caller;
        }

        private static AuthContext Caller(RunToken row, UserMaster user)
        {
            AuthContext caller = AuthContext.Authenticated(row.TenantId, row.UserId, false, false, "Run", null, user.Email);
            caller.EmployeeId = row.EmployeeId;
            caller.RunTokenId = row.Id;
            caller.LineageId = row.LineageId;
            return caller;
        }

        #endregion
    }
}
