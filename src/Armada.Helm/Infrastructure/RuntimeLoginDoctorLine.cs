namespace Armada.Helm.Infrastructure
{
    /// <summary>
    /// One line of the doctor's runtime login report.
    /// </summary>
    public sealed class RuntimeLoginDoctorLine
    {
        /// <summary>
        /// Severity.
        /// </summary>
        public RuntimeLoginDoctorLevelEnum Level { get; set; } = RuntimeLoginDoctorLevelEnum.Info;

        /// <summary>
        /// Indentation depth: 0 for a host and harness heading, 1 for a login, 2 for a detail.
        /// </summary>
        public int Depth { get; set; } = 0;

        /// <summary>
        /// Plain text (no markup).
        /// </summary>
        public string Text { get; set; } = "";
    }
}
