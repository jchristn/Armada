namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// What <c>armada doctor --json</c> prints: the rows the terminal shows, without markup.
    /// </summary>
    public sealed class DoctorReport
    {
        /// <summary>
        /// Failures, which decide the exit code.
        /// </summary>
        public int Issues { get; set; } = 0;

        /// <summary>
        /// Rows that warn.
        /// </summary>
        public int Warnings
        {
            get { return Rows.Count(r => r.Status == DoctorCheckStatusEnum.Warn); }
        }

        /// <summary>
        /// The last line of the terminal output.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// The rows, in the order they were checked.
        /// </summary>
        public List<DoctorReportRow> Rows { get; } = new List<DoctorReportRow>();

        /// <summary>
        /// What was looked at but not judged, and checks that were skipped.
        /// </summary>
        public List<string> Notes { get; } = new List<string>();

        internal void Add(DoctorCheckStatusEnum status, string text)
        {
            Rows.Add(new DoctorReportRow { Status = status, Text = text.Trim() });
        }

        internal void AddDetail(string text)
        {
            string line = text.Trim();
            if (line.Length == 0) return;
            if (line.StartsWith("INFO", StringComparison.Ordinal) || line.StartsWith("SKIP", StringComparison.Ordinal)) Notes.Add(line.Substring(4).Trim());
            else if (Rows.Count > 0) Rows[Rows.Count - 1].Details.Add(line);
        }
    }
}
