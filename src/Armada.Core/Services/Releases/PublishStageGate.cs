namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// The gate of Publish stages (AG-8.12). It also answers secret delivery, so a grant that names a registry gives its value to
    /// no other run.
    /// </summary>
    public sealed class PublishStageGate : IPublishStageGate, IReleaseSecretGate
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ReleasePreconditions _Preconditions;
        private readonly PublishIntentService _Intents;
        private readonly ArtifactService _Artifacts;
        private readonly IReleaseKeys _Keys;
        private readonly ReleaseHosts _Hosts;
        private readonly ConcurrentDictionary<string, ReleaseBlockedException> _Refusals = new ConcurrentDictionary<string, ReleaseBlockedException>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="preconditions">What must hold.</param>
        /// <param name="intents">Publish intents.</param>
        /// <param name="artifacts">Artifacts.</param>
        /// <param name="keys">Keys of registries.</param>
        /// <param name="hosts">The computers releases run on.</param>
        public PublishStageGate(DatabaseDriver database, ReleasePreconditions preconditions, PublishIntentService intents, ArtifactService artifacts, IReleaseKeys keys, ReleaseHosts hosts)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Preconditions = preconditions ?? throw new ArgumentNullException(nameof(preconditions));
            _Intents = intents ?? throw new ArgumentNullException(nameof(intents));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _Hosts = hosts ?? throw new ArgumentNullException(nameof(hosts));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<bool> GovernsAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (DutyResolver.Of(mission) != DutyEnum.Release) return false;
            ReleaseRun? run = await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (run != null) return run.PublishMissionId == mission.Id;
            // A Publish mission that its release let go of, started again by hand. It is refused below.
            return (await _Database.PublishIntents.EnumerateByMissionAsync(mission.Id, token).ConfigureAwait(false)).Count > 0;
        }

        /// <inheritdoc />
        public async Task<string?> PrepareAsync(Mission mission, Captain captain, string workspace, string? harborId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(captain);
            if (String.IsNullOrWhiteSpace(workspace)) throw new ArgumentNullException(nameof(workspace));
            try
            {
                return await PrepareCoreAsync(mission, captain, workspace, harborId, token).ConfigureAwait(false);
            }
            catch (ReleaseBlockedException ex)
            {
                _Refusals[mission.Id] = ex;
                throw;
            }
        }

        /// <summary>
        /// Whether the launch of a mission was refused and its release has not taken that up yet.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <returns>True when a refusal waits.</returns>
        public bool HasRefusal(string missionId)
        {
            return _Refusals.ContainsKey(missionId);
        }

        /// <summary>
        /// Why the launch of a mission was refused, once.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <returns>The refusal, or null when there was none.</returns>
        public ReleaseBlockedException? TakeRefusal(string missionId)
        {
            return _Refusals.TryRemove(missionId, out ReleaseBlockedException? refusal) ? refusal : null;
        }

        /// <inheritdoc />
        public async Task<PublishToolDecision?> DecideToolAsync(string missionId, string? workspace, string tool, string input, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || !await GovernsAsync(mission, token).ConfigureAwait(false)) return null;
            ReleaseRun? run = await _Database.ReleaseRuns.ReadByMissionAsync(missionId, token).ConfigureAwait(false);
            if (run == null || run.Stage != ReleaseStageEnum.Publish || run.State != ReleaseRunStateEnum.Running) return Deny("This release no longer publishes, so nothing may run.");
            if (tool.StartsWith("mcp__armada__", StringComparison.Ordinal)) return new PublishToolDecision(true, "");

            PackageRegistry? registry = run.PublishRegistryId == null ? null : await _Database.Registries.ReadAsync(run.TenantId, run.PublishRegistryId, token).ConfigureAwait(false);
            if (registry == null) return Deny("The registry of this release is gone.");
            List<PublishIntent> begun = (await _Database.PublishIntents.EnumerateByMissionAsync(missionId, token).ConfigureAwait(false)).Where(i => i.PushStartedUtc.HasValue).ToList();
            ReleaseKeyGrant? grant = registry.SecretId == null ? null : await _Keys.FindGrantAsync(run, registry, run.EmployeeId ?? "", token).ConfigureAwait(false);
            if (grant?.Problem != null) return Deny(grant.Problem);
            HarborReleaseHost? harbor = null;
            if (run.HarborId != null)
            {
                try { harbor = await _Hosts.HarborAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false); }
                catch (ReleaseBlockedException ex) { return Deny(ex.Message); }
            }

            // Where Armada laid the stage out counts, and not what the caller says.
            workspace = (await _Database.ScratchWorkspaces.ReadByMissionAsync(missionId, token).ConfigureAwait(false))?.Path ?? workspace;
            bool windows = harbor?.Windows ?? OperatingSystem.IsWindows();
            List<PublishStep> steps = grant?.Brokered == true || registry.Brokered ? new List<PublishStep>() : PublishWorkspace.Plan(run, registry, begun, grant, await TagAsync(run, token).ConfigureAwait(false), windows);
            string only = steps.Count == 0 ? "This stage runs no commands. Call publish_package for each package." : "This stage runs only its release commands: " + String.Join(", ", steps.Select(s => "./" + s.Script)) + ".";

            string? command = CommandOf(tool, input);
            PublishStep? step = command == null ? null : steps.FirstOrDefault(s => Runs(command, s.Script, workspace, windows));
            if (step == null || String.IsNullOrEmpty(workspace)) return Deny(only);
            string? difference;
            try { difference = harbor == null ? PublishWorkspace.Difference(workspace, step) : await harbor.DifferenceAsync(workspace, step, token).ConfigureAwait(false); }
            catch (InvalidOperationException ex) { return Deny("The script could not be checked. " + ex.Message); }
            return difference == null ? new PublishToolDecision(true, "") : Deny(difference + " Nothing is pushed.");
        }

        /// <inheritdoc />
        public async Task<ReleaseBlockedException> WithoutKeyAsync(string missionId, string problem, CancellationToken token = default)
        {
            foreach (PublishIntent intent in (await _Database.PublishIntents.EnumerateByMissionAsync(missionId, token).ConfigureAwait(false)).Where(i => i.PushStartedUtc.HasValue))
                await _Database.PublishIntents.TryClearPushAsync(intent.Id, intent.Attempts, token).ConfigureAwait(false);
            ReleaseBlockedException refusal = new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The key could not be handed to the Publish stage: " + problem);
            _Refusals[missionId] = refusal;
            return refusal;
        }

        /// <inheritdoc />
        public async Task<string?> ReadVesselAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ReleaseRun? run = DutyResolver.Of(mission) == DutyEnum.Release ? await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false) : null;
            return run != null && run.PublishMissionId == mission.Id ? run.VesselId : null;
        }

        /// <inheritdoc />
        public async Task<string?> ReadHostAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return (await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false))?.HarborId;
        }

        /// <inheritdoc />
        public async Task<string?> ReadRegistryAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ReleaseRun? run = await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            return run != null && run.PublishMissionId == mission.Id && run.Stage == ReleaseStageEnum.Publish ? run.PublishRegistryId : null;
        }

        /// <inheritdoc />
        public async Task<string?> RefuseAsync(SecretRun run, SecretGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(grant);
            ReleaseRun? release = run.MissionId == null ? null : await _Database.ReleaseRuns.ReadByMissionAsync(run.MissionId, token).ConfigureAwait(false);
            if (release == null || release.PublishMissionId != run.MissionId || release.Stage != ReleaseStageEnum.Publish || release.State != ReleaseRunStateEnum.Running || release.PublishRegistryId != run.RegistryId) return "The run publishes no release.";
            PackageRegistry? registry = await _Database.Registries.ReadAsync(release.TenantId, release.PublishRegistryId!, token).ConfigureAwait(false);
            if (registry == null) return "The registry is gone.";
            if (registry.SecretId != grant.SecretId) return "The grant is not of the key of " + registry.Name + ".";
            if (grant.DeliveryMode != SecretDeliveryModeEnum.Brokered)
            {
                if (registry.Brokered) return "Armada pushes to " + registry.Name + " itself, so no captain gets its key.";
                // The order matters: a crash after the key was handed over must be seen as a push that may have happened.
                List<PublishIntent> begun = (await _Database.PublishIntents.EnumerateByMissionAsync(run.MissionId!, token).ConfigureAwait(false)).Where(i => i.PushStartedUtc.HasValue).ToList();
                if (begun.Count == 0) return "No push was begun for this run.";
            }

            return (await _Preconditions.CheckAsync(release, registry, token).ConfigureAwait(false)).FirstOrDefault(c => !c.Holds)?.Message;
        }

        #endregion

        #region Private-Methods

        private async Task<string?> PrepareCoreAsync(Mission mission, Captain captain, string workspace, string? harborId, CancellationToken token)
        {
            ReleaseRun? run = await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (run == null || run.PublishMissionId != mission.Id || run.Stage != ReleaseStageEnum.Publish || run.State != ReleaseRunStateEnum.Running || run.PublishRegistryId == null)
                throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "This Publish mission is no longer the one of its release. A stopped publish is never started again as it was: the release asks the registry first.");
            if (!String.Equals(harborId, run.HarborId, StringComparison.Ordinal))
                throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, "This release runs on " + (run.HarborId == null ? "the Admiral's host" : "Harbor " + run.HarborId) + ", and its Publish stage only there. Give the employee a captain that runs there.");
            IReleaseHost host = await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
            PackageRegistry registry = await _Database.Registries.ReadAsync(run.TenantId, run.PublishRegistryId, token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The registry of this release is gone.");
            if (!String.Equals(mission.EmployeeId, run.EmployeeId, StringComparison.Ordinal)) throw new ReleaseBlockedException(ReleaseConditionEnum.SeparateEmployees, "The mission does not run for the employee that publishes this release.");
            await _Preconditions.RequireAsync(run, registry, token).ConfigureAwait(false);

            ReleaseKeyGrant? grant = registry.SecretId == null ? null : await _Keys.FindGrantAsync(run, registry, run.EmployeeId!, token).ConfigureAwait(false);
            if (grant?.Problem != null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryGrant, grant.Problem);
            if (registry.Brokered || grant?.Brokered == true) return null;
            if (!CliPermissionPolicyResolver.CanAskEveryTool(captain.Runtime))
                throw new ReleaseBlockedException(ReleaseConditionEnum.CommandPolicy, "A " + captain.Runtime + " captain cannot be held to the release commands. Give the employee a Claude Code, Pi or API endpoint captain, or let Armada push itself (Brokered).");

            if (harborId != null && !_Hosts.CanAsk(harborId, captain.Runtime))
                throw new ReleaseBlockedException(ReleaseConditionEnum.CommandPolicy, "A " + captain.Runtime + " captain on Harbor " + harborId + " cannot ask Armada before each command. Give the employee a Claude Code or Pi captain there, or let Armada push itself (Brokered).");

            List<PublishIntent> open = (await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false))
                .Where(i => i.RegistryId == registry.Id && (i.State == PublishIntentStateEnum.Intent || i.State == PublishIntentStateEnum.Partial)).ToList();
            if (open.Count == 0 || open.Any(i => i.PushStartedUtc.HasValue)) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "A push to " + registry.Name + " began already. The registry is asked before anything is pushed again.");
            List<PublishStep> steps = PublishWorkspace.Plan(run, registry, open, grant, await TagAsync(run, token).ConfigureAwait(false), host.Windows);
            Dictionary<string, string?> files = run.Packages.Where(p => p.RegistryId == registry.Id).GroupBy(p => p.FileName).ToDictionary(g => g.Key, g => g.First().ArtifactId);
            if (host is HarborReleaseHost harbor)
            {
                try
                {
                    foreach (PublishStep step in steps) await harbor.WriteAsync(workspace, step.FileName, await ReadAsync(run, files[step.FileName], token).ConfigureAwait(false), token).ConfigureAwait(false);
                    await harbor.StageAsync(workspace, registry, steps, token).ConfigureAwait(false);
                }
                catch (InvalidOperationException ex)
                {
                    throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, "The Publish stage could not be laid out. " + ex.Message);
                }
            }
            else
            {
                await PublishWorkspace.WriteAsync(workspace, registry, steps, step => ReadAsync(run, files[step.FileName], token)).ConfigureAwait(false);
            }

            foreach (PublishIntent intent in open)
                if (!await _Intents.TryStartPushAsync(intent, mission.Id, token).ConfigureAwait(false))
                    throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "Another run may push " + intent.Package + " " + intent.Version + " now.");
            CrashPoints.Hit(CrashPointNames.PublishPushStarted);
            return grant?.GrantId;
        }

        private async Task<byte[]> ReadAsync(ReleaseRun run, string? artifactId, CancellationToken token)
        {
            Artifact artifact = (artifactId == null ? null : await _Database.Artifacts.ReadAsync(run.TenantId, artifactId, token).ConfigureAwait(false)) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "A stored file of the release is gone.");
            return await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false);
        }

        private async Task<string> TagAsync(ReleaseRun run, CancellationToken token)
        {
            Release? release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
            return release?.TagName ?? "v" + run.ApprovedVersion;
        }

        private static PublishToolDecision Deny(string message)
        {
            return new PublishToolDecision(false, message);
        }

        private static string? CommandOf(string tool, string input)
        {
            return CliPermissionRuleMatcher.ShellCommandLine(tool, CliPermissionRuleMatcher.ParseInput(input), out _);
        }

        // One script and nothing before, after or around it.
        private static bool Runs(string command, string script, string? workspace, bool windows)
        {
            string text = command.Trim();
            List<string> forms = new List<string> { "./" + script, "sh " + script, "sh ./" + script, "bash " + script, "bash ./" + script, script, ".\\" + script };
            if (!String.IsNullOrEmpty(workspace))
            {
                string full = workspace.TrimEnd('/', '\\') + (windows ? "\\" : "/") + script;
                forms.AddRange(new[] { full, "sh " + full, "\"" + full + "\"", "sh \"" + full + "\"" });
            }

            return forms.Contains(text, StringComparer.Ordinal) && (text != script || windows);
        }

        #endregion
    }
}
