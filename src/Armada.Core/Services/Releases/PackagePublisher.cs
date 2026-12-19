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
    using Armada.Core.Models;

    /// <summary>
    /// Acts at registries with a key that no captain holds: a brokered push (AG-8.12), the install that proves a release, and a
    /// withdrawal a person approved (AG-8.15).
    /// </summary>
    public sealed class PackagePublisher
    {
        #region Private-Members

        private static readonly Regex _Refused = new Regex(@"\b(401|403|ENEEDAUTH|E401|E403|unauthori[sz]ed|forbidden|authentication (?:required|failed)|invalid (?:api key|token|credentials))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly DatabaseDriver _Database;
        private readonly ReleasePreconditions _Preconditions;
        private readonly PublishIntentService _Intents;
        private readonly RegistryService _Registries;
        private readonly RegistryHttp _Http;
        private readonly ArtifactService _Artifacts;
        private readonly ReleaseBuilder _Builder;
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
        /// <param name="builder">Names the directories of releases.</param>
        /// <param name="commands">Runs and records commands.</param>
        /// <param name="keys">Keys of registries.</param>
        public PackagePublisher(DatabaseDriver database, ReleasePreconditions preconditions, PublishIntentService intents, RegistryService registries, RegistryHttp http, ArtifactService artifacts, ReleaseBuilder builder, ReleaseCommands commands, IReleaseKeys keys)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Preconditions = preconditions ?? throw new ArgumentNullException(nameof(preconditions));
            _Intents = intents ?? throw new ArgumentNullException(nameof(intents));
            _Registries = registries ?? throw new ArgumentNullException(nameof(registries));
            _Http = http ?? throw new ArgumentNullException(nameof(http));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Builder = builder ?? throw new ArgumentNullException(nameof(builder));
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
            string? key = await KeyAsync(run, registry, missionId, run, token).ConfigureAwait(false);
            List<ReleasePackage> packages = run.Packages.Where(p => p.PublishIntentId == intent.Id).OrderBy(p => p.Ordinal).ToList();
            List<byte[]> files = new List<byte[]>();
            foreach (ReleasePackage package in packages)
            {
                Artifact artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId!, token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + package.FileName + " is gone.");
                byte[] data = await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false);
                if (ReleaseArtifactDigests.Sha256(data) != package.Sha256) throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + package.FileName + " is not the one that was verified.");
                files.Add(data);
            }

            if (!await _Intents.TryStartPushAsync(intent, missionId, token).ConfigureAwait(false))
                throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "A push of " + intent.Package + " " + intent.Version + " began already. Nothing is pushed twice: Armada asks the registry first.");
            CrashPoints.Hit(CrashPointNames.PublishPushStarted);
            await LineageTrace.EnsureAsync(_Database, run.LineageId, CancellationToken.None).ConfigureAwait(false);
            using IDisposable logScope = RunLogScope.Push(new RunWork { LineageId = run.LineageId, EmployeeId = run.EmployeeId, MissionId = missionId, Duty = DutyEnum.Release });
            using System.Diagnostics.Activity? span = PublishTelemetry.StartSpan("push", run.LineageId, run.ReleaseId, registry.Name, intent.Package);

            long started = System.Diagnostics.Stopwatch.GetTimestamp();

            // From here on the push runs to its end. A caller that hangs up does not stop it in the middle.
            CheckRun check = registry.Kind == RegistryKindEnum.Oci ? await PushImageAsync(run, registry, intent, files[0], key).ConfigureAwait(false) : await PushFilesAsync(run, registry, intent, packages, files, key).ConfigureAwait(false);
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
            string directory = Fresh(run, "dry-run");
            try
            {
                Artifact artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId!, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException("The stored file " + package.FileName + " is gone.", failed: true);
                await File.WriteAllBytesAsync(Path.Combine(directory, package.FileName), await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false), token).ConfigureAwait(false);
                Dictionary<string, string> environment = PublishWorkspace.WriteHome(directory, registry, true);
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                CheckRun check = await _Commands.RunAsync(run, CheckRunTypeEnum.PublishArtifact, "Dry run of " + package.Package, RegistryKindRules.Fill(template, registry, package.Package, run.ApprovedVersion!, package.FileName), directory, environment, token).ConfigureAwait(false);
                PublishTelemetry.Attempted(registry.Kind, check.Status == CheckRunStatusEnum.Passed ? PublishAttemptOutcomeEnum.DryRun : PublishAttemptOutcomeEnum.Failed, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds);
                return check;
            }
            finally
            {
                Remove(directory);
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
            string directory = Fresh(run, "install");
            try
            {
                foreach (PackageRegistry registry in registries)
                {
                    foreach (string package in run.Packages.Where(p => p.RegistryId == registry.Id).Select(p => p.Package).Distinct(StringComparer.Ordinal))
                    {
                        string? template = registry.Packages.FirstOrDefault(p => p.VesselId == run.VesselId && p.Package == package)?.InstallCommand ?? RegistryKindRules.For(registry.Kind).InstallCommand;
                        if (template == null) continue;
                        Dictionary<string, string> environment = PublishWorkspace.WriteHome(directory, registry, false);
                        RegistryProbeResult asked = await _Registries.ProbeAsync(registry, package, run.ApprovedVersion!, run.ReleaseId, token).ConfigureAwait(false);
                        if (asked.UsedCredential && await KeyAsync(run, registry, run.ReleaseId, null, token).ConfigureAwait(false) is string key) environment[RegistryKindRules.For(registry.Kind).KeyVariable] = key;
                        CheckRun check = await _Commands.RunAsync(run, CheckRunTypeEnum.SmokeTest, "Install " + package, RegistryKindRules.Fill(template, registry, package, run.ApprovedVersion!, null, false), directory, environment, token).ConfigureAwait(false);
                        checks.Add(check);
                        if (check.Status != CheckRunStatusEnum.Passed) return checks;
                    }
                }

                if (!String.IsNullOrWhiteSpace(smokeCommand))
                    checks.Add(await _Commands.RunAsync(run, CheckRunTypeEnum.SmokeTest, "Smoke test", ReleaseCommands.WithVersion(smokeCommand, run.ApprovedVersion!), directory, null, token).ConfigureAwait(false));
                return checks;
            }
            finally
            {
                Remove(directory);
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

                string? key = await KeyAsync(run, registry, run.ReleaseId, null, token).ConfigureAwait(false);
                DateTime started = DateTime.UtcNow;
                CheckRun check;
                if (template == null)
                {
                    RegistryResponse answer = await new OciRegistryClient(_Http, registry, package, key).DeleteTagAsync(run.ApprovedVersion!, token).ConfigureAwait(false);
                    check = await _Commands.RecordAsync(run, CheckRunTypeEnum.Rollback, "Withdraw " + package, "delete the tag " + run.ApprovedVersion, null, answer.Success || answer.Status == 404 ? 0 : 1, "The registry answered " + answer.Status + ".", started, token).ConfigureAwait(false);
                }
                else
                {
                    string directory = Fresh(run, "withdraw");
                    try
                    {
                        Dictionary<string, string> environment = PublishWorkspace.WriteHome(directory, registry, true);
                        if (key != null) environment[rule.KeyVariable] = key;
                        check = await _Commands.RunAsync(run, CheckRunTypeEnum.Rollback, "Withdraw " + package, RegistryKindRules.Fill(template, registry, package, run.ApprovedVersion!, null), directory, environment, token).ConfigureAwait(false);
                    }
                    finally
                    {
                        Remove(directory);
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

        private async Task<string?> KeyAsync(ReleaseRun run, PackageRegistry registry, string runId, ReleaseRun? publisher, CancellationToken token)
        {
            if (registry.SecretId == null) return null;
            SecretResolution resolution = await _Keys.ResolveAsync(registry, runId, publisher, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The key of " + registry.Name + " for release " + run.ReleaseId + " could not be read: " + resolution.Message);
            return resolution.Value;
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

        private async Task<CheckRun> PushFilesAsync(ReleaseRun run, PackageRegistry registry, PublishIntent intent, List<ReleasePackage> packages, List<byte[]> files, string? key)
        {
            string directory = Fresh(run, "push");
            try
            {
                Release? release = await _Database.Releases.ReadAsync(run.ReleaseId).ConfigureAwait(false);
                List<PublishStep> steps = PublishWorkspace.Plan(run, registry, new List<PublishIntent> { intent }, null, release?.TagName ?? "v" + run.ApprovedVersion);
                await PublishWorkspace.WriteAsync(directory, registry, steps, step => Task.FromResult(files[packages.FindIndex(p => p.FileName == step.FileName)])).ConfigureAwait(false);
                Dictionary<string, string> environment = new Dictionary<string, string>();
                if (key != null) environment[RegistryKindRules.For(registry.Kind).KeyVariable] = key;
                CheckRun? last = null;
                foreach (PublishStep step in steps)
                {
                    last = await _Commands.RunAsync(run, CheckRunTypeEnum.PublishArtifact, "Publish " + step.FileName, (OperatingSystem.IsWindows() ? ".\\" : "./") + step.Script, directory, environment).ConfigureAwait(false);
                    if (last.Status != CheckRunStatusEnum.Passed) return last;
                    await _Intents.PartPushedAsync(intent, step.FileName).ConfigureAwait(false);
                }

                return last ?? throw new InvalidOperationException("The intent " + intent.Id + " has no file.");
            }
            finally
            {
                Remove(directory);
            }
        }

        private string Fresh(ReleaseRun run, string folder)
        {
            string directory = _Builder.DirectoryOf(run.ReleaseId, folder);
            Remove(directory);
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void Remove(string directory)
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        #endregion
    }
}
