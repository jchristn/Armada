namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Store an artifact through put_artifact or a JSON body (AG-6.9). Give the content as text or as base64, not both. A
    /// multipart upload carries the same fields as form fields beside the file.
    /// </summary>
    public class ArtifactPutRequest
    {
        #region Public-Members

        /// <summary>
        /// File name, without a directory.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Media type. Defaults to text/plain for text content and application/octet-stream otherwise.
        /// </summary>
        public string? MediaType { get; set; } = null;

        /// <summary>
        /// The content as UTF-8 text.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// The content as base64.
        /// </summary>
        public string? ContentBase64 { get; set; } = null;

        /// <summary>
        /// Attach it to this mission (msn_), or null. A run attaches to its own mission when it names none.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Attach it to something other than a mission, with <see cref="AttachToId"/>.
        /// </summary>
        public ArtifactAttachmentKindEnum? AttachTo { get; set; } = null;

        /// <summary>
        /// The id of what <see cref="AttachTo"/> names.
        /// </summary>
        public string? AttachToId { get; set; } = null;

        /// <summary>
        /// Days to keep it, or null for the server's retention.
        /// </summary>
        public int? RetentionDays { get; set; } = null;

        #endregion
    }
}
