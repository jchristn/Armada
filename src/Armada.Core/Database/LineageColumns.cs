namespace Armada.Core.Database
{
    using System.Data.Common;
    using Armada.Core.Models;

    /// <summary>
    /// The columns that place a mission or a voyage in a lineage: lineage_id, hop and lineage_depth. They are written when
    /// the row is inserted and never updated.
    /// </summary>
    internal static class LineageColumns
    {
        internal static void Add(DbCommand command, string? lineageId, int hop, int depth)
        {
            CaptainTargetColumns.Add(command, "@lineage_id", lineageId);
            CaptainTargetColumns.Add(command, "@hop", hop);
            CaptainTargetColumns.Add(command, "@lineage_depth", depth);
        }

        internal static void ReadMission(DbDataReader reader, Mission mission)
        {
            mission.LineageId = CaptainTargetColumns.Text(reader, "lineage_id");
            mission.Hop = CaptainTargetColumns.Integer(reader, "hop") ?? 0;
            mission.LineageDepth = CaptainTargetColumns.Integer(reader, "lineage_depth") ?? 0;
        }

        internal static void ReadVoyage(DbDataReader reader, Voyage voyage)
        {
            voyage.LineageId = CaptainTargetColumns.Text(reader, "lineage_id");
            voyage.Hop = CaptainTargetColumns.Integer(reader, "hop") ?? 0;
            voyage.LineageDepth = CaptainTargetColumns.Integer(reader, "lineage_depth") ?? 0;
        }
    }
}
