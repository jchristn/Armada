namespace Armada.Core.Models
{
    /// <summary>
    /// One completed stage attempt's duration, for a captain and a persona (R17-5.17).
    /// </summary>
    public sealed class StageDurationSample
    {
        /// <summary>Captain that ran the stage.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Persona of the stage.</summary>
        public string Persona { get; set; } = "";

        /// <summary>Duration in milliseconds.</summary>
        public long DurationMs { get; set; } = 0;
    }
}
