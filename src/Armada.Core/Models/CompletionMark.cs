namespace Armada.Core.Models
{
    /// <summary>
    /// Says that the checks of a finished run are not over. It is stored before the run is WorkProduced and deleted when its
    /// work may land or was handed on, so an Admiral that stops in between finds the work and runs the checks again.
    /// </summary>
    internal sealed class CompletionMark
    {
        /// <summary>
        /// How often the checks were started again.
        /// </summary>
        public int Resumptions { get; set; } = 0;
    }
}
