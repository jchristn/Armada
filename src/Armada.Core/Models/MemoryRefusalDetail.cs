namespace Armada.Core.Models
{
    using Armada.Core.Services;

    /// <summary>
    /// Data of an answer that refuses an act on employee memory (AG-5.1).
    /// </summary>
    public class MemoryRefusalDetail
    {
        /// <summary>
        /// MemoryVersionConflict, MemoryPinLimit, MemoryNotAllowed or MemoryPrivateConversation.
        /// </summary>
        public string Code { get; set; } = MemoryRefusedException.NotAllowed;

        /// <summary>
        /// For a version conflict, the version stored now.
        /// </summary>
        public int? CurrentVersion { get; set; } = null;
    }
}
