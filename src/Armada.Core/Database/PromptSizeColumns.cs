namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The stage prompt size columns on <c>missions</c> (migration 153, R17-5.6): read with every mission, written only by
    /// a targeted update so a full mission write from a stale copy cannot erase them. Stateless and thread safe.
    /// </summary>
    internal static class PromptSizeColumns
    {
        internal static void ReadMission(DbDataReader reader, Mission mission)
        {
            int? chars = CaptainTargetColumns.Integer(reader, "prompt_chars");
            mission.PromptChars = chars.HasValue && chars.Value >= 0 ? chars : null;
            string? tokens = CaptainTargetColumns.Text(reader, "prompt_tokens");
            mission.PromptTokens = tokens != null && Int64.TryParse(tokens, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed) && parsed >= 0 ? parsed : null;
        }

        internal static async Task<bool> RecordAsync(DbConnection connection, string missionId, int chars, long tokens, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE missions SET prompt_chars = @prompt_chars, prompt_tokens = @prompt_tokens WHERE id = @id;";
            CaptainTargetColumns.Add(command, "@prompt_chars", Math.Max(0, chars));
            CaptainTargetColumns.Add(command, "@prompt_tokens", Math.Max(0L, tokens));
            CaptainTargetColumns.Add(command, "@id", missionId);
            return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false) > 0;
        }
    }
}
