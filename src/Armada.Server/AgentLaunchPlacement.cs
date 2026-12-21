namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.IO;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Where a captain's work runs: dock placement for missions and usage probes, and the process executor a launch
    /// or a stop uses (the Admiral host or a Harbor that has the dock). Split from AgentLifecycleHandler (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AgentLaunchPlacement
    {
        #region Private-Members

        private readonly string _Header = "[AgentLaunchPlacement] ";
        private readonly AgentLifecycleHandler _Handler;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AgentLaunchPlacement(AgentLifecycleHandler admiral)
        {
            _Handler = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Choose where a mission's dock is created, before it is provisioned. Routing picks a connected, eligible Harbor
        /// the same way a launch does (dock affinity, the vessel's preferred Harbor, capabilities, load, and
        /// requireHarborForLaunch), then asks it whether it can serve the vessel (a checkout named in its settings or
        /// discovered under its root folders, or a clone of the vessel's URL). A Harbor that cannot is skipped and the next
        /// one is asked. When none can: a mission whose branch lives on a Harbor waits for that Harbor; with
        /// requireHarborForLaunch on the mission waits; otherwise the dock is created on the Admiral host as before.
        /// A Harbor that predates Harbor-side docks is never asked; with only such Harbors the dock is created on the
        /// Admiral host and the launch-time dock check decides where the captain runs.
        /// </summary>
        /// <param name="mission">Mission about to be assigned.</param>
        /// <param name="captain">Captain chosen for it.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <returns>The placement.</returns>
        public async Task<DockPlacement> ResolveDockPlacementAsync(Mission mission, Captain captain, Vessel vessel)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));

            DockPlacementRequest request = new DockPlacementRequest(captain, vessel)
            {
                Purpose = "mission " + mission.Id,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                BranchName = mission.BranchName
            };
            Dock? branchDock = await FindLatestBranchDockAsync(mission, vessel).ConfigureAwait(false);
            if (DockHostResolver.IsHarborDock(branchDock)) request.BranchHarborId = branchDock!.HarborId;
            else if (branchDock != null) request.BranchOnAdmiral = true;
            return await PlaceSecretAsync(mission, request, default).ConfigureAwait(false) ?? await ResolveFitPlacementAsync(request, mission).ConfigureAwait(false);
        }

        /// <summary>
        /// Where a mission without a dock runs (AG-6.8): the host its captain is routed to, with no vessel and no branch to
        /// hold it. A launch that needs a Harbor that is not there waits.
        /// </summary>
        /// <param name="mission">Mission about to be assigned.</param>
        /// <param name="captain">Captain chosen for it.</param>
        /// <returns>The placement.</returns>
        public async Task<DockPlacement> ResolveScratchPlacementAsync(Mission mission, Captain captain)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            CaptainLaunchContext context = new CaptainLaunchContext(captain, "mission " + mission.Id)
            {
                Kind = Armada.Core.Harbor.HarborJobKindEnum.Mission,
                MissionId = mission.Id,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                AllowScratchWorkingDirectory = true
            };
            SecretHostRequirement? bound = _Handler.SecretDelivery == null ? null : await _Handler.SecretDelivery.PlaceAsync(mission).ConfigureAwait(false);
            string? secretHarborId = bound?.HarborId;
            if (secretHarborId != null)
            {
                if (captain.LaunchHarborId != null && captain.LaunchHarborId != secretHarborId)
                    return DockPlacement.WaitFor(OnlyOn(bound!) + ", and captain " + captain.Name + " runs on Harbor " + captain.LaunchHarborId);
                context.PinnedHarborId = secretHarborId;
            }

            CaptainLaunchRouter router = new CaptainLaunchRouter(_Handler.Settings, _Handler.RuntimeFactory, _Handler.HarborConnections, _Handler.EndpointResolver, _Handler.Logging);
            CaptainLaunchDecision decision = await router.DecideAsync(context).ConfigureAwait(false);
            if (secretHarborId != null && decision.HarborId != secretHarborId) return DockPlacement.WaitFor(OnlyOn(bound!) + ", which cannot take it now (" + decision.Reason + ")");
            if (decision.HarborId != null) return DockPlacement.OnHarbor(decision.HarborId, decision.Reason);
            if (decision.HarborRequired) return DockPlacement.WaitFor(decision.Reason);
            return DockPlacement.OnAdmiral(decision.Reason);
        }

        /// <summary>
        /// Choose where a dock is created for any captain work on a vessel (a mission, a conversation's reading dock, or a Model
        /// Context build), by the same rules as <see cref="ResolveDockPlacementAsync(Mission, Captain, Vessel)"/>.
        /// </summary>
        /// <param name="request">What the dock is for.</param>
        /// <returns>The placement.</returns>
        public async Task<DockPlacement> ResolveDockPlacementAsync(DockPlacementRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            Captain captain = request.Captain;
            Vessel vessel = request.Vessel;

            HarborConnectionManager? harbors = _Handler.HarborConnections;
            string? branchHarborId = request.BranchHarborId;
            if (request.RequiredCredentialHostId != null)
            {
                if (request.CredentialHostIsAdmiral)
                {
                    if (_Handler.Settings.RequireHarborForLaunch) return DockPlacement.WaitFor("captured usage belongs to the Admiral host, but launch policy requires a Harbor");
                    if (branchHarborId != null) return DockPlacement.WaitFor("captured credentials are on the Admiral host, while the existing branch must remain on its Harbor");
                    return DockPlacement.OnAdmiral("using the credential host that supplied the admitted usage observation");
                }
                if (request.BranchOnAdmiral || branchHarborId != null && branchHarborId != request.RequiredCredentialHostId)
                    return DockPlacement.WaitFor("the captured credential host differs from the host that must retain the existing branch");
                branchHarborId = request.RequiredCredentialHostId;
            }
            string? requestedHarborId = String.IsNullOrWhiteSpace(request.RequestedHarborId) ? null : request.RequestedHarborId.Trim();
            if (requestedHarborId != null)
            {
                if (branchHarborId != null && branchHarborId != requestedHarborId)
                    return DockPlacement.WaitFor("Harbor " + requestedHarborId + " was chosen, but its branch " + request.BranchName + " is in the repository on Harbor " + branchHarborId);
                if (harbors == null || !harbors.IsConnected(requestedHarborId))
                    return DockPlacement.WaitFor("the chosen Harbor " + requestedHarborId + " is not connected");
                branchHarborId = requestedHarborId;
            }
            if (harbors == null || !harbors.HasConnectedHarbor())
            {
                if (request.RequiredCredentialHostId != null)
                    return DockPlacement.WaitFor("the credential Harbor that supplied captured usage is not connected");
                if (branchHarborId != null)
                    return DockPlacement.WaitFor("its branch " + request.BranchName + " is in the repository on Harbor " + branchHarborId + ", which is not connected; the work runs when that Harbor reconnects");
                if (_Handler.Settings.RequireHarborForLaunch)
                    return DockPlacement.WaitFor("requireHarborForLaunch is on and no Harbor is connected");
                return DockPlacement.OnAdmiral("no Harbor is connected");
            }

            // A battery fixture's repository is in the Admiral's data folder, so its runs execute on the Admiral host and no
            // Harbor is asked to resolve or provision it (a Harbor would only log that the path does not exist there).
            if (BatteryFixtureService.IsFixtureVessel(vessel, _Handler.Settings.DataDirectory))
            {
                string fixture = "vessel " + vessel.Name + " is a battery fixture whose repository is on the Admiral host";
                if (branchHarborId != null) return DockPlacement.WaitFor(fixture + ", but its branch " + request.BranchName + " is on Harbor " + harbors.Describe(branchHarborId));
                if (_Handler.Settings.RequireHarborForLaunch) return DockPlacement.WaitFor(fixture + ", and requireHarborForLaunch is on; turn it off to run the battery");
                if (!String.IsNullOrEmpty(captain.LoginId) && captain.LaunchHarborId != null)
                    return DockPlacement.WaitFor(fixture + ", and the captain's runtime login lives on Harbor " + harbors.Describe(captain.LaunchHarborId));
                return DockPlacement.OnAdmiral(fixture);
            }

            // A branch an earlier stage built in the Admiral's repository exists only there: a Harbor would start the stage
            // from the default branch and silently drop that work. Keep the dock on the Admiral unless policy forbids it,
            // in which case assignment's commit-continuity check refuses the stage loudly instead.
            if (request.BranchOnAdmiral && branchHarborId == null && !_Handler.Settings.RequireHarborForLaunch)
                return DockPlacement.OnAdmiral("its branch " + request.BranchName + " is in the Admiral host's repository, where the earlier stage ran");

            CaptainLaunchRouter router = new CaptainLaunchRouter(_Handler.Settings, _Handler.RuntimeFactory, harbors, _Handler.EndpointResolver, _Handler.Logging);
            CaptainLaunchContext context = new CaptainLaunchContext(captain, request.Purpose)
            {
                TenantId = request.TenantId,
                UserId = request.UserId,
                Vessel = vessel,
                PinnedHarborId = branchHarborId,
                AllowScratchWorkingDirectory = false
            };

            HarborDockClient client = new HarborDockClient(harbors);
            List<string> refusals = new List<string>();
            foreach (KeyValuePair<string, string> unfit in request.UnfitHosts.Where(h => h.Key != Armada.Core.Services.Publishing.ToolchainService.AdmiralHostId))
            {
                context.ExcludedHarborIds.Add(unfit.Key);
                refusals.Add(unfit.Value);
            }

            string? olderHarborId = null;
            CaptainLaunchDecision decision;
            while (true)
            {
                decision = await router.DecideAsync(context).ConfigureAwait(false);
                if (decision.HarborId == null) break;

                string harborId = decision.HarborId;
                context.ExcludedHarborIds.Add(harborId);
                string harbor = harbors.Describe(harborId);
                if (!harbors.HostsDocks(harborId))
                {
                    if (olderHarborId == null) olderHarborId = harborId;
                    refusals.Add("Harbor " + harbor + " predates Harbor-side docks (update it)");
                    continue;
                }

                Armada.Core.Harbor.HarborDockResult? resolved;
                try
                {
                    resolved = await client.ResolveAsync(harborId, vessel).ConfigureAwait(false);
                }
                catch (InvalidOperationException ex)
                {
                    refusals.Add("Harbor " + harbor + ": " + ex.Message);
                    continue;
                }

                if (resolved == null)
                {
                    refusals.Add("Harbor " + harbor + " did not say whether it can serve vessel " + vessel.Name);
                    continue;
                }

                if (resolved.Success && resolved.Source == Armada.Core.Harbor.HarborRepositorySourceEnum.Clone && IsAdmiralLocalRepository(vessel))
                {
                    // The vessel's repository is a folder on the Admiral host (a battery fixture, or a vessel created from
                    // a local path). A Harbor that offers to clone it would fail on every attempt; one with a mapped or
                    // discovered checkout of it is still used.
                    refusals.Add("Harbor " + harbor + " cannot clone vessel " + vessel.Name + ": its repository " + vessel.RepoUrl + " is a path on the Admiral host");
                    continue;
                }

                if (resolved.Success)
                {
                    string source = resolved.Source == Armada.Core.Harbor.HarborRepositorySourceEnum.Clone
                        ? "its own clone " + resolved.RepositoryPath
                        : "checkout " + resolved.CheckoutPath;
                    _Handler.Logging.Info(_Header + request.Purpose + " dock goes on Harbor " + harbor + ", which serves vessel " + vessel.Name + " from " + source + " (" + decision.Reason + ")");
                    return DockPlacement.OnHarbor(harborId, "Harbor " + harbor + " serves vessel " + vessel.Name + " from " + source);
                }

                refusals.Add("Harbor " + harbor + " cannot serve vessel " + vessel.Name + ": " + (resolved.Message ?? "it did not say why"));
            }

            string why = refusals.Count > 0 ? String.Join("; ", refusals) : decision.Reason;
            if (request.RequiredCredentialHostId != null)
                return DockPlacement.WaitFor("the captured credential Harbor cannot serve this mission under the existing routing and repository rules (" + why + ")");
            if (requestedHarborId != null)
                return DockPlacement.WaitFor("the chosen Harbor " + harbors.Describe(requestedHarborId) + " cannot take it now (" + why + ")");
            if (branchHarborId != null)
                return DockPlacement.WaitFor("its branch " + request.BranchName + " is in the repository on Harbor " + harbors.Describe(branchHarborId) + ", which cannot take it now (" + why + ")");

            // On the Admiral host the launch would be refused, because the captain's login lives on a Harbor.
            if (!String.IsNullOrEmpty(captain.LoginId) && captain.LaunchHarborId != null)
                return DockPlacement.WaitFor("the captain's runtime login lives on Harbor " + harbors.Describe(captain.LaunchHarborId) + ", which cannot take it now (" + why + ")");

            if (olderHarborId != null && refusals.Count == 1)
                return DockPlacement.OnAdmiral(why + "; the dock is created on the Admiral host");

            if (decision.HarborRequired)
                return DockPlacement.WaitFor("requireHarborForLaunch is on and no connected Harbor can serve vessel " + vessel.Name + " (" + why + ")");

            // Every Harbor that can run this work is busy: wait for a slot instead of starting it on the Admiral host,
            // where the captain's runtime may not even be installed.
            if (decision.CapableHarborsAtCapacity && refusals.Count == 0)
                return DockPlacement.WaitFor("every connected Harbor that can run it is at capacity; it starts when a slot frees up");

            if (refusals.Count > 0)
                _Handler.Logging.Warn(_Header + request.Purpose + " dock goes on the Admiral host because no connected Harbor can serve vessel " + vessel.Name + ": " + why);
            return DockPlacement.OnAdmiral(why);
        }

        /// <summary>Place an enforced mission on the credential host that supplied its usage, preserving branch continuity and launch permissions.</summary>
        public async Task<DockPlacement> ResolveUsageDockPlacementAsync(Mission mission, Captain captain, Vessel vessel, string credentialHostId,
            string localHostId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission); ArgumentNullException.ThrowIfNull(captain); ArgumentNullException.ThrowIfNull(vessel);
            if (String.IsNullOrWhiteSpace(credentialHostId)) throw new ArgumentException("A credential host is required.", nameof(credentialHostId));
            token.ThrowIfCancellationRequested();
            DockPlacementRequest request = new DockPlacementRequest(captain, vessel)
            {
                Purpose = "mission " + mission.Id,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                BranchName = mission.BranchName
            };
            Dock? branchDock = await FindLatestBranchDockAsync(mission, vessel).ConfigureAwait(false);
            if (DockHostResolver.IsHarborDock(branchDock)) request.BranchHarborId = branchDock!.HarborId;
            else if (branchDock != null) request.BranchOnAdmiral = true;
            request.RequiredCredentialHostId = credentialHostId;
            request.CredentialHostIsAdmiral = credentialHostId == localHostId;
            token.ThrowIfCancellationRequested();
            DockPlacement result = await PlaceSecretAsync(mission, request, token).ConfigureAwait(false) ?? await ResolveFitPlacementAsync(request, mission).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return result;
        }

        private static string OnlyOn(SecretHostRequirement requirement)
        {
            return requirement.Reason ?? "a secret it is granted is used on Harbor " + requirement.HarborId + " only";
        }

        // A mission that receives a secret goes to the Harbor that holds it, and to no other (AG-8.8). Returns where it waits when
        // something else already binds it to another host.
        private async Task<DockPlacement?> PlaceSecretAsync(Mission mission, DockPlacementRequest request, CancellationToken token)
        {
            if (_Handler.SecretDelivery == null) return null;
            SecretHostRequirement requirement = await _Handler.SecretDelivery.PlaceAsync(mission, token).ConfigureAwait(false);
            if (requirement.HarborId == null) return null;
            if (requirement.Conflict != null) _Handler.Logging.Warn(_Header + request.Purpose + ": " + requirement.Conflict);
            string only = OnlyOn(requirement);
            if (request.BranchOnAdmiral) return DockPlacement.WaitFor(only + ", but its branch " + request.BranchName + " is in the Admiral host's repository");
            if (request.RequiredCredentialHostId != null && request.RequiredCredentialHostId != requirement.HarborId) return DockPlacement.WaitFor(only + ", but the chosen account is on another host");
            if (request.Captain.LaunchHarborId != null && request.Captain.LaunchHarborId != requirement.HarborId) return DockPlacement.WaitFor(only + ", but captain " + request.Captain.Name + " runs on Harbor " + request.Captain.LaunchHarborId);
            request.RequestedHarborId = requirement.HarborId;
            return null;
        }

        // Work of the Release duty goes only to a host that has the tools the vessel's release commands name (AG-8.17).
        private async Task<DockPlacement> ResolveFitPlacementAsync(DockPlacementRequest request, Mission mission)
        {
            if (_Handler.Toolchains != null && Armada.Core.Services.Publishing.PropagationService.IsRelease(mission.Duty))
                request.UnfitHosts = await _Handler.Toolchains.UnfitHostsAsync(request.Vessel).ConfigureAwait(false);
            DockPlacement placement = await ResolveDockPlacementAsync(request).ConfigureAwait(false);
            if (placement.Wait || !request.UnfitHosts.TryGetValue(placement.HarborId ?? Armada.Core.Services.Publishing.ToolchainService.AdmiralHostId, out string? lacks)) return placement;
            return DockPlacement.WaitFor(lacks);
        }

        internal static bool IsAdmiralLocalRepository(Vessel vessel)
        {
            return GitRemoteUrl.TryGetLocalPath(vessel.RepoUrl, out string path) && Directory.Exists(path);
        }

        internal async Task<LaunchExecutorResolution> ResolveLaunchExecutorAsync(Captain captain, Mission mission, Dock dock)
        {
            string? pinnedHarborId = String.IsNullOrWhiteSpace(dock.HarborId) ? null : dock.HarborId;

            Vessel? vessel = null;
            // A mission without a dock is routed by its captain alone, as its scratch workspace was placed.
            if (_Handler.HarborConnections != null && _Handler.HarborConnections.HasConnectedHarbor() && !String.IsNullOrEmpty(mission.VesselId) && mission.WorkspaceKind == WorkspaceKindEnum.Dock)
            {
                try { vessel = await _Handler.Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false); }
                catch (Exception ex) { _Handler.Logging.Warn(_Header + "could not read vessel " + mission.VesselId + " for Harbor routing: " + ex.Message); }
            }

            // The same routing every captain launch uses (missions and interactive launches alike).
            CaptainLaunchContext context = new CaptainLaunchContext(captain, "mission " + mission.Id)
            {
                Kind = Armada.Core.Harbor.HarborJobKindEnum.Mission,
                MissionId = mission.Id,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                Vessel = vessel,
                PinnedHarborId = pinnedHarborId,
                AllowScratchWorkingDirectory = false
            };

            CaptainLaunchRouter router = new CaptainLaunchRouter(_Handler.Settings, _Handler.RuntimeFactory, _Handler.HarborConnections, _Handler.EndpointResolver, _Handler.Logging);
            CaptainLaunchDecision decision = await router.DecideAsync(context).ConfigureAwait(false);
            bool harborDock = DockHostResolver.IsHarborDock(dock);
            if (harborDock && (decision.HarborId == null || _Handler.HarborConnections == null))
            {
                // The dock exists only on its Harbor: the captain can run nowhere else. The mission returns to Pending.
                string waiting = "Mission " + mission.Id + " cannot launch now: its dock " + dock.WorktreePath + " is on Harbor " + dock.HarborId
                    + ", which is not available (" + decision.Reason + "); it will not run on the Admiral host.";
                _Handler.Logging.Warn(_Header + waiting);
                throw new HarborLaunchUnavailableException(dock.HarborId, decision.HarborRequired, waiting);
            }

            // A battery fixture's dock is on the Admiral host, and the captain runs there: no Harbor is asked to probe it.
            if (!harborDock && decision.HarborId != null && BatteryFixtureService.IsFixtureVessel(vessel, _Handler.Settings.DataDirectory))
                return new LaunchExecutorResolution(_Handler.HostProcessExecutor);

            if (decision.HarborId != null && _Handler.HarborConnections != null)
            {
                string worktreePath = dock.WorktreePath ?? String.Empty;
                if (mission.WorkspaceKind != WorkspaceKindEnum.Dock)
                {
                    // A scratch workspace is not a git checkout (AG-6.8): there is nothing to probe, and the Harbor made the
                    // directory for this launch. Its harbor must be the one that holds it.
                    if (!harborDock || !String.Equals(decision.HarborId, dock.HarborId, StringComparison.Ordinal))
                        throw new InvalidOperationException("mission " + mission.Id + " works in scratch workspace " + worktreePath + (harborDock ? " on Harbor " + dock.HarborId : " on the Admiral")
                            + ", but captain " + captain.Id + " would run on Harbor " + decision.HarborId);
                    _Handler.Logging.Info(_Header + "delegating captain launch to Harbor " + decision.HarborId + " (" + decision.Reason + "), scratch workspace " + worktreePath);
                    return new LaunchExecutorResolution(new Armada.Runtimes.RemoteHostProcessExecutor(_Handler.HarborConnections, decision.HarborId, _Handler.EndpointResolver));
                }
                Armada.Core.Harbor.HarborGitResult? probe = await ProbeDockOnHarborAsync(decision.HarborId, worktreePath).ConfigureAwait(false);
                if (probe == null)
                {
                    // The Harbor did not answer: a transient condition, handled like an unavailable Harbor.
                    string unconfirmed = "Harbor " + decision.HarborId + " did not confirm that dock " + worktreePath + " exists on its host";
                    if (decision.HarborRequired) throw HarborUnavailable(mission, pinnedHarborId, true, unconfirmed);
                    return new LaunchExecutorResolution(LocalFallback(mission, pinnedHarborId, unconfirmed));
                }

                if (probe.ExitCode != 0 && harborDock)
                {
                    string gone = "Mission " + mission.Id + " cannot run: its dock " + worktreePath + " no longer exists on Harbor "
                        + _Handler.HarborConnections.Describe(decision.HarborId) + ", where it was created (" + (probe.StandardError ?? String.Empty).Trim() + ").";
                    _Handler.Logging.Warn(_Header + gone);
                    throw new HarborDockNotFoundException(decision.HarborId, worktreePath, gone);
                }

                if (probe.ExitCode != 0)
                {
                    string missing = BuildDockMissingReason(mission, decision.HarborId, worktreePath, probe);
                    if (decision.HarborRequired)
                    {
                        string refused = missing + " requireHarborForLaunch is on, so the mission will not run on the Admiral host either."
                            + " Run the Admiral on the Harbor's machine, or turn requireHarborForLaunch off and install the "
                            + captain.Runtime + " CLI on the Admiral host so missions run there.";
                        _Handler.Logging.Warn(_Header + refused);
                        throw new HarborDockNotFoundException(decision.HarborId, worktreePath, refused);
                    }

                    _Handler.Logging.Warn(_Header + missing + " Running the captain on the Admiral host, where the dock is.");
                    LaunchExecutorResolution fallback = new LaunchExecutorResolution(_Handler.HostProcessExecutor);
                    fallback.DockMissingHarborId = decision.HarborId;
                    fallback.DockMissingReason = missing;
                    return fallback;
                }

                await RecordHarborAffinityAsync(mission, dock, decision.HarborId).ConfigureAwait(false);
                _Handler.Logging.Info(_Header + "delegating captain launch to Harbor " + decision.HarborId + " (" + decision.Reason + ")");
                return new LaunchExecutorResolution(new Armada.Runtimes.RemoteHostProcessExecutor(_Handler.HarborConnections, decision.HarborId, _Handler.EndpointResolver));
            }

            if (decision.HarborRequired) throw HarborUnavailable(mission, pinnedHarborId, true, decision.Reason);
            return new LaunchExecutorResolution(LocalFallback(mission, pinnedHarborId, decision.Reason));
        }

        /// <summary>
        /// The Harbor whose repository holds a mission's existing branch (a later pipeline stage, a retry, or rework
        /// continues on the branch an earlier dock made). The most recent dock of the vessel on that branch decides: when it
        /// was created on a Harbor, the branch lives in that Harbor's repository and the mission must run there.
        /// </summary>
        internal async Task<string?> FindBranchHarborAsync(Mission mission, Vessel vessel)
        {
            Dock? latest = await FindLatestBranchDockAsync(mission, vessel).ConfigureAwait(false);
            return DockHostResolver.IsHarborDock(latest) ? latest!.HarborId : null;
        }

        internal async Task<Dock?> FindLatestBranchDockAsync(Mission mission, Vessel vessel)
        {
            if (String.IsNullOrEmpty(mission.BranchName)) return null;
            List<Dock> docks = await _Handler.Database.Docks.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
            Dock? latest = null;
            foreach (Dock candidate in docks)
            {
                if (!String.Equals(candidate.BranchName, mission.BranchName, StringComparison.Ordinal)) continue;
                if (latest == null || candidate.CreatedUtc >= latest.CreatedUtc) latest = candidate;
            }

            return latest;
        }

        /// <summary>
        /// Ask a Harbor whether a dock's worktree exists on its host (<c>git -C path rev-parse --git-dir</c>). Returns the
        /// result (exit 0 when the worktree is there), or null when the Harbor did not answer or its link closed.
        /// </summary>
        internal async Task<Armada.Core.Harbor.HarborGitResult?> ProbeDockOnHarborAsync(string harborId, string worktreePath)
        {
            if (_Handler.HarborConnections == null) return null;
            if (String.IsNullOrWhiteSpace(worktreePath))
                return new Armada.Core.Harbor.HarborGitResult { ExitCode = 1, StandardError = "the dock has no worktree path" };

            Armada.Core.Harbor.HarborGitRequest request = new Armada.Core.Harbor.HarborGitRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Executable = "git",
                WorkingDirectory = String.Empty,
                Arguments = new List<string> { "-C", worktreePath, "rev-parse", "--git-dir" }
            };

            try
            {
                return await _Handler.HarborConnections.SendGitAsync(harborId, request, AgentLifecycleHandler.HarborDockProbeTimeoutMs).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                _Handler.Logging.Warn(_Header + "could not ask Harbor " + harborId + " for dock " + worktreePath + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Describe a dock that does not exist on the Harbor chosen for its mission, and what makes a Harbor able to run it.
        /// </summary>
        internal string BuildDockMissingReason(Mission mission, string harborId, string worktreePath, Armada.Core.Harbor.HarborGitResult probe)
        {
            string detail = (probe.StandardError ?? String.Empty).Trim();
            return "Mission " + mission.Id + " cannot run on Harbor " + harborId + ": its dock " + worktreePath
                + " is a git worktree on the Admiral host and does not exist on that Harbor's host"
                + (detail.Length > 0 ? " (" + detail + ")" : String.Empty) + "."
                + " Docks are created on the Admiral host, so a Harbor can run missions only when it sees the Admiral's docks directory ("
                + _Handler.Settings.DocksDirectory + ") at the same path, for example a Harbor on the Admiral's own machine.";
        }

        /// <summary>
        /// Run a launch on the Admiral host. A dock pinned to a Harbor that is unavailable is logged as a warning
        /// naming that Harbor (stall-detection recovery of a mission whose Harbor went away).
        /// </summary>
        internal IHostProcessExecutor LocalFallback(Mission mission, string? pinnedHarborId, string reason)
        {
            if (pinnedHarborId != null)
                _Handler.Logging.Warn(_Header + "mission " + mission.Id + " dock is pinned to Harbor " + pinnedHarborId + ", which is unavailable (" + reason + "); running the captain on the Admiral host");
            else
                _Handler.Logging.Debug(_Header + reason + "; running captain locally");
            return _Handler.HostProcessExecutor;
        }

        /// <summary>
        /// Build the typed refusal for a launch that must run on a Harbor and has none to run on.
        /// </summary>
        internal HarborLaunchUnavailableException HarborUnavailable(Mission mission, string? pinnedHarborId, bool requiredByPolicy, string reason)
        {
            string message = "Mission " + mission.Id + " cannot launch: requireHarborForLaunch is on and no eligible Harbor owned by the mission's user is available"
                + (pinnedHarborId != null ? " (its dock is pinned to Harbor " + pinnedHarborId + ")" : String.Empty)
                + " (" + reason + "); it will not run on the Admiral host.";
            _Handler.Logging.Warn(_Header + message);
            return new HarborLaunchUnavailableException(pinnedHarborId, requiredByPolicy, message);
        }

        internal IHostProcessExecutor ResolveStopExecutor(int processId)
        {
            if (_Handler.HarborConnections != null && _Handler.HarborConnections.TryGetHarborForProcess(processId, out string? harborId) && !String.IsNullOrWhiteSpace(harborId))
                return new Armada.Runtimes.RemoteHostProcessExecutor(_Handler.HarborConnections, harborId!);
            return _Handler.HostProcessExecutor;
        }

        /// <summary>
        /// Pin a mission and its dock to the Harbor that ran its launch so subsequent launches and stops route
        /// to the same host (dock affinity). Best-effort: a persistence failure does not abort the launch.
        /// </summary>
        internal async Task RecordHarborAffinityAsync(Mission mission, Dock dock, string harborId)
        {
            try
            {
                if (!String.Equals(dock.HarborId, harborId, StringComparison.Ordinal))
                {
                    dock.HarborId = harborId;
                    await _Handler.Database.Docks.UpdateAsync(dock).ConfigureAwait(false);
                }

                if (!String.Equals(mission.AssignedHarborId, harborId, StringComparison.Ordinal))
                {
                    mission.AssignedHarborId = harborId;
                    await _Handler.Database.Missions.UpdateAsync(mission).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Handler.Logging.Warn(_Header + "could not persist Harbor affinity for mission " + mission.Id + ": " + ex.ToString());
            }
        }

        #endregion
    }
}
