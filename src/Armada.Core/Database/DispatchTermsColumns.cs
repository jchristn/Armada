namespace Armada.Core.Database
{
    using System.Data.Common;
    using Armada.Core.Models;

    /// <summary>
    /// The columns of the terms that work was dispatched under. They are written when the row is inserted, and afterward only
    /// by <see cref="DispatchTermsMethods"/>, so saving a mission that was read earlier never undoes a hold or a release.
    /// </summary>
    internal static class DispatchTermsColumns
    {
        internal static void Add(DbCommand command, string? requestedByEmployeeId, string? allowedCaptainSetId, bool landingHeld)
        {
            CaptainTargetColumns.Add(command, "@requested_by_employee_id", requestedByEmployeeId);
            CaptainTargetColumns.Add(command, "@allowed_captain_set_id", allowedCaptainSetId);
            CaptainTargetColumns.Add(command, "@landing_held", landingHeld ? 1 : 0);
        }

        internal static void ReadMission(DbDataReader reader, Mission mission)
        {
            mission.RequestedByEmployeeId = CaptainTargetColumns.Text(reader, "requested_by_employee_id");
            mission.AllowedCaptainSetId = CaptainTargetColumns.Text(reader, "allowed_captain_set_id");
            mission.LandingHeld = (CaptainTargetColumns.Integer(reader, "landing_held") ?? 0) != 0;
            mission.LandingReleasedUtc = StageTimeColumns.Date(reader, "landing_released_utc");
            mission.LandingProposedUtc = StageTimeColumns.Date(reader, "landing_proposed_utc");
            mission.LandingReleasedBy = CaptainTargetColumns.Text(reader, "landing_released_by");
        }

        internal static void ReadVoyage(DbDataReader reader, Voyage voyage)
        {
            voyage.RequestedByEmployeeId = CaptainTargetColumns.Text(reader, "requested_by_employee_id");
            voyage.AllowedCaptainSetId = CaptainTargetColumns.Text(reader, "allowed_captain_set_id");
            voyage.LandingHeld = (CaptainTargetColumns.Integer(reader, "landing_held") ?? 0) != 0;
        }
    }
}
