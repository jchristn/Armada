namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// Acts at registries with a key that no captain holds: a brokered push (AG-8.12), the install that proves a release, and a
    /// withdrawal a person approved (AG-8.15).
    /// </summary>
    public sealed class PackagePublisher
    {
        #region Private-Members

        private static readonly Regex _Refused = new Regex(@"(?<!\w|\d\.)(?:401|403)(?!\w|\.\d)|\b(?:ENEEDAUTH|E401|E403|unauthori[sz]ed|forbidden|authentication (?:required|failed)|invalid (?:api key|token|credentials))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly DatabaseDriver _Database;
        private readonly ReleasePreconditions _Preconditions;
        private readonly PublishIntentService _Intents;
        private readonly RegistryService _Registries;
        private readonly RegistryHttp _Http;
        private readonly ArtifactService _Artifacts;
        private readonly ReleaseHosts _Hosts;
        private readonly ReleaseCommands _Commands;
        private readonly IReleaseKeys _Keys;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="preconditions">What must hold before a push.</param>
        /// <param name="intents">Publish intents.</param>
        /// <param name="registries">Registries.</param>
        /// <param name="http">Requests to registries.</param>
        /// <param name="artifacts">Artifacts.</param>
        /// <param name="hosts">The computers releases run on.</param>
        /// <param name="commands">Runs and records commands.</param>
        /// <param name="keys">Keys of registries.</param>
        public PackagePublisher(DatabaseDriver database, ReleasePreconditions preconditions, PublishIntentService intents, RegistryService registries, RegistryHttp http, ArtifactService artifacts, ReleaseHosts hosts, ReleaseCommands commands, IReleaseKeys keys)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Preconditions = preconditions ?? throw new ArgumentNullException(nameof(preconditions));
            _Intents = intents ?? throw new ArgumentNullException(nameof(intents));
            _Registries = registries ?? throw new ArgumentNullException(nameof(registries));
            _Http = http ?? throw new ArgumentNullException(nameof(http));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Hosts = hosts ?? throw new ArgumentNullException(nameof(hosts));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Keys = keys ?? throw new ArgumentNullException(nameof(keys));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the output of a command says that a registry refused its key.
        /// </summary>
        /// <param name="output">Output.</param>
        /// <returns>True when it does.</returns>
        public static bool SaysRefused(string? output)
        {
            return !String.IsNullOrEmpty(output) && _Refused.IsMatch(output);
        }

        /// <summary>
        /// Whether what a Publish mission wrote says that a registry refused its key. A mission that finished pushed with it, so
        /// whatever its text mentions does not count against the key.
        /// </summary>
        /// <param name="mission">The mission, or null.</param>
        /// <returns>True when it does.</returns>
        public static bool MissionSaysRefused(Mission? mission)
        {
            return mission != null && mission.Status != MissionStatusEnum.Complete && SaysRefused(mission.AgentOutput);
        }

        /// <summary>
        /// Push the files of one intent. The same conditions hold as for a captain with the key.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="intent">The intent.</param>
        /// <param name="missionId">The Publish mission that asked.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened. The registry is still asked afterwards.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold or a push began already.</exception>
        public async Task<string> PushAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, string missionId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(intent);
            await _Preconditions.RequireAsync(run, registry, token).ConfigureAwait(false);
            IReleaseHost host = await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
            ReleaseKey? key = await KeyAsync(run, registry, missionId, run, token).ConfigureAwait(false);
            List<ReleasePackage> packages = run.Packages.Where(p => p.PublishIntentId == intent.Id).OrderBy(p => p.Ordinal).ToList();
            List<byte[]> files = new List<byte[]>();
            foreach (ReleasePackage package in packages)
            {
                Artifact artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId!, token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + package.FileName + " is gone.");
                byte[] data = await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false);
                if (ReleaseArtifactDigests.Sha256(data) != package.Sha256) throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + package.FileName + " is not the one that was verified.");
                files.Add(data);
            }

            // The files are on the Harbor before anything is written down, so a link that closes here leaves no push to ask about.
            HarborReleaseRequest? remote = host is HarborReleaseHost ? await StageOnHarborAsync(run, registry, intent, packages, files, host, key, missionId, token).ConfigureAwait(false) : null;
            if (!await _Intents.TryStartPushAsync(intent, missionId, token).ConfigureAwait(false))
                throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "A push of " + intent.Package + " " + intent.Version + " began already. Nothing is pushed twice: Armada asks the registry first.");
            CrashPoints.Hit(CrashPointNames.PublishPushStarted);
            await LineageTrace.EnsureAsync(_Database, run.LineageId, CancellationToken.None).ConfigureAwait(false);
            using IDisposable logScope = RunLogScope.Push(new RunWork { LineageId = run.LineageId, EmployeeId = run.EmployeeId, MissionId = missionId, Duty = DutyEnum.Release });
            using System.Diagnostics.Activity? span = PublishTelemetry.StartSpan("push", run.LineageId, run.ReleaseId, registry.Name, intent.Package);

            long started = System.Diagnostics.Stopwatch.GetTimestamp();

            // From here on the push runs to its end. A caller that hangs up does not stop it in the middle.
            CheckRun check = remote != null ? await PushOnHarborAsync(run, registry, intent, (HarborReleaseHost)host, remote).ConfigureAwait(false)
                : registry.Kind == RegistryKindEnum.Oci ? await PushImageAsync(run, registry, intent, files[0], key?.Value).ConfigureAwait(false) : await PushFilesAsync(run, host, registry, intent, packages, files, key).ConfigureAwait(false);
            if (check.Status != CheckRunStatusEnum.Passed)
            {
                PublishTelemetry.Attempted(registry.Kind, PublishAttemptOutcomeEnum.Failed, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds);
                if (key != null && SaysRefused(check.Output)) await _Registries.RecordKeyUseAsync(registry, false, "The registry refused the key while " + intent.Package + " " + intent.Version + " was pushed.", CancellationToken.None).ConfigureAwait(false);
                return "The push of " + intent.Package + " " + intent.Version + " did not finish (check " + check.Id + "): " + ReleaseCommands.Tail(check) + " Armada asks the registry what it took. Do not push again.";
            }

            CrashPoints.Hit(CrashPointNames.PublishPushed);
            if (key != null) await _Registries.RecordKeyUseAsync(registry, true, null, CancellationToken.None).ConfigureAwait(false);
            await _Intents.MarkPushedAsync(intent, registry, CancellationToken.None).ConfigureAwait(false);
            return "Pushed " + intent.Package + " " + intent.Version + " to " + registry.Name + " (check " + check.Id + ").";
        }

        /// <summary>
        /// Let the Harbor of a release close a push that began and that nobody saw end. After that no process there pushes it any more.
        /// </summary>
        /// <param name="run">The release, which runs on a Harbor.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="intent">The intent. It is Pushed when the Harbor saw its push succeed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when the push is over, else why it may still run.</returns>
        /// <exception cref="ReleaseHostAwayException">Thrown when the Harbor is away. Nothing is known then.</exception>
        public async Task<string?> SettleAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(intent);
            HarborReleaseHost harbor = await _Hosts.HarborAsync(run.HarborId ?? throw new ArgumentException("The release runs on no Harbor.", nameof(run)), run.TenantId, token).ConfigureAwait(false);
            string? workspace = intent.MissionId == null ? null : (await _Database.ScratchWorkspaces.ReadByMissionAsync(intent.MissionId, token).ConfigureAwait(false))?.Path;
            HarborReleaseResult answer = await harbor.SettleAsync(new List<string> { PushIdOf(intent) }, intent.MissionId, workspace, token).ConfigureAwait(false);
            if (answer.StillRunning) return "A push of " + intent.Package + " " + intent.Version + " may still run on its Harbor. Nothing is pushed until it ended.";
            foreach (string part in answer.Pushes.SelectMany(p => p.Parts)) await _Intents.PartPushedAsync(intent, part, token).ConfigureAwait(false);
            if (answer.Pushes.Any(p => p.State == HarborPushStateEnum.Succeeded)) await _Intents.MarkPushedAsync(intent, registry, token).ConfigureAwait(false);
            return null;
        }

        /// <summary>
        /// Remove the scripts and the home directory of a Publish stage that ended.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="workspace">The workspace of the mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task ClearAsync(ReleaseRun run, string workspace, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            if (run.HarborId == null) PublishWorkspace.Clear(workspace);
            else await (await _Hosts.HarborAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false)).ClearAsync(workspace, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether the host of a release runs on Windows.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        public async Task<bool> IsWindowsAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            return (await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false)).Windows;
        }

        /// <summary>
        /// The images of a container file, in the order they are pushed.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="package">The file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One part for each platform. Empty for an image without an index.</returns>
        public async Task<List<PublishIntentPart>> PlatformsAsync(ReleaseRun run, ReleasePackage package, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(package);
            Artifact artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId ?? "", token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + package.FileName + " is gone.");
            OciLayout layout = ReleaseArtifactDigests.ReadLayout(await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false));
            return layout.Platforms.Select((p, i) => new PublishIntentPart { Ordinal = i, Name = p.Name, Digest = p.Digest }).ToList();
        }

        /// <summary>
        /// Run a registry tool's own dry run for a file, where it has one. No key is used.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="package">The file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The check, or null when the tool has no dry run.</returns>
        public async Task<CheckRun?> DryRunAsync(ReleaseRun run, PackageRegistry registry, ReleasePackage package, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(package);
            string? template = RegistryKindRules.For(registry.Kind).DryRunCommand;
            // A package with a publish command of its own is not pushed with the tool this dry run would test.
            bool own = registry.Packages.Any(p => p.VesselId == run.VesselId && p.Package == package.Package && !String.IsNullOrWhiteSpace(p.PublishCommand));
            if (template == null || own) return null;
            IReleaseHost host = await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
            string directory = await host.CreateDirectoryAsync(run.ReleaseId, "dry-run", token).ConfigureAwait(false);
            try
            {
                Artifact artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId!, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException("The stored file " + package.FileName + " is gone.", failed: true);
                await host.WriteAsync(directory, package.FileName, await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false), token).ConfigureAwait(false);
                string command = RegistryKindRules.Fill(template, registry, package.Package, run.ApprovedVersion!, package.FileName);
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                CheckRun check = await _Commands.RunAsync(run, host, CheckRunTypeEnum.PublishArtifact, "Dry run of " + package.Package, new ReleaseHostCommand { Command = command, Directory = directory, Registry = registry, ForPush = true }, token).ConfigureAwait(false);
                PublishTelemetry.Attempted(registry.Kind, check.Status == CheckRunStatusEnum.Passed ? PublishAttemptOutcomeEnum.DryRun : PublishAttemptOutcomeEnum.Failed, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds);
                return check;
            }
            finally
            {
                await RemoveAsync(host, directory).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Install every package of a release from its registry into an empty directory, and run the vessel's smoke command there.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registries">The registries.</param>
        /// <param name="smokeCommand">Smoke command, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The checks that ran. The last one failed when anything did.</returns>
        public async Task<List<CheckRun>> InstallAsync(ReleaseRun run, List<PackageRegistry> registries, string? smokeCommand, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registries);
            List<CheckRun> checks = new List<CheckRun>();
            IReleaseHost host = await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
            string directory = await host.CreateDirectoryAsync(run.ReleaseId, "install", token).ConfigureAwait(false);
            try
            {
                foreach (PackageRegistry registry in registries)
                {
                    foreach (string package in run.Packages.Where(p => p.RegistryId == registry.Id).Select(p => p.Package).Distinct(StringComparer.Ordinal))
                    {
                        string? template = registry.Packages.FirstOrDefault(p => p.VesselId == run.VesselId && p.Package == package)?.InstallCommand ?? RegistryKindRules.For(registry.Kind).InstallCommand;
                        if (template == null) continue;
                        RegistryProbeResult asked = await _Registries.ProbeAsync(registry, package, run.ApprovedVersion!, run.ReleaseId, token).ConfigureAwait(false);
                        ReleaseKey? key = asked.UsedCredential ? await KeyAsync(run, registry, run.ReleaseId, null, token).ConfigureAwait(false) : null;
                        CheckRun check = await _Commands.RunAsync(run, host, CheckRunTypeEnum.SmokeTest, "Install " + package, new ReleaseHostCommand
                        {
                            Command = RegistryKindRules.Fill(template, registry, package, run.ApprovedVersion!, null, false), Directory = directory, Registry = registry, Key = key, RunId = run.ReleaseId
                        }, token).ConfigureAwait(false);
                        checks.Add(check);
                        if (check.Status != CheckRunStatusEnum.Passed) return checks;
                    }
                }

                if (!String.IsNullOrWhiteSpace(smokeCommand))
                    checks.Add(await _Commands.RunAsync(run, host, CheckRunTypeEnum.SmokeTest, "Smoke test", new ReleaseHostCommand { Command = ReleaseCommands.WithVersion(smokeCommand, run.ApprovedVersion!), Directory = directory }, token).ConfigureAwait(false));
                return checks;
            }
            finally
            {
                await RemoveAsync(host, directory).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Take the packages of a release back with each registry's own act. Called only after a person approved it.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registries">The registries.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was done and what a person does by hand, one sentence for each package.</returns>
        /// <exception cref="ReleaseStoppedException">Thrown when a registry refused.</exception>
        public async Task<List<string>> WithdrawAsync(ReleaseRun run, List<PackageRegistry> registries, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registries);
            IReleaseHost host = await _Hosts.OpenAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
            List<string> done = new List<string>();
            foreach (IGrouping<string, ReleasePackage> group in run.Packages.Where(p => p.PublishIntentId != null).GroupBy(p => p.PublishIntentId!))
            {
                PublishIntent? intent = await _Database.PublishIntents.ReadAsync(group.Key, token).ConfigureAwait(false);
                if (intent == null || intent.State != PublishIntentStateEnum.Pushed && intent.State != PublishIntentStateEnum.Confirmed && intent.State != PublishIntentStateEnum.Partial) continue;
                string package = group.First().Package;
                PackageRegistry registry = registries.FirstOrDefault(r => r.Id == intent.RegistryId) ?? throw new ReleaseStoppedException("The registry of " + package + " is gone, so it cannot be withdrawn from here.");
                RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
                string what = package + " " + run.ApprovedVersion + " at " + registry.Name;
                string? template = registry.Packages.FirstOrDefault(p => p.VesselId == run.VesselId && p.Package == package)?.WithdrawCommand ?? rule.WithdrawCommand;
                if (template == null && registry.Kind != RegistryKindEnum.Oci)
                {
                    done.Add(what + ": " + rule.WithdrawalAct + " it by hand at " + registry.Url + ". The registry has no command for it.");
                    continue;
                }

                ReleaseKey? key = await KeyAsync(run, registry, run.ReleaseId, null, token).ConfigureAwait(false);
                DateTime started = DateTime.UtcNow;
                CheckRun check;
                if (template == null)
                {
                    HarborReleaseOutput answer = host is HarborReleaseHost harbor ? await harbor.DeleteTagAsync(registry, package, run.ApprovedVersion!, key, run.ReleaseId, token).ConfigureAwait(false) : await DeleteTagAsync(registry, package, run.ApprovedVersion!, key?.Value, token).ConfigureAwait(false);
                    check = await _Commands.RecordAsync(run, CheckRunTypeEnum.Rollback, "Withdraw " + package, "delete the tag " + run.ApprovedVersion, null, answer.ExitCode, answer.StandardOutput, started, token).ConfigureAwait(false);
                }
                else
                {
                    string directory = await host.CreateDirectoryAsync(run.ReleaseId, "withdraw", token).ConfigureAwait(false);
                    try
                    {
                        check = await _Commands.RunAsync(run, host, CheckRunTypeEnum.Rollback, "Withdraw " + package, new ReleaseHostCommand
                        {
                            Command = RegistryKindRules.Fill(template, registry, package, run.ApprovedVersion!, null), Directory = directory, Registry = registry, ForPush = true, Key = key, RunId = run.ReleaseId
                        }, token).ConfigureAwait(false);
                    }
                    finally
                    {
                        await RemoveAsync(host, directory).ConfigureAwait(false);
                    }
                }

                if (check.Status != CheckRunStatusEnum.Passed)
                {
                    if (key != null && SaysRefused(check.Output)) await _Registries.RecordKeyUseAsync(registry, false, "The registry refused the key while " + what + " was withdrawn.", token).ConfigureAwait(false);
                    throw new ReleaseStoppedException(what + " could not be withdrawn (check " + check.Id + "): " + ReleaseCommands.Tail(check));
                }

                done.Add(what + ": done (" + rule.WithdrawalAct + ").");
            }

            return done;
        }

        #endregion

        #region Private-Methods

        private async Task<ReleaseKey?> KeyAsync(ReleaseRun run, PackageRegistry registry, string runId, ReleaseRun? publisher, CancellationToken token)
        {
            if (registry.SecretId == null) return null;
            // A key on a Harbor is used there, and only its name is read here.
            if (run.HarborId != null) return new ReleaseKey(await _Keys.ReferAsync(registry, run.HarborId, runId, publisher, token).ConfigureAwait(false));
            SecretResolution resolution = await _Keys.ResolveAsync(registry, runId, publisher, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The key of " + registry.Name + " for release " + run.ReleaseId + " could not be read: " + resolution.Message);
            return new ReleaseKey(resolution.Value);
        }

        private async Task<CheckRun> PushImageAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, byte[] data, string? key)
        {
            DateTime started = DateTime.UtcNow;
            string what = "push " + intent.Package + ":" + intent.Version;
            try
            {
                OciLayout layout = ReleaseArtifactDigests.ReadLayout(data);
                await new OciRegistryClient(_Http, registry, intent.Package, key).PushAsync(layout, intent.Version, async platform =>
                {
                    await _Intents.PartPushedAsync(intent, platform.Name, CancellationToken.None).ConfigureAwait(false);
                    CrashPoints.Hit(CrashPointNames.PublishPartPushed);
                }, CancellationToken.None).ConfigureAwait(false);
                return await _Commands.RecordAsync(run, CheckRunTypeEnum.PublishArtifact, "Publish " + intent.Package, what, null, 0, "Pushed " + layout.RootDigest + (layout.Platforms.Count == 0 ? "" : " with " + String.Join(", ", layout.Platforms.Select(p => p.Name))) + ".", started).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is InvalidDataException || ex is TaskCanceledException || ex is IOException)
            {
                string status = ex is HttpRequestException http && http.StatusCode.HasValue ? " (" + (int)http.StatusCode.Value + ")" : "";
                return await _Commands.RecordAsync(run, CheckRunTypeEnum.PublishArtifact, "Publish " + intent.Package, what, null, 1, ex.Message + status, started).ConfigureAwait(false);
            }
        }

        private async Task<CheckRun> PushFilesAsync(ReleaseRun run, IReleaseHost host, PackageRegistry registry, PublishIntent intent, List<ReleasePackage> packages, List<byte[]> files, ReleaseKey? key)
        {
            string directory = await host.CreateDirectoryAsync(run.ReleaseId, "push").ConfigureAwait(false);
            try
            {
                List<PublishStep> steps = PublishWorkspace.Plan(run, registry, new List<PublishIntent> { intent }, null, await TagAsync(run).ConfigureAwait(false), host.Windows);
                await PublishWorkspace.WriteAsync(directory, registry, steps, step => Task.FromResult(files[packages.FindIndex(p => p.FileName == step.FileName)])).ConfigureAwait(false);
                CheckRun? last = null;
                foreach (PublishStep step in steps)
                {
                    last = await _Commands.RunAsync(run, host, CheckRunTypeEnum.PublishArtifact, "Publish " + step.FileName, new ReleaseHostCommand { Command = (host.Windows ? ".\\" : "./") + step.Script, Directory = directory, Registry = registry, ForPush = true, Key = key, RunId = intent.MissionId ?? run.ReleaseId }).ConfigureAwait(false);
                    if (last.Status != CheckRunStatusEnum.Passed) return last;
                    await _Intents.PartPushedAsync(intent, step.FileName).ConfigureAwait(false);
                }

                return last ?? throw new InvalidOperationException("The intent " + intent.Id + " has no file.");
            }
            finally
            {
                await RemoveAsync(host, directory).ConfigureAwait(false);
            }
        }

        private static async Task RemoveAsync(IReleaseHost host, string directory)
        {
            try { await host.RemoveDirectoryAsync(directory, CancellationToken.None).ConfigureAwait(false); }
            catch (ReleaseHostAwayException)
            {
                // It is emptied when the step runs again.
            }
        }

        private async Task<string> TagAsync(ReleaseRun run)
        {
            return (await _Database.Releases.ReadAsync(run.ReleaseId).ConfigureAwait(false))?.TagName ?? "v" + run.ApprovedVersion;
        }

        private async Task<HarborReleaseOutput> DeleteTagAsync(PackageRegistry registry, string package, string version, string? key, CancellationToken token)
        {
            RegistryResponse answer = await new OciRegistryClient(_Http, registry, package, key).DeleteTagAsync(version, token).ConfigureAwait(false);
            return new HarborReleaseOutput { Name = package, ExitCode = answer.Success || answer.Status == 404 ? 0 : 1, StandardOutput = "The registry answered " + answer.Status + "." };
        }

        private static string PushIdOf(PublishIntent intent)
        {
            return intent.Id + ":" + intent.Attempts;
        }

        private async Task<HarborReleaseRequest> StageOnHarborAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, List<ReleasePackage> packages, List<byte[]> files, IReleaseHost host, ReleaseKey? key, string missionId, CancellationToken token)
        {
            string directory = await host.CreateDirectoryAsync(run.ReleaseId, "push-" + intent.Id, token).ConfigureAwait(false);
            List<PublishStep> steps = PublishWorkspace.Plan(run, registry, new List<PublishIntent> { intent }, null, await TagAsync(run).ConfigureAwait(false), host.Windows);
            foreach (PublishStep step in steps) await host.WriteAsync(directory, step.FileName, files[packages.FindIndex(p => p.FileName == step.FileName)], token).ConfigureAwait(false);
            return new HarborReleaseRequest { ReleaseId = run.ReleaseId, RunId = missionId, Directory = directory, Registry = registry, ForPush = true, Secret = key?.Held, Package = intent.Package, Version = intent.Version, Steps = steps };
        }

        // Without an answer the push may have happened, so the intent stays as it is and the Harbor is asked before another one.
        private async Task<CheckRun> PushOnHarborAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, HarborReleaseHost harbor, HarborReleaseRequest push)
        {
            DateTime started = DateTime.UtcNow;
            push.PushId = PushIdOf(intent);
            HarborReleaseResult result = await harbor.PushAsync(push).ConfigureAwait(false);
            if (result.Error != null)
            {
                await _Intents.NeverBeganAsync(intent).ConfigureAwait(false);
                throw new ReleaseBlockedException(result.KeyProblem ? ReleaseConditionEnum.RegistryUsable : ReleaseConditionEnum.PublishingHost, "The Harbor did not begin the push of " + intent.Package + " " + intent.Version + ": " + result.Error);
            }

            foreach (string part in result.Pushes.SelectMany(p => p.Parts)) await _Intents.PartPushedAsync(intent, part).ConfigureAwait(false);
            bool succeeded = result.Pushes.Any(p => p.PushId == push.PushId && p.State == HarborPushStateEnum.Succeeded);
            string output = String.Join("\n", result.Outputs.Select(o => ReleaseCommands.OutputOf(new HostCommandResult { ExitCode = o.ExitCode, StandardOutput = o.StandardOutput, StandardError = o.StandardError, TimedOut = o.TimedOut })));
            return await _Commands.RecordAsync(run, CheckRunTypeEnum.PublishArtifact, "Publish " + intent.Package, "push " + intent.Package + " " + intent.Version, push.Directory, succeeded ? 0 : 1, output.Length == 0 ? "The Harbor began this push before." : output, started).ConfigureAwait(false);
        }

        #endregion
    }
}
