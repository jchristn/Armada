namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using Armada.Core.Models;

    /// <summary>
    /// Writes agent acts as CSV (RFC 4180, with a header row).
    /// </summary>
    public static class AgentActCsv
    {
        private static readonly string[] _Header = new[]
        {
            "Id", "CreatedUtc", "TenantId", "EmployeeId", "PeerId", "UserId", "RunTokenId", "TurnId", "MissionId", "LineageId", "Tool", "ReadOnly",
            "Decision", "AuthorityItemId", "ProposalId", "Result", "ErrorCode", "SubjectId", "DurationMs", "Summary"
        };

        /// <summary>
        /// Write acts.
        /// </summary>
        /// <param name="acts">The acts.</param>
        /// <returns>The CSV text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="acts"/> is null.</exception>
        public static string Write(IEnumerable<AgentAct> acts)
        {
            ArgumentNullException.ThrowIfNull(acts);
            StringBuilder csv = new StringBuilder();
            Row(csv, _Header);
            foreach (AgentAct act in acts)
            {
                Row(csv, new[]
                {
                    act.Id, act.CreatedUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture), act.TenantId, act.EmployeeId, act.PeerId, act.UserId, act.RunTokenId,
                    act.TurnId, act.MissionId, act.LineageId, act.Tool, act.ReadOnly ? "true" : "false", act.Decision.ToString(), act.AuthorityItemId, act.ProposalId,
                    act.Result.ToString(), act.ErrorCode, act.SubjectId, act.DurationMs?.ToString(CultureInfo.InvariantCulture), act.Summary
                });
            }

            return csv.ToString();
        }

        private static void Row(StringBuilder csv, IReadOnlyList<string?> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0) csv.Append(',');
                string value = values[i] ?? String.Empty;
                // An agent chose some of these words. A spreadsheet runs a cell that starts with one of these characters.
                if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
                if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0) value = "\"" + value.Replace("\"", "\"\"") + "\"";
                csv.Append(value);
            }

            csv.Append("\r\n");
        }
    }
}
