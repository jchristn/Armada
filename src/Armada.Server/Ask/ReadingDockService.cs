namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Reading docks of conversations on a vessel (AG-3.13). A turn of such a conversation runs in a checkout of the vessel,
    /// made at its first turn on the Admiral or on the Harbor the placement chooses, and kept for the next turns. Nothing
    /// lands from it. The dock is reclaimed when the conversation is archived or deleted, and by <see cref="SweepAsync"/>
    /// once the conversation is idle past <see cref="ConversationSettings.ReadingDockIdleMinutes"/>.
    /// </summary>
    /// <remarks>Thread safety: one lock serializes making and reclaiming docks.</remarks>
    public sealed class ReadingDockService : IReadingDockReleaser
    {
        #region Public-Members

        /// <summary>
        /// Most docks reclaimed by one sweep.
        /// </summary>
        public const int MaxSweep = 200;

        /// <summary>
        /// Chooses where a dock is made: the Admiral, a Harbor, or nowhere yet. Null makes every dock on the Admiral.
        /// </summary>
        public Func<DockPlacementRequest, Task<DockPlacement>>? PlaceDockAsync { get; set; } = null;

        /// <summary>
        /// Returns the id of the turn running in a conversation, or null; a sweep leaves the dock of a running turn alone.
        /// </summary>
        public Func<string, string?>? ActiveTurn { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[ReadingDockService] ";
        private readonly DatabaseDriver _Database;
        private readonly IDockService _Docks;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly PlaybookService _Playbooks;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="docks">Dock service.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReadingDockService(DatabaseDriver database, IDockService docks, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Playbooks = new PlaybookService(database, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The reading dock a turn of the conversation runs in, made now when the conversation has none, and the prompt
        /// section that goes with it. A dock that cannot be made leaves the turn without one; the section says so.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">Captain of the turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn's dock, or null when the conversation is not on a vessel or the vessel is gone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<ReadingDockTurn?> PrepareAsync(Conversation conversation, Captain captain, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(captain);
            if (String.IsNullOrEmpty(conversation.VesselId)) return null;
            Vessel? vessel = await _Database.Vessels.ReadAsync(conversation.VesselId!, token).ConfigureAwait(false);
            if (vessel == null) return null;

            Dock? dock = null;
            string? unavailable = null;
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                dock = await ReadUsableAsync(conversation.DockId, token).ConfigureAwait(false);
                if (dock == null)
                {
                    try
                    {
                        dock = await MakeAsync(conversation, captain, vessel, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        unavailable = ex.Message;
                        _Logging.Warn(_Header + "no reading dock for conversation " + conversation.Id + " on vessel " + vessel.Id + ": " + ex.Message);
                    }

                    if (!String.Equals(conversation.DockId, dock?.Id, StringComparison.Ordinal))
                    {
                        conversation.DockId = dock?.Id;
                        await _Database.Conversations.UpdateAsync(conversation, token).ConfigureAwait(false);
                    }
                }
            }
            finally
            {
                _Lock.Release();
            }

            List<ReadingDockPlaybook> playbooks = await ResolvePlaybooksAsync(conversation, token).ConfigureAwait(false);
            ReadingDockTurn turn = new ReadingDockTurn();
            turn.DockId = dock?.Id;
            turn.WorkingDirectory = dock?.WorktreePath;
            turn.HarborId = dock?.HarborId;
            turn.PromptSection = ReadingDockPrompt.Render(vessel, dock, unavailable, playbooks);
            return turn;
        }

        /// <inheritdoc />
        public async Task<bool> ReleaseAsync(Conversation conversation, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            if (String.IsNullOrEmpty(conversation.DockId)) return false;
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                string dockId = conversation.DockId!;
                bool reclaimed = false;
                try
                {
                    reclaimed = await _Docks.ReclaimAsync(dockId, conversation.TenantId, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not reclaim reading dock " + dockId + " of conversation " + conversation.Id + ": " + ex.Message);
                    return false;
                }

                conversation.DockId = null;
                Conversation? stored = await _Database.Conversations.ReadByIdAsync(conversation.Id, token).ConfigureAwait(false);
                if (stored != null && String.Equals(stored.DockId, dockId, StringComparison.Ordinal))
                {
                    stored.DockId = null;
                    await _Database.Conversations.UpdateAsync(stored, token).ConfigureAwait(false);
                }

                _Logging.Info(_Header + "reclaimed reading dock " + dockId + " of conversation " + conversation.Id + " (" + reason + ")");
                return reclaimed;
            }
            finally
            {
                _Lock.Release();
            }
        }

        /// <summary>
        /// Reclaim the docks of conversations that are archived or idle past the setting, except while a turn runs.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many docks were reclaimed.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-_Settings.Conversations.ReadingDockIdleMinutes);
            List<Conversation> idle = await _Database.Conversations.EnumerateIdleDocksAsync(cutoff, MaxSweep, token).ConfigureAwait(false);
            int reclaimed = 0;
            foreach (Conversation conversation in idle)
            {
                if (ActiveTurn?.Invoke(conversation.Id) != null) continue;
                if (await ReleaseAsync(conversation, conversation.Archived ? "archived" : "idle", token).ConfigureAwait(false)) reclaimed++;
            }

            return reclaimed;
        }

        #endregion

        #region Private-Methods

        private async Task<Dock?> ReadUsableAsync(string? dockId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dockId)) return null;
            Dock? dock = await _Database.Docks.ReadAsync(dockId!, token).ConfigureAwait(false);
            if (dock == null || !dock.Active || String.IsNullOrEmpty(dock.WorktreePath)) return null;
            // A dock on the Admiral whose folder went away is made again; a Harbor's folder cannot be checked from here.
            if (dock.HarborId == null && !Directory.Exists(dock.WorktreePath)) return null;
            return dock;
        }

        private async Task<Dock?> MakeAsync(Conversation conversation, Captain captain, Vessel vessel, CancellationToken token)
        {
            string branchName = Constants.BranchPrefix + "reading/" + conversation.Id;
            DockPlacement placement = PlaceDockAsync != null
                ? await PlaceDockAsync(new DockPlacementRequest(captain, vessel)
                {
                    Purpose = "reading dock of conversation " + conversation.Id,
                    TenantId = conversation.TenantId,
                    UserId = conversation.UserId,
                    BranchName = branchName,
                    RequestedHarborId = conversation.HarborId
                }).ConfigureAwait(false)
                : DockPlacement.OnAdmiral("no dock placement is configured");
            if (placement.Wait) throw new InvalidOperationException("the vessel cannot be checked out now: " + placement.Reason);
            Dock? dock = placement.HarborId != null
                ? await _Docks.ProvisionOnHarborAsync(vessel, captain, branchName, conversation.Id, placement.HarborId, token).ConfigureAwait(false)
                : await _Docks.ProvisionAsync(vessel, captain, branchName, conversation.Id, token).ConfigureAwait(false);
            if (dock == null) throw new InvalidOperationException("the checkout of " + vessel.Name + " failed");
            _Logging.Info(_Header + "reading dock " + dock.Id + " for conversation " + conversation.Id + " on " + (dock.HarborId ?? "the Admiral"));
            return dock;
        }

        private async Task<List<ReadingDockPlaybook>> ResolvePlaybooksAsync(Conversation conversation, CancellationToken token)
        {
            List<ReadingDockPlaybook> resolved = new List<ReadingDockPlaybook>();
            if (String.IsNullOrEmpty(conversation.TenantId) || conversation.SelectedPlaybooks.Count == 0) return resolved;
            try
            {
                List<Playbook> playbooks = await _Playbooks.ResolveSelectionsAsync(conversation.TenantId!, conversation.SelectedPlaybooks, token).ConfigureAwait(false);
                for (int i = 0; i < playbooks.Count && i < conversation.SelectedPlaybooks.Count; i++)
                    resolved.Add(new ReadingDockPlaybook(playbooks[i], conversation.SelectedPlaybooks[i]));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "playbooks of conversation " + conversation.Id + " could not be read: " + ex.Message);
            }

            return resolved;
        }

        #endregion
    }
}
