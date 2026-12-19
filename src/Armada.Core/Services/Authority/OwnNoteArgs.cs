namespace Armada.Core.Services.Authority
{
    /// <summary>
    /// The arguments of a memory tool that say whose note it writes.
    /// </summary>
    internal sealed class OwnNoteArgs
    {
        /// <summary>
        /// Scope of a new memory.
        /// </summary>
        public string? MemoryScope { get; set; } = null;

        /// <summary>
        /// Key of a new memory, which replaces the note that has it.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// Memory that is changed or deleted.
        /// </summary>
        public string? MemoryId { get; set; } = null;
    }
}
