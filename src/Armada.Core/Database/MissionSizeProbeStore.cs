namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads and writes <c>mission_size_probes</c> (migration 153) on an open connection of either provider. Evidence is
    /// stored one line per item. Stateless and thread safe.
    /// </summary>
    internal static class MissionSizeProbeStore
    {
        private const int _MaxEvidenceChars = 4000;

        private const string _Columns = "mission_id, size_class, recommended_cap, slice_cap, cap_source, named_files, new_files, covered_lines, "
            + "repository_files, recent_diff_lines, recent_diff_samples, evidence, probe_ms, cap_bounces, created_utc";

        internal static async Task UpsertAsync(DbConnection connection, bool isoText, SizeProbeResult probe, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO " + SliceSizingSchema.ProbesTable + " (" + _Columns + ") VALUES (@mission_id, @size_class, "
                + "@recommended_cap, @slice_cap, @cap_source, @named_files, @new_files, @covered_lines, @repository_files, @recent_diff_lines, "
                + "@recent_diff_samples, @evidence, @probe_ms, @cap_bounces, @created_utc) "
                + "ON CONFLICT (mission_id) DO UPDATE SET size_class = @size_class, recommended_cap = @recommended_cap, slice_cap = @slice_cap, "
                + "cap_source = @cap_source, named_files = @named_files, new_files = @new_files, covered_lines = @covered_lines, "
                + "repository_files = @repository_files, recent_diff_lines = @recent_diff_lines, recent_diff_samples = @recent_diff_samples, "
                + "evidence = @evidence, probe_ms = @probe_ms, cap_bounces = @cap_bounces;";
            CaptainTargetColumns.Add(command, "@mission_id", probe.MissionId);
            CaptainTargetColumns.Add(command, "@size_class", probe.SizeClass.ToString());
            CaptainTargetColumns.Add(command, "@recommended_cap", probe.RecommendedCap);
            CaptainTargetColumns.Add(command, "@slice_cap", probe.SliceCap.HasValue ? (object)probe.SliceCap.Value : null);
            CaptainTargetColumns.Add(command, "@cap_source", probe.CapSource.ToString());
            CaptainTargetColumns.Add(command, "@named_files", probe.NamedFiles);
            CaptainTargetColumns.Add(command, "@new_files", probe.NewFiles);
            CaptainTargetColumns.Add(command, "@covered_lines", probe.CoveredLines);
            CaptainTargetColumns.Add(command, "@repository_files", probe.RepositoryFiles);
            CaptainTargetColumns.Add(command, "@recent_diff_lines", probe.RecentDiffLines.HasValue ? (object)probe.RecentDiffLines.Value : null);
            CaptainTargetColumns.Add(command, "@recent_diff_samples", probe.RecentDiffSamples);
            CaptainTargetColumns.Add(command, "@evidence", JoinEvidence(probe.Evidence));
            CaptainTargetColumns.Add(command, "@probe_ms", probe.ProbeMs);
            CaptainTargetColumns.Add(command, "@cap_bounces", probe.CapBounces);
            DateTime created = DateTime.SpecifyKind(probe.CreatedUtc, DateTimeKind.Utc);
            CaptainTargetColumns.Add(command, "@created_utc", isoText ? Armada.Core.Database.Sqlite.SqliteDatabaseDriver.ToIso8601(created) : (object)DateTime.SpecifyKind(created, DateTimeKind.Unspecified));
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static async Task<SizeProbeResult?> ReadAsync(DbConnection connection, string missionId, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT " + _Columns + " FROM " + SliceSizingSchema.ProbesTable + " WHERE mission_id = @mission_id;";
            CaptainTargetColumns.Add(command, "@mission_id", missionId);
            using DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            if (!await reader.ReadAsync(token).ConfigureAwait(false)) return null;
            SizeProbeResult probe = new SizeProbeResult();
            probe.MissionId = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? missionId;
            probe.SizeClass = Enum.TryParse(Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture), true, out SizeClassEnum sizeClass) ? sizeClass : SizeClassEnum.Small;
            probe.RecommendedCap = ToInt(reader.GetValue(2));
            probe.SliceCap = reader.IsDBNull(3) ? null : ToInt(reader.GetValue(3));
            probe.CapSource = Enum.TryParse(Convert.ToString(reader.GetValue(4), CultureInfo.InvariantCulture), true, out SliceCapSourceEnum source) ? source : SliceCapSourceEnum.Probe;
            probe.NamedFiles = ToInt(reader.GetValue(5));
            probe.NewFiles = ToInt(reader.GetValue(6));
            probe.CoveredLines = ToInt(reader.GetValue(7));
            probe.RepositoryFiles = ToInt(reader.GetValue(8));
            probe.RecentDiffLines = reader.IsDBNull(9) ? null : ToInt(reader.GetValue(9));
            probe.RecentDiffSamples = ToInt(reader.GetValue(10));
            string? evidence = reader.IsDBNull(11) ? null : Convert.ToString(reader.GetValue(11), CultureInfo.InvariantCulture);
            probe.Evidence = String.IsNullOrEmpty(evidence) ? new List<string>() : evidence.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
            probe.ProbeMs = Convert.ToInt64(reader.GetValue(12), CultureInfo.InvariantCulture);
            probe.CapBounces = ToInt(reader.GetValue(13));
            object created = reader.GetValue(14);
            if (created is DateTime date) probe.CreatedUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc);
            else if (DateTime.TryParse(Convert.ToString(created, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)) probe.CreatedUtc = parsed;
            return probe;
        }

        private static int ToInt(object value)
        {
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static string? JoinEvidence(List<string>? evidence)
        {
            if (evidence == null || evidence.Count == 0) return null;
            string joined = String.Join("\n", evidence.Select(e => e.Replace('\n', ' ').Replace('\r', ' ')));
            return joined.Length > _MaxEvidenceChars ? joined.Substring(0, _MaxEvidenceChars) : joined;
        }
    }
}
