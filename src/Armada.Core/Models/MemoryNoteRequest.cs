namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A note to write into an employee's memory, or the changes to one (AG-5.1). On an update a null field is left as it is,
    /// and <see cref="ExpectedVersion"/> is required.
    /// </summary>
    public class MemoryNoteRequest
    {
        /// <summary>
        /// Employee (its own notes), Team (a manager's notes for everyone below it) or Organization (the root's notes for
        /// everyone under it). Default Employee. Ignored on an update.
        /// </summary>
        public MemoryScopeEnum? MemoryScope { get; set; } = null;

        /// <summary>
        /// Episodic, Semantic or Procedural. Default Semantic.
        /// </summary>
        public MemoryTypeEnum? Type { get; set; } = null;

        /// <summary>
        /// Grouping within the type.
        /// </summary>
        public string? Topic { get; set; } = null;

        /// <summary>
        /// Stable key. Writing a note with a key the owner already has in that scope replaces that note.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// One-line recall hook.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// The note. Required on a create.
        /// </summary>
        public string? Content { get; set; } = null;

        /// <summary>
        /// Importance from 0.0 to 1.0.
        /// </summary>
        public double? Salience { get; set; } = null;

        /// <summary>
        /// Tags, replaced as a whole.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Tags { get; set; } = null;

        /// <summary>
        /// Whether the note is in its owner's pinned set.
        /// </summary>
        public bool? Pinned { get; set; } = null;

        /// <summary>
        /// Whether the note came from untrusted content (an issue, a pull request, a file, command output). Armada also sets it
        /// when the content holds an untrusted block or the run's mission came from such content.
        /// </summary>
        public bool? FromUntrusted { get; set; } = null;

        /// <summary>
        /// The vessel the note is about, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Where the note came from, in words.
        /// </summary>
        public string? SourceDetail { get; set; } = null;

        /// <summary>
        /// The version the caller read. Required on an update; a note that has moved on is refused with MemoryVersionConflict.
        /// </summary>
        public int? ExpectedVersion { get; set; } = null;
    }
}
