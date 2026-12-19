namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The branch that a dispatched mission starts from when it continues finished work that has not landed. Landing the mission
    /// lands that work too, so work whose landing waits for an answer, or that failed, is refused.
    /// </summary>
    internal sealed class UnlandedStart
    {
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal UnlandedStart(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Check the mission that a description starts from and give its branch. The caller may dispatch to the vessel already, so
        /// it may start from any work of that vessel that it can read.
        /// </summary>
        /// <param name="caller">Caller, or null when Armada itself dispatches.</param>
        /// <param name="vessel">Vessel of the voyage.</param>
        /// <param name="described">The mission to dispatch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branch, or null when the description names no mission.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessel or described is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the mission cannot start there; the message says what to do instead.</exception>
        internal async Task<string?> ResolveBranchAsync(AuthContext? caller, Vessel vessel, MissionDescription described, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(described);
            if (String.IsNullOrWhiteSpace(described.StartFromMissionId)) return null;
            string id = described.StartFromMissionId.Trim();
            if (!String.IsNullOrWhiteSpace(described.ParentKey)) throw Refusal(described, "it has a parentKey, so it starts from its parent. Leave startFromMissionId out, or give it to the parent.");
            if (described.WorkspaceKind != WorkspaceKindEnum.Dock) throw Refusal(described, "it runs without a checkout of the repository.");

            Mission? from = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (from == null || !String.Equals(from.VesselId, vessel.Id, StringComparison.Ordinal)) throw Refusal(described, "vessel " + vessel.Name + " has no such mission that you can see.");
            string named = "\"" + from.Title + "\"";
            bool holds = await UnlandedBranch.HoldsAsync(_Database, _Settings, vessel, from, token).ConfigureAwait(false);
            if (from.Status == MissionStatusEnum.Complete && !holds) throw Refusal(described, named + " is complete, so there is nothing unlanded to start from. Leave startFromMissionId out.");
            if (from.Status != MissionStatusEnum.WorkProduced && from.Status != MissionStatusEnum.Complete) throw Refusal(described, named + " is " + from.Status + ". Only finished work can be started from; restart it or wait for it.");
            if (String.IsNullOrWhiteSpace(from.BranchName) || MissionModeContract.IsReadOnly(from.Mode)) throw Refusal(described, named + " changed nothing. Name the mission whose work it read.");
            if (EffectiveLanding.IsHeld(from)) throw Refusal(described, "the landing of " + named + " waits for an answer. Have that decided first.");
            if (!holds) throw Refusal(described, named + " lands by itself. Wait until it has landed, and leave startFromMissionId out.");
            return from.BranchName;
        }

        private static ArgumentException Refusal(MissionDescription described, string reason)
        {
            return new ArgumentException("Mission \"" + described.Title + "\" cannot start from mission " + described.StartFromMissionId!.Trim() + ": " + reason, "missions");
        }

        private async Task<Mission?> ReadAsync(AuthContext? caller, string id, CancellationToken token)
        {
            if (caller == null || caller.IsAdmin) return await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
            if (caller.IsTenantAdmin) return await _Database.Missions.ReadAsync(caller.TenantId!, id, token).ConfigureAwait(false);
            return await _Database.Missions.ReadAsync(caller.TenantId!, caller.UserId!, id, token).ConfigureAwait(false);
        }
    }
}
