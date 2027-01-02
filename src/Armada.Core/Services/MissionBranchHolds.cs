namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// Which worktree has the branch a mission needs. The dock rows answer first. When git refuses a branch that no row shows as
    /// held, git's own worktree list names the holder; a dock that was recorded as released although its worktree stayed is then
    /// released, and only when it is clean, has no process and all its commits are on the branch. A registration whose folder is
    /// gone holds nothing: it is pruned wherever it is met. Thread safe.
    /// </summary>
    internal sealed class MissionBranchHolds
    {
        #region Internal-Members

        /// <summary>How long a holder that only git's refusal names is waited for before the branch is tried again.</summary>
        internal TimeSpan RefusalRecheck { get; set; } = TimeSpan.FromMinutes(1);

        #endregion

        #region Private-Members

        private const int _MaxRemembered = 10000;
        private const string _Header = "[MissionBranchHolds] ";
        private static readonly TimeSpan _HostTimeout = TimeSpan.FromSeconds(20);
        private static readonly MissionStatusEnum[] _RunningStatuses = new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Verifying };

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly ConcurrentDictionary<string, RememberedBranchHold> _Remembered = new ConcurrentDictionary<string, RememberedBranchHold>(StringComparer.Ordinal);

        // Docks whose folder could not be removed but whose branch git no longer has checked out there, by the attempt that showed it.
        private readonly ConcurrentDictionary<string, int> _BranchFreedAtAttempt = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        internal MissionBranchHolds(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// What holds the branch of a pending mission, before a host is chosen for it: the branch ties it to the host of its newest
        /// dock. A dock of finished work that the mission may release itself does not count. Only a dispatch asks the host.
        /// </summary>
        internal async Task<BranchHolder?> FindAsync(Mission mission, Vessel vessel, bool dispatching, CancellationToken token)
        {
            string? branch = mission.BranchName;
            if (mission.Status != MissionStatusEnum.Pending || mission.WorkspaceKind != WorkspaceKindEnum.Dock || String.IsNullOrEmpty(branch)) return null;
            List<Dock> docks = (await _Context.Database.Docks.EnumerateByVesselAsync(vessel.Id, token).ConfigureAwait(false))
                .Where(d => String.Equals(d.BranchName, branch, StringComparison.Ordinal)).OrderBy(d => d.CreatedUtc).ToList();
            if (docks.Count > 0)
            {
                string? harborId = HostOf(docks[docks.Count - 1]);
                List<Dock> active = docks.Where(d => d.Active && d.Id != mission.DockId && HostOf(d) == harborId).ToList();
                HashSet<string>? releasable = null;
                foreach (Dock dock in active)
                {
                    if (await IsBranchFreedAsync(dock, vessel, false, dispatching, token).ConfigureAwait(false)) continue;
                    releasable ??= (await _Context.MissionHierarchyService.FinishedHoldersAsync(mission, token).ConfigureAwait(false)).Select(d => d.Id).ToHashSet(StringComparer.Ordinal);
                    if (!releasable.Contains(dock.Id)) return await DescribeAsync(mission, dock, token).ConfigureAwait(false);
                }
            }

            if (!_Remembered.TryGetValue(mission.Id, out RememberedBranchHold? hold) || hold.Holder.BranchName != branch) return null;
            if (hold.FromRow)
            {
                // Found for the host a dispatch chose. The dispatch chooses again, so only a reader takes it from here.
                if (!dispatching && (await _Context.Database.Docks.ReadAsync(hold.Holder.Dock?.Id ?? "", token).ConfigureAwait(false))?.Active == true) return hold.Holder;
                Forget(mission.Id);
                return null;
            }

            return dispatching ? await ConfirmAsync(mission, vessel, hold, token).ConfigureAwait(false) : hold.Holder;
        }

        /// <summary>
        /// What holds a branch on the host that was chosen for the mission, after the docks it may release are released.
        /// </summary>
        internal async Task<BranchHolder?> FindOnHostAsync(Mission mission, Vessel vessel, string branch, string? harborId, CancellationToken token)
        {
            List<Dock> docks = (await _Context.Database.Docks.EnumerateAsync(token).ConfigureAwait(false)).Where(d => HostOf(d) == harborId).ToList();
            foreach (Dock dock in docks.Where(d => d.Active && String.Equals(d.BranchName, branch, StringComparison.Ordinal)).OrderBy(d => d.CreatedUtc))
            {
                if (!await IsSameRepositoryAsync(dock, vessel, docks, token).ConfigureAwait(false)) continue;
                if (await IsBranchFreedAsync(dock, vessel, dock.Id == mission.DockId, true, token).ConfigureAwait(false)) continue;
                BranchHolder holder = await DescribeAsync(mission, dock, token).ConfigureAwait(false);
                if (dock.Id != mission.DockId || dock.State == DockStateEnum.Reclaiming)
                {
                    // Finished work the mission may release, and did not: say what its worktree still holds.
                    if (dock.State != DockStateEnum.Reclaiming && (await _Context.MissionHierarchyService.FinishedHoldersAsync(mission, token).ConfigureAwait(false)).Any(d => d.Id == dock.Id))
                        holder.KeptBecause = await UnsavedWorkAsync(dock, vessel, token).ConfigureAwait(false);
                    return Remember(mission.Id, new RememberedBranchHold { HarborId = harborId, Holder = holder, FromRow = true });
                }

                // Its own dock, kept when the run before was interrupted: nobody else will ever release it.
                holder.KeptBecause = await ReleaseUnusedAsync(mission, dock, vessel, branch, token).ConfigureAwait(false);
                if ((await _Context.Database.Docks.ReadAsync(dock.Id, token).ConfigureAwait(false))?.Active == true) return Remember(mission.Id, new RememberedBranchHold { HarborId = harborId, Holder = holder, FromRow = true });
            }

            if (!_Remembered.TryGetValue(mission.Id, out RememberedBranchHold? hold) || hold.Holder.BranchName != branch || hold.HarborId != harborId) return null;
            if (hold.FromRow)
            {
                // The rows were just read, and it is not among them any more.
                Forget(mission.Id);
                return null;
            }

            return await ConfirmAsync(mission, vessel, hold, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask git whether another worktree has the branch of a dock that could not be made. Null when none does, so the failure
        /// has another cause. A holder that could be released, or was only a registration without a folder, comes back as Released.
        /// </summary>
        internal async Task<BranchHolder?> FindAfterRefusalAsync(Mission mission, Vessel vessel, string branch, string? harborId, Exception? refusal, CancellationToken token)
        {
            RememberedBranchHold? hold = await InspectAsync(mission, vessel, branch, harborId, GitWorktreeProvisioner.ParseBranchHolder(RefusalText(refusal)), token).ConfigureAwait(false);
            if (hold == null || hold.Holder.Released)
            {
                Forget(mission.Id);
                return hold?.Holder;
            }

            return Remember(mission.Id, hold);
        }

        /// <summary>
        /// Why the worktree of a dock must not be removed: it holds the only copy of something, or nobody can tell. Null when
        /// everything in it is committed, or when it is gone.
        /// </summary>
        internal async Task<string?> UnsavedWorkAsync(Dock dock, Vessel vessel, CancellationToken token)
        {
            DockHost? host = Host(HostOf(dock));
            if (host == null) return "its host is not connected";
            try
            {
                using CancellationTokenSource limited = Limit(token);
                if (await IsGoneAsync(host, dock, vessel, limited.Token).ConfigureAwait(false)) return null;
                GitWorkingTreeStatus status = await host.Git.GetWorkingTreeStatusAsync(dock.WorktreePath!, limited.Token).ConfigureAwait(false);
                return status.IsClean ? null : "it has uncommitted changes. Commit or remove them there";
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _Context.Logging.Warn(_Header + "could not look into the worktree of dock " + dock.Id + ": " + ex.Message);
                return "it could not be inspected";
            }
        }

        /// <summary>The mission got its dock, or waits for something else.</summary>
        internal void Forget(string missionId) => _Remembered.TryRemove(missionId, out RememberedBranchHold? _);

        #endregion

        #region Private-Methods

        private BranchHolder Remember(string missionId, RememberedBranchHold hold)
        {
            if (_Remembered.Count > _MaxRemembered) _Remembered.Clear();
            _Remembered[missionId] = hold;
            return hold.Holder;
        }

        private static string? HostOf(Dock dock) => DockHostResolver.IsHarborDock(dock) ? dock.HarborId : null;

        private static string? RefusalText(Exception? refusal) => refusal is GitCommandException git ? git.StandardError : refusal?.Message;

        private DockHost? Host(string? harborId)
        {
            if (harborId != null) return _Service.DockHosts?.Harbors?.IsConnected(harborId) == true ? _Service.DockHosts.ForHarbor(harborId) : null;
            if (_Service.DockHosts != null) return _Service.DockHosts.Local;
            return _Context.Git == null ? null : new DockHost(null, _Context.Git, _Context.LocalCommands, _Context.LocalFiles);
        }

        // A hold that the rows do not show is looked at again on every dispatch, because nothing reports that a person switched a
        // checkout to another branch or committed what a worktree was kept for.
        private async Task<BranchHolder?> ConfirmAsync(Mission mission, Vessel vessel, RememberedBranchHold hold, CancellationToken token)
        {
            if (hold.FromRefusalOnly)
            {
                if (DateTime.UtcNow - hold.ConfirmedUtc < RefusalRecheck) return hold.Holder;
                Forget(mission.Id);
                return null;
            }

            // A Harbor that is away says nothing about its worktrees. Placement waits for it.
            if (Host(hold.HarborId) == null) return hold.Holder;
            RememberedBranchHold? now = await InspectAsync(mission, vessel, hold.Holder.BranchName, hold.HarborId, null, token).ConfigureAwait(false);
            if (now == null || now.Holder.Released)
            {
                Forget(mission.Id);
                return null;
            }

            if (now.Holder.RelativePath != null && now.Path == hold.Path)
            {
                now.Holder.SinceUtc = hold.Holder.SinceUtc;
                // The Harbor's own words know its docks folder, which a list of paths does not.
                now.Holder.RelativePath = hold.Holder.RelativePath;
            }

            return Remember(mission.Id, now);
        }

        private async Task<RememberedBranchHold?> InspectAsync(Mission mission, Vessel vessel, string branch, string? harborId, string? named, CancellationToken token)
        {
            string? path = null;
            string? docksRoot = null;
            bool pruned = false;
            List<Dock> docks = (await _Context.Database.Docks.EnumerateAsync(token).ConfigureAwait(false)).Where(d => HostOf(d) == harborId).ToList();
            DockHost? host = Host(harborId);
            if (host != null)
            {
                try
                {
                    using CancellationTokenSource limited = Limit(token);
                    string? repository = await RepositoryPathAsync(vessel, harborId, docks, limited.Token).ConfigureAwait(false);
                    IReadOnlyList<GitWorktreeEntry>? entries = await EntriesAsync(host, repository, limited.Token, () => pruned = true).ConfigureAwait(false);
                    path = entries?.FirstOrDefault(e => !e.IsBare && e.BranchRef == "refs/heads/" + branch)?.Path;
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    _Context.Logging.Warn(_Header + "could not ask git which worktree has branch " + branch + ": " + ex.Message);
                }
            }

            bool listed = path != null;
            // Git refused the branch for a worktree without a folder. That is cleared now, so the request can be repeated.
            if (!listed && named != null && pruned) return new RememberedBranchHold { HarborId = harborId, Holder = new BranchHolder { BranchName = branch, HarborName = HarborName(harborId), Released = true } };
            path ??= named;
            if (path == null) return null;

            docksRoot = harborId == null ? PathCanonicalizer.Canonicalize(_Context.Settings.DocksDirectory) : docks.Select(d => ParentOf(ParentOf(d.WorktreePath))).FirstOrDefault(r => r != null);
            RememberedBranchHold hold = new RememberedBranchHold { HarborId = harborId, Path = path, FromRefusalOnly = !listed };
            Dock? dock = docks.OrderByDescending(d => d.Active).FirstOrDefault(d => IsSameWorktree(d, path));
            if (dock != null)
            {
                hold.Holder = await DescribeAsync(mission, dock, token).ConfigureAwait(false);
                hold.Holder.BranchName = branch;
                if (!dock.Active && listed)
                {
                    hold.Holder.KeptBecause = await ReleaseUnusedAsync(mission, dock, vessel, branch, token).ConfigureAwait(false);
                    hold.Holder.Released = (await _Context.Database.Docks.ReadAsync(dock.Id, token).ConfigureAwait(false))?.Active != true && hold.Holder.KeptBecause == null;
                }
                else if (!dock.Active) hold.Holder.KeptBecause = "a rebase or another git operation is not finished in it";
                return hold;
            }

            hold.Holder = new BranchHolder { BranchName = branch, HarborName = HarborName(harborId), RelativePath = named != null && !IsAbsolute(named) ? named : RelativePath(docksRoot, harborId == null ? PathCanonicalizer.Canonicalize(path) : path) };
            return hold;
        }

        // Releases a worktree nobody uses, and never one that holds the only copy of something. Returns why it is kept, or null.
        private async Task<string?> ReleaseUnusedAsync(Mission mission, Dock dock, Vessel vessel, string branch, CancellationToken token)
        {
            if (!SameTenant(mission, dock)) return "it belongs to another organization";
            string? harborId = HostOf(dock);
            DockHost? host = Host(harborId);
            if (host == null) return "its host is not connected";
            string? user = await RunningInAsync(mission, dock, harborId, token).ConfigureAwait(false);
            if (user != null) return user;
            try
            {
                using CancellationTokenSource limited = Limit(token);
                IReadOnlyList<GitWorktreeEntry>? entries = await EntriesAsync(host, await RepositoryOfAsync(dock, vessel, limited.Token).ConfigureAwait(false), limited.Token).ConfigureAwait(false);
                if (entries == null) return "git does not say what is in it";
                GitWorktreeEntry? entry = entries.FirstOrDefault(e => IsSameWorktree(dock, e.Path));
                if ((entry == null || entry.BranchRef != "refs/heads/" + branch) && !await IsGoneAsync(host, dock, vessel, limited.Token).ConfigureAwait(false))
                    return "it is not on branch " + branch + " any more, and its commits may be nowhere else";
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _Context.Logging.Warn(_Header + "could not look into the worktree of dock " + dock.Id + ": " + ex.Message);
                return "it could not be inspected";
            }

            string? unsaved = await UnsavedWorkAsync(dock, vessel, token).ConfigureAwait(false);
            if (unsaved != null) return unsaved;

            string reason = "mission " + mission.Id + " needs branch " + branch + ", which this unused worktree still had checked out";
            if (!dock.Active)
            {
                // The row said released and was wrong. From here on it is a release like any other, tried again until it is confirmed.
                dock.Active = true;
                dock.State = DockStateEnum.Reclaiming;
                dock.CaptainId = null;
                dock.ReclaimRequestedUtc = DateTime.UtcNow;
                dock.ReclaimReason = reason;
                dock.ReclaimAttempts = 0;
                dock.ReclaimLastError = null;
                await _Context.Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
            }

            await _Context.Docks.ReclaimAsync(dock.Id, token: token, forceReason: reason, caller: "BranchGate").ConfigureAwait(false);
            bool kept = (await _Context.Database.Docks.ReadAsync(dock.Id, token).ConfigureAwait(false))?.Active == true;
            if (!kept) _Context.Logging.Info(_Header + "released dock " + dock.Id + ": " + reason);
            return kept ? "its release is not confirmed yet" : null;
        }

        private async Task<string?> RunningInAsync(Mission mission, Dock dock, string? harborId, CancellationToken token)
        {
            foreach (MissionSummary summary in await UsersOfAsync(dock, token).ConfigureAwait(false))
            {
                if (summary.Id == mission.Id) continue;
                if (_RunningStatuses.Contains(summary.Status)) return "mission " + summary.Id + " still runs in it";
                Mission? user = await _Context.Database.Missions.ReadAsync(summary.Id, token).ConfigureAwait(false);
                if (user == null) continue;
                bool alive = harborId != null
                    ? !String.IsNullOrEmpty(user.LaunchJobId) && _Service.DockHosts?.Harbors?.IsJobTracked(user.LaunchJobId) == true
                    : user.ProcessId.HasValue && IsAlive(user.ProcessId.Value);
                if (alive) return "the process of mission " + summary.Id + " has not ended";
            }

            return null;
        }

        private static bool IsAlive(int processId)
        {
            try
            {
                using System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(processId);
                return !process.HasExited;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                return false;
            }
        }

        private async Task<List<MissionSummary>> UsersOfAsync(Dock dock, CancellationToken token)
        {
            return (await _Context.Database.Missions.EnumerateSummariesByVesselAsync(dock.VesselId, token).ConfigureAwait(false))
                .Where(m => m.DockId == dock.Id).OrderByDescending(m => m.LastUpdateUtc).ToList();
        }

        private async Task<BranchHolder> DescribeAsync(Mission mission, Dock dock, CancellationToken token)
        {
            BranchHolder holder = new BranchHolder { BranchName = dock.BranchName ?? "", HarborName = HarborName(HostOf(dock)), SinceUtc = dock.CreatedUtc };
            if (!SameTenant(mission, dock)) return holder;
            holder.Dock = dock;
            holder.Mission = (await UsersOfAsync(dock, token).ConfigureAwait(false)).FirstOrDefault();
            return holder;
        }

        private static bool SameTenant(Mission mission, Dock dock)
            => String.IsNullOrEmpty(mission.TenantId) || String.IsNullOrEmpty(dock.TenantId) || mission.TenantId == dock.TenantId;

        private string? HarborName(string? harborId)
            => harborId == null ? null : _Service.DockHosts?.Harbors?.Describe(harborId) ?? harborId;

        private async Task<bool> IsSameRepositoryAsync(Dock dock, Vessel vessel, List<Dock> onHost, CancellationToken token)
        {
            if (dock.VesselId == vessel.Id) return true;
            string? harborId = HostOf(dock);
            if (harborId != null)
            {
                string? own = onHost.Where(d => d.VesselId == vessel.Id).OrderByDescending(d => d.CreatedUtc).FirstOrDefault()?.RepositoryPath;
                return own != null && String.Equals(own, dock.RepositoryPath, StringComparison.Ordinal);
            }

            string? other = (await _Context.Database.Vessels.ReadAsync(dock.VesselId, token).ConfigureAwait(false))?.LocalPath;
            return !String.IsNullOrEmpty(other) && !String.IsNullOrEmpty(vessel.LocalPath) && PathCanonicalizer.AreEquivalent(other, vessel.LocalPath);
        }

        // A dock whose folder could not be deleted stays pending, but it holds nothing once git has the branch out of it. Nor does
        // the mission's own earlier dock whose worktree is gone or on no branch: nobody would ever release that one.
        private async Task<bool> IsBranchFreedAsync(Dock dock, Vessel vessel, bool own, bool ask, CancellationToken token)
        {
            bool tried = dock.State == DockStateEnum.Reclaiming && dock.ReclaimAttempts > 0;
            if (!tried && !own) return false;
            if (tried && _BranchFreedAtAttempt.TryGetValue(dock.Id, out int known) && known <= dock.ReclaimAttempts) return true;
            DockHost? host = ask ? Host(HostOf(dock)) : null;
            if (host == null) return false;
            try
            {
                using CancellationTokenSource limited = Limit(token);
                IReadOnlyList<GitWorktreeEntry>? entries = await EntriesAsync(host, await RepositoryOfAsync(dock, vessel, limited.Token).ConfigureAwait(false), limited.Token).ConfigureAwait(false);
                if (entries == null || entries.Any(e => IsSameWorktree(dock, e.Path) && e.BranchRef == "refs/heads/" + dock.BranchName)) return false;
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _Context.Logging.Debug(_Header + "could not ask git whether dock " + dock.Id + " still has its branch: " + ex.Message);
                return false;
            }

            if (!tried) return true;
            if (_BranchFreedAtAttempt.Count > _MaxRemembered) _BranchFreedAtAttempt.Clear();
            _BranchFreedAtAttempt[dock.Id] = dock.ReclaimAttempts;
            return true;
        }

        // The worktrees that exist. Git refuses a branch also for a registration whose folder is gone, and only a prune ends that,
        // so such a registration is pruned here and never returned. Git itself keeps a locked one.
        private static async Task<IReadOnlyList<GitWorktreeEntry>?> EntriesAsync(DockHost host, string? repository, CancellationToken token, Action? onPruned = null)
        {
            if (String.IsNullOrEmpty(repository) || !host.IsHarbor && !System.IO.Directory.Exists(repository)) return null;
            IReadOnlyList<GitWorktreeEntry>? entries = await host.Git.ListWorktreeEntriesAsync(repository, token).ConfigureAwait(false);
            // Git before 2.31 does not mark them. On this host the folder itself tells.
            if (entries == null || !entries.Any(e => e.IsPrunable || !host.IsHarbor && !e.IsBare && !System.IO.Directory.Exists(e.Path))) return entries;
            await host.Git.PruneWorktreesAsync(repository, token).ConfigureAwait(false);
            IReadOnlyList<GitWorktreeEntry>? left = await host.Git.ListWorktreeEntriesAsync(repository, token).ConfigureAwait(false);
            if (left == null) return null;
            if (left.Count < entries.Count) onPruned?.Invoke();
            return left.Where(e => !e.IsPrunable).ToList();
        }

        private async Task<string?> RepositoryOfAsync(Dock dock, Vessel vessel, CancellationToken token)
            => HostOf(dock) != null ? dock.RepositoryPath : await RepositoryPathAsync(vessel, null, new List<Dock>(), token).ConfigureAwait(false);

        // Git and the file system must both say so: a Harbor answers a question about a folder it could not read with no.
        private async Task<bool> IsGoneAsync(DockHost host, Dock dock, Vessel vessel, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return true;
            if (await host.Files.DirectoryExistsAsync(dock.WorktreePath, token).ConfigureAwait(false)) return false;
            IReadOnlyList<GitWorktreeEntry>? entries = await EntriesAsync(host, await RepositoryOfAsync(dock, vessel, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return entries != null && !entries.Any(e => IsSameWorktree(dock, e.Path));
        }

        private async Task<string?> RepositoryPathAsync(Vessel vessel, string? harborId, List<Dock> onHost, CancellationToken token)
        {
            if (harborId == null) return (await _Context.Database.Vessels.ReadAsync(vessel.Id, token).ConfigureAwait(false) ?? vessel).LocalPath;
            HarborDockResult? resolved = await new HarborDockClient(_Service.DockHosts!.Harbors!) { ResolveTimeoutMs = (int)_HostTimeout.TotalMilliseconds }.ResolveAsync(harborId, vessel, token).ConfigureAwait(false);
            return resolved?.Success == true ? resolved.RepositoryPath
                : onHost.Where(d => d.VesselId == vessel.Id).OrderByDescending(d => d.CreatedUtc).FirstOrDefault()?.RepositoryPath;
        }

        private static CancellationTokenSource Limit(CancellationToken token)
        {
            CancellationTokenSource limited = CancellationTokenSource.CreateLinkedTokenSource(token);
            limited.CancelAfter(_HostTimeout);
            return limited;
        }

        // A Harbor's paths are those of another machine, which may resolve links in them that this one does not have. The folder of
        // a dock ends with the dock's id, so its name is enough.
        private static bool IsSameWorktree(Dock dock, string path)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return false;
            string[] own = Segments(dock.WorktreePath);
            string[] other = Segments(path);
            if (own.Length == 0 || other.Length == 0) return false;
            if (own[own.Length - 1].EndsWith(dock.Id, StringComparison.Ordinal)) return own[own.Length - 1] == other[other.Length - 1];
            return HostOf(dock) == null ? PathCanonicalizer.AreEquivalent(dock.WorktreePath, path) : String.Equals(String.Join("/", own), String.Join("/", other), StringComparison.Ordinal);
        }

        private static string[] Segments(string path) => path.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);

        private static bool IsAbsolute(string path) => path.StartsWith('/') || path.StartsWith('\\') || path.Length > 1 && path[1] == ':';

        private static string? ParentOf(string? path)
        {
            int cut = path?.TrimEnd('/', '\\').LastIndexOfAny(new[] { '/', '\\' }) ?? -1;
            return cut > 0 ? path!.Substring(0, cut) : null;
        }

        // The absolute path of a host is for the people of that host, so only the last folder is named when the docks folder is not known.
        internal static string RelativePath(string? root, string path)
        {
            string[] to = Segments(path);
            string[] from = Segments(root ?? "");
            int shared = 0;
            while (shared < from.Length && shared < to.Length && from[shared] == to[shared]) shared++;
            if (shared == 0) return to.Length == 0 ? path : to[to.Length - 1];
            return String.Join("/", Enumerable.Repeat("..", from.Length - shared).Concat(to.Skip(shared)));
        }

        #endregion
    }
}
