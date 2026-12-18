namespace Armada.Core.Models
{
    /// <summary>
    /// One pipeline ranked for a piece of work by its track record on similar work (AG-6.6).
    /// </summary>
    public sealed class PipelineSuggestion
    {
        /// <summary>
        /// Pipeline id.
        /// </summary>
        public string PipelineId { get; set; } = "";

        /// <summary>
        /// Pipeline name.
        /// </summary>
        public string PipelineName { get; set; } = "";

        /// <summary>
        /// Rank score from 0 to 1: the success rate of its voyages weighted by how similar each is to the work, with one success
        /// and one failure added so that a pipeline with no record scores one half.
        /// </summary>
        public double Score { get; set; } = 0.5;

        /// <summary>
        /// Finished voyages of the pipeline that were similar to the work.
        /// </summary>
        public int SimilarVoyages { get; set; } = 0;

        /// <summary>
        /// Of those, how many completed.
        /// </summary>
        public int SimilarCompleted { get; set; } = 0;

        /// <summary>
        /// Finished voyages of the pipeline in the period read, similar or not.
        /// </summary>
        public int Voyages { get; set; } = 0;

        /// <summary>
        /// Of those, how many completed.
        /// </summary>
        public int Completed { get; set; } = 0;

        /// <summary>
        /// Why it ranks where it does.
        /// </summary>
        public string Reason { get; set; } = "";
    }
}
