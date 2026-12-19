namespace Armada.Core.Models
{
    /// <summary>
    /// What a turn measured of its harness session (AG-5.13): whether it continued one, and how long its prompt was.
    /// </summary>
    public class TurnSessionMark
    {
        /// <summary>
        /// Whether the turn continued the session of an earlier turn.
        /// </summary>
        public bool Resumed { get; set; } = false;

        /// <summary>
        /// Characters of the prompt the turn sent, or null when not measured.
        /// </summary>
        public int? PromptChars { get; set; } = null;
    }
}
