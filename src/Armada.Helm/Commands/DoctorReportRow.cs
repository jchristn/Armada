namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One row of <see cref="DoctorReport"/>.
    /// </summary>
    public sealed class DoctorReportRow
    {
        /// <summary>
        /// Whether the check passed.
        /// </summary>
        public DoctorCheckStatusEnum Status { get; set; } = DoctorCheckStatusEnum.Pass;

        /// <summary>
        /// What was found.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// The lines below it, such as a fix.
        /// </summary>
        public List<string> Details { get; set; } = new List<string>();
    }
}
