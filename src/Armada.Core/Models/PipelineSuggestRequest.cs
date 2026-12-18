namespace Armada.Core.Models
{
    /// <summary>
    /// A piece of work to suggest a pipeline for (AG-6.6).
    /// </summary>
    public sealed class PipelineSuggestRequest
    {
        /// <summary>
        /// Title of the work.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the work is.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// How many pipelines to return, 1 to 50. Default 5.
        /// </summary>
        public int MaxResults { get; set; } = 5;
    }
}
