namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Enumeration;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Builds, tests and packs an approved version (AG-8.10). Armada runs the vessel's own commands on a branch of the release, so
    /// the employee that publishes did not build. Nothing here is given a key. Running it again starts over.
    /// </summary>
    public sealed class ReleaseBuilder
    {
        #region Private-Members

        private readonly ArmadaSettings _Settings;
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
        /// <param name="settings">Settings.</param>
        /// <param name="git">Git.</param>
        /// <param name="commands">Runs and records commands.</param>
        /// <param name="profiles">Workflow profiles.</param>
        /// <param name="artifacts">Artifacts.</param>
        public ReleaseBuilder(ArmadaSettings settings, ReleaseGit git, ReleaseCommands commands, WorkflowProfileService profiles, ArtifactService artifacts)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Inspector = new ReleasePackageInspector(artifacts.FindSecret);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The directory of a release on this host.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="folder">Folder inside it.</param>
        /// <returns>The path.</returns>
        public string DirectoryOf(string releaseId, string folder)
        {
            return Path.Combine(_Settings.DataDirectory, "releases", releaseId, folder);
        }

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
            string clone = await _Git.RefreshAsync(vessel, token).ConfigureAwait(false);
            string directory = DirectoryOf(run.ReleaseId, "source");
            run.BranchName = "armada/release/" + run.ReleaseId;
            run.ReleaseCommit = null;
            run.VerifiedCommit = null;
            run.Packages = new List<ReleasePackage>();
            await _Git.CheckoutAsync(clone, directory, run.BranchName, run.BaseCommit ?? throw new InvalidOperationException("The release has no commit."), token).ConfigureAwait(false);
            List<CheckRun> checks = new List<CheckRun>();
            try
            {
                if (String.IsNullOrWhiteSpace(profile?.ReleaseVersioningCommand)) WriteVersion(directory, settings.Locations, version);
                else await StepAsync(run, checks, CheckRunTypeEnum.ReleaseVersioning, "Write the version", profile.ReleaseVersioningCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.ChangelogGenerationCommand)) await StepAsync(run, checks, CheckRunTypeEnum.Changelog, "Write the changelog", profile.ChangelogGenerationCommand, version, directory, token).ConfigureAwait(false);

                List<string> wrong = VersionGuard.Mismatches(settings.Locations, version, path => ReadText(directory, path));
                if (wrong.Count > 0) throw new ReleaseStoppedException("The version locations do not all say " + version + ". " + String.Join(" ", wrong), failed: true);
                run.ReleaseCommit = await _Git.CommitAsync(directory, "Release " + version, token).ConfigureAwait(false);

                if (!String.IsNullOrWhiteSpace(profile?.BuildCommand)) await StepAsync(run, checks, CheckRunTypeEnum.Build, "Build", profile.BuildCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.UnitTestCommand)) await StepAsync(run, checks, CheckRunTypeEnum.UnitTest, "Test", profile.UnitTestCommand, version, directory, token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(profile?.PackageCommand)) await StepAsync(run, checks, CheckRunTypeEnum.Package, "Package", profile.PackageCommand, version, directory, token).ConfigureAwait(false);
                await CollectAsync(run, owner, vessel, registries, directory, version, token).ConfigureAwait(false);
                return checks;
            }
            finally
            {
                // The branch keeps the commit, and the artifacts are stored.
                await _Git.RemoveAsync(clone, directory, CancellationToken.None).ConfigureAwait(false);
            }
        }

        #endregion

        #region Private-Methods

        private async Task StepAsync(ReleaseRun run, List<CheckRun> checks, CheckRunTypeEnum type, string label, string command, string version, string directory, CancellationToken token)
        {
            Dictionary<string, string> environment = new Dictionary<string, string> { ["ARMADA_RELEASE_VERSION"] = version };
            CheckRun check = await _Commands.RunAsync(run, type, label, ReleaseCommands.WithVersion(command, version), directory, environment, token).ConfigureAwait(false);
            checks.Add(check);
            if (check.Status != CheckRunStatusEnum.Passed) throw new ReleaseStoppedException(label + " failed with exit code " + check.ExitCode + " (check " + check.Id + "): " + ReleaseCommands.Tail(check), failed: true);
        }

        private static string? ReadText(string directory, string path)
        {
            string file = Path.Combine(directory, path);
            return Armada.Core.Services.ManagedPaths.IsStrictlyUnder(file, directory) && File.Exists(file) ? File.ReadAllText(file) : null;
        }

        private static void WriteVersion(string directory, List<VersionLocation> locations, string version)
        {
            foreach (VersionLocation location in locations)
            {
                string? text = ReadText(directory, location.Path);
                string? changed = text == null ? null : VersionGuard.Write(location, text, version);
                if (changed != null && changed != text) File.WriteAllText(Path.Combine(directory, location.Path), changed);
            }
        }

        private async Task CollectAsync(ReleaseRun run, AuthContext owner, Vessel vessel, List<PackageRegistry> registries, string directory, string version, CancellationToken token)
        {
            List<string> files = new FileSystemEnumerable<string>(directory, (ref FileSystemEntry e) => Path.GetRelativePath(directory, e.ToFullPath()).Replace('\\', '/'), new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint })
            {
                ShouldIncludePredicate = (ref FileSystemEntry e) => !e.IsDirectory,
                ShouldRecursePredicate = (ref FileSystemEntry e) => !e.FileName.SequenceEqual(".git") && !e.FileName.SequenceEqual("node_modules") && !e.FileName.SequenceEqual("obj")
            }.ToList();
            Dictionary<string, Artifact> stored = new Dictionary<string, Artifact>(StringComparer.Ordinal);
            foreach (PackageRegistry registry in registries)
            {
                RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                {
                    foreach (string file in Select(files, package.ArtifactPattern, rule, registry.Kind, package.Package, version))
                    {
                        byte[] data = await File.ReadAllBytesAsync(Path.Combine(directory, file), token).ConfigureAwait(false);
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
