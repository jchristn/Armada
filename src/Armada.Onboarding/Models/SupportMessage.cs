namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A message on a support case.
    /// </summary>
    public class SupportMessage
    {
        /// <summary>
        /// Identifier (sum_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Case id.
        /// </summary>
        public string CaseId { get; set; } = "";

        /// <summary>
        /// Author email.
        /// </summary>
        public string Author { get; set; } = "";

        /// <summary>
        /// Written by staff.
        /// </summary>
        public bool FromStaff { get; set; } = false;

        /// <summary>
        /// Internal note, shown to staff only. Written to JSON only when true, so a customer's view never carries it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Internal { get; set; } = false;

        /// <summary>
        /// Text.
        /// </summary>
        public string Body { get; set; } = "";

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
