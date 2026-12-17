namespace Armada.Server.Responses
{
    using Armada.Core.Enums;

    /// <summary>
    /// Result of one doctor check.
    /// </summary>
    public class DoctorCheckResult
    {
        /// <summary>
        /// Name of the check.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Pass, Warn or Fail.
        /// </summary>
        public DoctorCheckStatusEnum Status { get; set; }

        /// <summary>
        /// What was found.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
