namespace Armada.Core.Models
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// Range and filters of an Insights view.
    /// </summary>
    public class InsightsQuery
    {
        /// <summary>
        /// The most rows of a table that one answer holds.
        /// </summary>
        public const int MaxLimit = 500;

        /// <summary>
        /// Days up to today, such as "7d", "4w" or "90d". 7d by default. From and To win over it.
        /// </summary>
        public string? Range { get; set; } = null;

        /// <summary>First day, yyyy-MM-dd in the tenant time zone.</summary>
        public string? From { get; set; } = null;

        /// <summary>Last day, included. Today when only From is given.</summary>
        public string? To { get; set; } = null;

        /// <summary>How trends are cut. By default days up to 31 days, weeks up to 26 weeks, and months beyond.</summary>
        public InsightBucketEnum? Bucket { get; set; } = null;

        /// <summary>Only the organization of this root executive. "direct" is the work with no executive.</summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>Only this employee and everyone below it, as the tree stood on each day.</summary>
        public string? SubtreeId { get; set; } = null;

        /// <summary>Only this employee.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Only this duty.</summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>Only this captain.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>Only this runtime login.</summary>
        public string? LoginId { get; set; } = null;

        /// <summary>Only this vessel.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Only this table of the view, such as "by_employee".</summary>
        public string? Table { get; set; } = null;

        /// <summary>IANA time zone of the attention heatmap: the viewer's. The tenant's by default.</summary>
        public string? ViewerTimeZone { get; set; } = null;

        /// <summary>Rows per table, 1 to 500; 50 by default. Dropped says how many more there are. A trend is never cut.</summary>
        public int Limit
        {
            get => _Limit;
            set => _Limit = Math.Clamp(value, 1, MaxLimit);
        }

        // An export holds whole tables, up to this many rows.
        internal const int ExportLimit = 10000;

        internal int Rows => Export ? ExportLimit : _Limit;

        internal bool Export { get; set; } = false;

        private int _Limit = 50;

        /// <summary>
        /// Read the query string.
        /// </summary>
        /// <param name="read">Reads a query value by name.</param>
        /// <returns>The query.</returns>
        /// <exception cref="ArgumentNullException">Thrown when read is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is not valid.</exception>
        public static InsightsQuery FromQuerystring(Func<string, string?> read)
        {
            ArgumentNullException.ThrowIfNull(read);
            InsightsQuery query = new InsightsQuery
            {
                Range = Text(read("range")), From = Text(read("from")), To = Text(read("to")), ExecutiveId = Text(read("executiveId")), SubtreeId = Text(read("subtreeId")), EmployeeId = Text(read("employeeId")),
                CaptainId = Text(read("captainId")), LoginId = Text(read("loginId")), VesselId = Text(read("vesselId")), Table = Text(read("table")), ViewerTimeZone = Text(read("viewerTimeZone")),
                Bucket = Parse<InsightBucketEnum>("bucket", read("bucket")), Duty = Parse<DutyEnum>("duty", read("duty"))
            };
            string? limit = Text(read("limit"));
            if (limit != null)
            {
                if (!Int32.TryParse(limit, NumberStyles.None, CultureInfo.InvariantCulture, out int rows) || rows < 1 || rows > MaxLimit) throw new ArgumentException("limit is a number from 1 to " + MaxLimit.ToString(CultureInfo.InvariantCulture) + ".");
                query.Limit = rows;
            }

            return query;
        }

        private static string? Text(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static T? Parse<T>(string name, string? value) where T : struct, Enum
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return EnumNames.TryParse(value.Trim(), true, out T parsed) ? parsed : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }
    }
}
