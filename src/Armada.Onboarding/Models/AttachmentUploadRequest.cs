namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Attachment upload.
    /// </summary>
    public class AttachmentUploadRequest
    {
        /// <summary>
        /// File name.
        /// </summary>
        public string? FileName { get; set; } = null;

        /// <summary>
        /// Content type.
        /// </summary>
        public string? ContentType { get; set; } = null;

        /// <summary>
        /// File bytes, base64.
        /// </summary>
        public string? DataBase64 { get; set; } = null;
    }
}
