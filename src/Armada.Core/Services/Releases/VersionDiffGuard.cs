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
    /// Looks for a version that work changed outside a release (AG-8.11). The number of a release is a person's decision, so work
    /// that writes one is stopped, unless a person approved that number for its objective.
    /// </summary>
    public sealed class VersionDiffGuard
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        public VersionDiffGuard(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The version locations that a mission's change touches without approval.
        /// </summary>
        /// <param name="mission">Mission, with its diff.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings. Empty for a vessel whose versions are not guarded.</returns>
        public async Task<List<BoundaryFinding>> ScanAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<BoundaryFinding> findings = new List<BoundaryFinding>();
            if (String.IsNullOrEmpty(mission.VesselId) || String.IsNullOrEmpty(mission.DiffSnapshot)) return findings;
            VesselReleaseSettings? settings = await _Database.VesselReleaseSettings.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            if (settings == null || !settings.GuardVersions || settings.Locations.Count == 0) return findings;

            string[] lines = mission.DiffSnapshot.Split('\n');
            List<UnifiedDiffFile> files = UnifiedDiffParser.Parse(mission.DiffSnapshot, out List<UnifiedDiffLineKindEnum> kinds);
            List<string>? allowed = null;
            foreach (VersionLocation location in settings.Locations)
            {
                int index = files.FindIndex(f => f.Paths.Contains(location.Path, StringComparer.Ordinal));
                if (index < 0) continue;
                int start = files[index].StartLineIndex;
                int end = index + 1 < files.Count ? files[index + 1].StartLineIndex : Math.Min(lines.Length, kinds.Count);
                string before = Side(lines, kinds, start, end, UnifiedDiffLineKindEnum.Deleted);
                string after = Side(lines, kinds, start, end, UnifiedDiffLineKindEnum.Added);
                allowed ??= await AllowedAsync(mission, token).ConfigureAwait(false);
                if (VersionGuard.Unapproved(new[] { location }, _ => before, _ => after, allowed).Count > 0)
                    findings.Add(new BoundaryFinding("version", "the version changes outside a release; a person approves it for the objective or releases it", location.Path, null));
            }

            return findings;
        }

        private static string Side(string[] lines, List<UnifiedDiffLineKindEnum> kinds, int start, int end, UnifiedDiffLineKindEnum side)
        {
            return String.Join("\n", Enumerable.Range(start, Math.Max(0, end - start)).Where(i => kinds[i] == side || kinds[i] == UnifiedDiffLineKindEnum.Context).Select(i => lines[i].Length > 0 ? lines[i].Substring(1).TrimEnd('\r') : ""));
        }

        private async Task<List<string>> AllowedAsync(Mission mission, CancellationToken token)
        {
            List<string> ids = new List<string>();
            foreach (string id in new[] { mission.Id, mission.RescueOfMissionId, mission.ParentMissionId }.Where(i => !String.IsNullOrEmpty(i)).Select(i => i!))
                ids.AddRange(await ObjectivesAsync(new ObjectiveQuery { TenantId = mission.TenantId, MissionId = id }, token).ConfigureAwait(false));
            if (!String.IsNullOrEmpty(mission.VoyageId)) ids.AddRange(await ObjectivesAsync(new ObjectiveQuery { TenantId = mission.TenantId, VoyageId = mission.VoyageId }, token).ConfigureAwait(false));
            List<string> versions = new List<string>();
            // The missions of a release work on the commit that says the version a person approved for it.
            ReleaseRun? release = await _Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (release?.ApprovedVersion != null) versions.Add(release.ApprovedVersion);
            foreach (string id in ids.Distinct(StringComparer.Ordinal)) versions.AddRange((await _Database.VesselReleaseSettings.EnumerateObjectiveVersionsAsync(id, token).ConfigureAwait(false)).Select(a => a.Version));
            return versions;
        }

        private async Task<List<string>> ObjectivesAsync(ObjectiveQuery query, CancellationToken token)
        {
            query.MaxResults = 100;
            return (await _Database.Objectives.EnumeratePageAsync(query.TenantId, null, query, token).ConfigureAwait(false)).Objects.Select(o => o.Id).ToList();
        }
    }
}
