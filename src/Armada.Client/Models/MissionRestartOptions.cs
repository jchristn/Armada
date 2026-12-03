namespace Armada.Client.Models
{
    /// <summary>
    /// Optional changes a restart carries (POST /api/v1/missions/{id}/restart). A stage held over its time budget can get
    /// a longer budget or a captain (R17-6.4).
    /// </summary>
    public sealed class MissionRestartOptions
    {
        /// <summary>New title, or null to keep it.</summary>
        public string? Title { get; set; } = null;

        /// <summary>New description (instructions), or null to keep it.</summary>
        public string? Description { get; set; } = null;

        /// <summary>New stage budget in minutes (1 to 1440); it must exceed the time the stage already ran.</summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>Captain to run the stage; it becomes a strict Captain target.</summary>
        public string? RequestedCaptainId { get; set; } = null;
    }
}
