namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads what a release of a vessel would contain: the proposed number, the changes and the version locations (AG-8.10, AG-8.11).
    /// </summary>
    public sealed class ReleaseProposer
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ReleaseGit _Git;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="git">Git.</param>
        public ReleaseProposer(DatabaseDriver database, ReleaseGit git)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// How a vessel is released, with its version locations found when nobody set them.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="repository">Its repository, or null to look for nothing.</param>
        /// <param name="commit">Commit to look at, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The settings. Detected locations are not stored.</returns>
        public async Task<VesselReleaseSettings> SettingsAsync(Vessel vessel, ReleaseRepository? repository = null, string? commit = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            VesselReleaseSettings settings = await _Database.VesselReleaseSettings.ReadAsync(vessel.Id, token).ConfigureAwait(false)
                ?? new VesselReleaseSettings { VesselId = vessel.Id, TenantId = vessel.TenantId ?? "" };
            if (settings.Locations.Count == 0 && repository != null && commit != null)
                settings.Locations = await VersionLocationDetector.DetectAsync(await _Git.ListFilesAsync(repository, commit, token).ConfigureAwait(false), path => _Git.ReadFileAsync(repository, commit, path, token)).ConfigureAwait(false);
            return settings;
        }

        /// <summary>
        /// Propose a release of the newest commit of a vessel's default branch.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="settings">How it is released.</param>
        /// <param name="repository">Its repository, with the newest refs.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposal.</returns>
        public async Task<ReleaseProposal> ProposeAsync(Vessel vessel, VesselReleaseSettings settings, ReleaseRepository repository, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(settings);
            string commit = await _Git.TipAsync(repository, vessel, token).ConfigureAwait(false);
            string? tag = await _Git.LastTagAsync(repository, commit, settings.TagPattern, token).ConfigureAwait(false);
            List<ReleaseChange> changes = await _Git.ChangesAsync(repository, tag, commit, token).ConfigureAwait(false);
            ReleaseVersion? written = tag == null ? await WrittenAsync(settings, repository, commit, token).ConfigureAwait(false) : null;
            return ReleaseVersionAdvisor.Propose(tag, tag == null ? null : ReleaseGit.VersionOfTag(tag, settings.TagPattern), commit, changes, written);
        }

        /// <summary>
        /// The registries a vessel publishes to, in the order they are published: a GitHub release comes last, because it needs the tag.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registries that hold a package of the vessel.</returns>
        public async Task<List<PackageRegistry>> RegistriesAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            List<PackageRegistry> registries = await _Database.Registries.EnumerateForVesselAsync(tenantId, vesselId, token).ConfigureAwait(false);
            return registries.Where(r => r.Enabled && r.Packages.Any(p => p.VesselId == vesselId)).OrderBy(r => r.Kind == RegistryKindEnum.GitHubReleases ? 1 : 0).ThenBy(r => r.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// The tag of a version.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="version">Version.</param>
        /// <returns>The tag.</returns>
        public static string TagOf(VesselReleaseSettings settings, string version)
        {
            ArgumentNullException.ThrowIfNull(settings);
            return settings.TagPattern.Replace("{version}", RegistryKindRules.Plain(version, "version"), StringComparison.Ordinal);
        }

        /// <summary>
        /// Release notes from the changes.
        /// </summary>
        /// <param name="changes">Changes.</param>
        /// <returns>Markdown.</returns>
        public static string NotesOf(IEnumerable<ReleaseChange> changes)
        {
            ArgumentNullException.ThrowIfNull(changes);
            List<string> lines = new List<string>();
            foreach (IGrouping<ReleaseApprovalLineKindEnum, ReleaseChange> group in changes.GroupBy(c => c.Kind).OrderBy(g => g.Key))
            {
                string heading = group.Key == ReleaseApprovalLineKindEnum.Breaking ? "Breaking changes" : group.Key == ReleaseApprovalLineKindEnum.Feature ? "Features" : group.Key == ReleaseApprovalLineKindEnum.Fix ? "Fixes" : "Other changes";
                lines.Add((lines.Count == 0 ? "" : "\n") + "## " + heading + "\n");
                lines.AddRange(group.Take(100).Select(c => "- " + c.Subject));
            }

            return String.Join("\n", lines);
        }

        #endregion

        #region Private-Methods

        private async Task<ReleaseVersion?> WrittenAsync(VesselReleaseSettings settings, ReleaseRepository repository, string commit, CancellationToken token)
        {
            ReleaseVersion? highest = null;
            foreach (VersionLocation location in settings.Locations)
            {
                string? text = await _Git.ReadFileAsync(repository, commit, location.Path, token).ConfigureAwait(false);
                if (!ReleaseVersion.TryParse(VersionGuard.Read(location, text) ?? "", out ReleaseVersion? found) || found!.ToString() == "0.0.0") continue;
                if (highest == null || found.CompareTo(highest) > 0) highest = found;
            }

            return highest;
        }

        #endregion
    }
}
