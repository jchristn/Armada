namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The filters of an employee's memory page (AG-5.1): those of <see cref="MemoryEnumerateRequest"/>, and whether to show
    /// what the employee reads besides the notes that belong to it.
    /// </summary>
    public class EmployeeMemoryEnumerateRequest : MemoryEnumerateRequest
    {
        /// <summary>
        /// Also the notes the employee reads: those below it, its managers' team notes and its organization's notes. Default
        /// false: only the notes that belong to it.
        /// </summary>
        public bool? Reads { get; set; } = null;

        /// <summary>
        /// Read the filters from a query string.
        /// </summary>
        /// <param name="queryGetter">Reads one query parameter.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        public void ApplyEmployeeMemoryQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyMemoryQuerystringOverrides(queryGetter);
            string? reads = queryGetter("reads");
            if (!String.IsNullOrEmpty(reads) && Boolean.TryParse(reads, out bool parsed)) Reads = parsed;
        }
    }
}
