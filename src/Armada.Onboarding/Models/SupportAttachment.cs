namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A file attached to a support case. The bytes are stored in the database.
    /// </summary>
    public class SupportAttachment
    {
        /// <summary>
        /// Identifier (sat_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Case id.
        /// </summary>
        [JsonIgnore]
        public string CaseId { get; set; } = "";

        /// <summary>
        /// File name.
        /// </summary>
        public string FileName { get; set; } = "";

        /// <summary>
        /// Content type.
        /// </summary>
        public string ContentType { get; set; } = "application/octet-stream";

        /// <summary>
        /// Size in bytes.
        /// </summary>
        public long SizeBytes { get; set; } = 0;

        /// <summary>
        /// Uploader email.
        /// </summary>
        public string? UploadedBy { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// File bytes (never serialized).
        /// </summary>
        [JsonIgnore]
        public byte[]? Data { get; set; } = null;
    }
}
