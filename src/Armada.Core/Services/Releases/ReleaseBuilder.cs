namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Enumeration;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Builds, tests and packs an approved version (AG-8.10). Armada runs the vessel's own commands on a branch of the release, so
    /// the employee that publishes did not build. Nothing here is given a key. Running it again starts over.
    /// </summary>
    public sealed class ReleaseBuilder
    {
        #region Public-Members

        /// <summary>
        /// Start of the name of every release branch. The release follows.
        /// </summary>
        public const string BranchPrefix = "armada/release/";

        /// <summary>
        /// Most files of one package that the brief of the Verify stage names.
        /// </summary>
        public const int MaxFilesListed = 200;

        #endregion

        #region Private-Members

        private readonly ReleaseGit _Git;
        private readonly ReleaseCommands _Commands;
        private readonly WorkflowProfileService _Profiles;
        private readonly ArtifactService _Artifacts;
        private readonly ReleasePackageInspector _Inspector;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="git">Git.</param>
        /// <param name="commands">Runs and records commands.</param>
        /// <param name="profiles">Workflow profiles.</param>
        /// <param name="artifacts">Artifacts.</param>
        public ReleaseBuilder(ReleaseGit git, ReleaseCommands commands, WorkflowProfileService profiles, ArtifactService artifacts)
        {
            _Git = git ?? throw new ArgumentNullException(nameof(git));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Inspector = new ReleasePackageInspector(artifacts.FindSecret);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the release. Sets its branch, commit and packages.
        /// </summary>
        /// <param name="run">The release, with its approved version.</param>
        /// <param name="vessel">The vessel.</param>
        /// <param name="settings">How the vessel is released.</param>
        /// <param name="registries">The registries it publishes to.</param>
        /// <param name="profileId">Workflow profile, or null for the vessel's.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The checks that ran.</returns>
        /// <exception cref="ReleaseStoppedException">Thrown when a command failed, a version location disagrees or a package is not what it should be.</exception>
        public async Task<List<CheckRun>> BuildAsync(ReleaseRun run, Vessel vessel, VesselReleaseSettings settings, List<PackageRegistry> registries, string? profileId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(registries);
            string version = run.ApprovedVersion ?? throw new InvalidOperationException("No version was approved.");
            AuthContext owner = new AuthContext { IsAuthenticated = true, TenantId = run.TenantId, UserId = run.UserId };
            WorkflowProfile? profile = await _Profiles.ResolveForVesselAsync(owner, vessel, profileId, token).ConfigureAwait(false);
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            IReleaseHost host = repository.Host;
            run.BranchName = BranchPrefix + run.ReleaseId;
            run.ReleaseCommit = null;
            run.VerifiedCommit = null;
            run.Packages = new List<ReleasePackage>();
            string directory = await _Git.CheckoutAsync(repository, run.ReleaseId, "source", run.BranchName, run.BaseCommit ?? throw new InvalidOperationException("The release has no commit."), token).ConfigureAwait(false);
            List<CheckRun> checks = new List<CheckRun>();
            try
            {
                if (String.IsNullOrWhiteSpace(profile?.ReleaseVersioningCommand)) await WriteVersionAsync(host, directory, settings.Locations, version, token).ConfigureAwait(false);
                else await StepAsync(run, host, checks, CheckRunTypeEnum.ReleaseVersioning, "Write the version", profile.ReleaseVersioningCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.ChangelogGenerationCommand)) await StepAsync(run, host, checks, CheckRunTypeEnum.Changelog, "Write the changelog", profile.ChangelogGenerationCommand, version, directory, token).ConfigureAwait(false);

                Dictionary<string, string?> texts = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (VersionLocation location in settings.Locations) texts[location.Path] = await ReadTextAsync(host, directory, location.Path, token).ConfigureAwait(false);
                List<string> wrong = VersionGuard.Mismatches(settings.Locations, version, path => texts.GetValueOrDefault(path));
                if (wrong.Count > 0) throw new ReleaseStoppedException("The version locations do not all say " + version + ". " + String.Join(" ", wrong), failed: true);
                run.ReleaseCommit = await _Git.CommitAsync(repository, directory, "Release " + version, token).ConfigureAwait(false);

                if (!String.IsNullOrWhiteSpace(profile?.BuildCommand)) await StepAsync(run, host, checks, CheckRunTypeEnum.Build, "Build", profile.BuildCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.UnitTestCommand)) await StepAsync(run, host, checks, CheckRunTypeEnum.UnitTest, "Test", profile.UnitTestCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.PackageCommand)) await StepAsync(run, host, checks, CheckRunTypeEnum.Package, "Package", profile.PackageCommand, version, directory, token).ConfigureAwait(false);
                await CollectAsync(run, host, owner, vessel, registries, directory, version, token).ConfigureAwait(false);
                return checks;
            }
            finally
            {
                // The branch keeps the commit, and the artifacts are stored.
                try { await _Git.RemoveAsync(repository, directory, CancellationToken.None).ConfigureAwait(false); }
                catch (ReleaseHostAwayException)
                {
                    // The next build makes the directory again, and stops what still runs in it.
                }
            }
        }

        /// <summary>
        /// What a built file holds, for whoever verifies it.
        /// </summary>
        /// <param name="artifact">The stored file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One line for each file in it, or an empty list when it is no archive.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public async Task<List<string>> ContentsAsync(Artifact artifact, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            return ReleasePackageInspector.Contents(await _Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false), MaxFilesListed);
        }

        #endregion

        #region Private-Methods

        private async Task StepAsync(ReleaseRun run, IReleaseHost host, List<CheckRun> checks, CheckRunTypeEnum type, string label, string command, string version, string directory, CancellationToken token)
        {
            Dictionary<string, string> environment = new Dictionary<string, string> { ["ARMADA_RELEASE_VERSION"] = version };
            CheckRun check = await _Commands.RunAsync(run, host, type, label, new ReleaseHostCommand { Command = ReleaseCommands.WithVersion(command, version), Directory = directory, Environment = environment }, token).ConfigureAwait(false);
            checks.Add(check);
            if (check.Status != CheckRunStatusEnum.Passed) throw new ReleaseStoppedException(label + " failed with exit code " + check.ExitCode + " (check " + check.Id + "): " + ReleaseCommands.Tail(check), failed: true);
        }

        private static async Task<string?> ReadTextAsync(IReleaseHost host, string directory, string path, CancellationToken token)
        {
            byte[]? data = await host.ReadAsync(directory, path, token).ConfigureAwait(false);
            if (data == null) return null;
            using StreamReader reader = new StreamReader(new MemoryStream(data));
            return await reader.ReadToEndAsync(token).ConfigureAwait(false);
        }

        private static async Task WriteVersionAsync(IReleaseHost host, string directory, List<VersionLocation> locations, string version, CancellationToken token)
        {
            foreach (VersionLocation location in locations)
            {
                string? text = await ReadTextAsync(host, directory, location.Path, token).ConfigureAwait(false);
                string? changed = text == null ? null : VersionGuard.Write(location, text, version);
                if (changed != null && changed != text) await host.WriteAsync(directory, location.Path, Encoding.UTF8.GetBytes(changed), token).ConfigureAwait(false);
            }
        }

        private async Task CollectAsync(ReleaseRun run, IReleaseHost host, AuthContext owner, Vessel vessel, List<PackageRegistry> registries, string directory, string version, CancellationToken token)
        {
            List<string> files = await host.ListAsync(directory, token).ConfigureAwait(false);
            Dictionary<string, Artifact> stored = new Dictionary<string, Artifact>(StringComparer.Ordinal);
            foreach (PackageRegistry registry in registries)
            {
                RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                {
                    foreach (string file in Select(files, package.ArtifactPattern, rule, registry.Kind, package.Package, version))
                    {
                        byte[] data = await host.ReadAsync(directory, file, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException(file + " is gone or leads out of the build directory.", failed: true);
                        List<string> problems = _Inspector.Problems(registry.Kind, package.Package, version, data);
                        if (problems.Count > 0) throw new ReleaseStoppedException(file + " cannot be released. " + String.Join(" ", problems), failed: true);
                        if (!stored.TryGetValue(file, out Artifact? artifact))
                        {
                            try
                            {
                                artifact = await _Artifacts.PutAsync(owner, new ArtifactPutRequest { Name = Path.GetFileName(file), ContentBase64 = Convert.ToBase64String(data) }, token).ConfigureAwait(false);
                            }
                            catch (Exception ex) when (ex is SecretContentRefusedException || ex is ArgumentException || ex is InvalidOperationException)
                            {
                                throw new ReleaseStoppedException(file + " could not be stored: " + ex.Message, failed: true);
                            }

                            stored[file] = artifact;
                        }

                        run.Packages.Add(new ReleasePackage
                        {
                            ReleaseId = run.ReleaseId, Ordinal = run.Packages.Count, RegistryId = registry.Id, Package = package.Package, FileName = Path.GetFileName(file), ArtifactId = artifact.Id, Sha256 = artifact.Sha256,
                            Digest = ReleaseArtifactDigests.Of(registry.Kind, data), SizeBytes = data.Length
                        });
                    }
                }
            }
        }

        private static List<string> Select(List<string> files, string pattern, RegistryKindRule rule, RegistryKindEnum kind, string package, string version)
        {
            bool wholePath = pattern.Contains('/');
            List<string> matched = files.Where(f => FileSystemName.MatchesSimpleExpression(pattern, wholePath ? f : f.Substring(f.LastIndexOf('/') + 1))).ToList();
            if (matched.Count == 0) throw new ReleaseStoppedException("Nothing that was built matches " + pattern + " for " + package + ". Check the package command and the artifact pattern of the registry.", failed: true);
            if (matched.Count == 1) return matched;

            // Old builds or several projects: the file name says which belongs to this version.
            string normalized = RegistryKindRules.NormalizeVersion(kind, version);
            List<string> named = matched.Where(f => f.Contains(version, StringComparison.OrdinalIgnoreCase) || f.Contains(normalized, StringComparison.OrdinalIgnoreCase)).ToList();
            if (named.Count == 1 || named.Count > 1 && rule.ManyFiles)
            {
                if (named.Select(Path.GetFileName).Distinct(StringComparer.OrdinalIgnoreCase).Count() == named.Count) return named.OrderBy(f => f, StringComparer.Ordinal).ToList();
            }

            throw new ReleaseStoppedException(matched.Count + " files match " + pattern + " for " + package + " and it takes one: " + String.Join(", ", matched.Take(5)) + ". Make the artifact pattern narrower.", failed: true);
        }

        #endregion
    }
}
