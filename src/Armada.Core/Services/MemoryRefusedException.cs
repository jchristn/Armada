namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// An act on employee memory that the rules of AG-5.1 refuse. REST answers <see cref="StatusCode"/> with <see cref="Code"/>
    /// in Data.Code, MCP the same code.
    /// </summary>
    public class MemoryRefusedException : InvalidOperationException
    {
        /// <summary>
        /// The note changed after the caller read it.
        /// </summary>
        public const string VersionConflict = "MemoryVersionConflict";

        /// <summary>
        /// The owner's pinned set is full.
        /// </summary>
        public const string PinLimit = "MemoryPinLimit";

        /// <summary>
        /// The caller may not write or pin that note.
        /// </summary>
        public const string NotAllowed = "MemoryNotAllowed";

        /// <summary>
        /// A run of a private conversation may not write shared notes.
        /// </summary>
        public const string PrivateConversation = "MemoryPrivateConversation";

        /// <summary>
        /// The code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// HTTP status: 409 for a conflict or a full pinned set, 403 for an act the caller may not take.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// The version stored now, for a version conflict; otherwise null.
        /// </summary>
        public int? CurrentVersion { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">One of the code constants.</param>
        /// <param name="message">What happened and what to do, in words.</param>
        /// <param name="currentVersion">The version stored now, for a version conflict.</param>
        public MemoryRefusedException(string code, string message, int? currentVersion = null)
            : base(message)
        {
            Code = code ?? NotAllowed;
            StatusCode = Code == VersionConflict || Code == PinLimit ? 409 : 403;
            CurrentVersion = currentVersion;
        }
    }
}
