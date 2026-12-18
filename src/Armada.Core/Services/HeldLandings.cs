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
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Landings held because the employee that asked for the work has no authority to land it. The work stops where the landing
    /// mode None would leave it, its approvers are asked, and it lands once one of them releases it. Thread safe.
    /// </summary>
    public sealed class HeldLandings
    {
        #region Public-Members

        /// <summary>
        /// Event written when someone allows a held landing.
        /// </summary>
        public const string ReleasedEvent = "mission.landing_released";

        /// <summary>
        /// Puts the landing before its approvers.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public ILandingProposals Proposals
        {
            get => _Proposals;
            set => _Proposals = value ?? throw new ArgumentNullException(nameof(Proposals));
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[HeldLandings] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;
        private readonly AuthorityService _Authority;
        private ILandingProposals _Proposals;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public HeldLandings(DatabaseDriver database, LoggingModule logging, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Authority = new AuthorityService(database) { Settings = settings };
            _Proposals = new LandingProposalEvents(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Stop a landing that is held, and ask its approvers once for each run.
        /// </summary>
        /// <param name="mission">Stored mission whose work is ready to land.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the landing must not go ahead.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the mission is null.</exception>
        public async Task<bool> HoldAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (!EffectiveLanding.IsHeld(mission)) return false;
            if (mission.LandingProposedUtc.HasValue && (!mission.StartedUtc.HasValue || mission.LandingProposedUtc.Value >= mission.StartedUtc.Value)) return true;

            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            LandingModeEnum mode = EffectiveLanding.Configured(voyage, vessel, _Settings);
            if (mode == LandingModeEnum.None) return true;
            try
            {
                await _Proposals.ProposeAsync(await BuildAsync(mission, voyage, vessel, mode, token).ConfigureAwait(false), token).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;
                await _Database.DispatchTerms.MarkLandingProposedAsync(mission.Id, now, token).ConfigureAwait(false);
                mission.LandingProposedUtc = now;
                _Logging.Info(_Header + "the landing of mission " + mission.Id + " waits for its approvers");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The work is safe on its branch, and the health check asks again.
                _Logging.Warn(_Header + "could not propose the landing of mission " + mission.Id + ": " + ex.Message);
            }

            return true;
        }

        /// <summary>
        /// Allow a held landing. The caller was authorized to land before. Landing the work is the next step, and it does not
        /// happen here.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="by">Who allows it.</param>
        /// <param name="mission">Stored mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a hold was released.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<bool> ReleaseAsync(DatabaseDriver database, AuthContext by, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(by);
            ArgumentNullException.ThrowIfNull(mission);
            if (!EffectiveLanding.IsHeld(mission)) return false;
            DateTime now = DateTime.UtcNow;
            string? releasedBy = DispatchTermsService.ActsAlone(by) ? await EmployeeOfAsync(database, by, token).ConfigureAwait(false) : by.UserId;
            if (!await database.DispatchTerms.ReleaseLandingAsync(mission.Id, releasedBy, now, token).ConfigureAwait(false)) return false;
            mission.LandingReleasedUtc = now;
            mission.LandingReleasedBy = releasedBy;
            await database.Events.CreateAsync(new ArmadaEvent(ReleasedEvent, "The landing of mission \"" + mission.Title + "\" was allowed by " + (releasedBy ?? "an administrator"))
            {
                TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id, MissionId = mission.Id, VoyageId = mission.VoyageId, VesselId = mission.VesselId
            }, token).ConfigureAwait(false);
            return true;
        }

        #endregion

        #region Private-Methods

        private async Task<LandingProposal> BuildAsync(Mission mission, Voyage? voyage, Vessel? vessel, LandingModeEnum mode, CancellationToken token)
        {
            AuthorityDemand missing = DispatchTermsService.LandingDemands(mode, voyage?.AutoMergePullRequests ?? _Settings.AutoMergePullRequests, vessel).Last();
            List<DiffStatEntry> files = DiffStatReader.Read(mission.DiffSnapshot);
            return new LandingProposal
            {
                MissionId = mission.Id,
                Title = mission.Title,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                VoyageId = mission.VoyageId,
                VesselId = mission.VesselId,
                LineageId = mission.LineageId,
                RequestedByEmployeeId = mission.RequestedByEmployeeId,
                LandingMode = mode,
                MissingKind = missing.Kind,
                BranchName = mission.BranchName,
                TargetBranch = vessel?.DefaultBranch,
                CommitHash = mission.CommitHash,
                RunStartedUtc = mission.StartedUtc,
                Approvers = await _Authority.LandingApproversAsync(String.IsNullOrEmpty(mission.TenantId) ? Constants.DefaultTenantId : mission.TenantId, mission.RequestedByEmployeeId, mission.Id, missing, token).ConfigureAwait(false),
                FilesChanged = files.Count,
                LinesAdded = files.Sum(f => f.Added),
                LinesRemoved = files.Sum(f => f.Removed),
                Diff = mission.DiffSnapshot
            };
        }

        private static async Task<string?> EmployeeOfAsync(DatabaseDriver database, AuthContext by, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(by.EmployeeId) || String.IsNullOrEmpty(by.MissionId)) return by.EmployeeId;
            return (await database.Missions.ReadAsync(by.MissionId, token).ConfigureAwait(false))?.EmployeeId;
        }

        #endregion
    }
}
