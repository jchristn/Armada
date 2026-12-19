namespace Armada.Core.Models
{
    /// <summary>
    /// A pause, a resume or a wake of a standing order, with why.
    /// </summary>
    public class StandingOrderActRequest
    {
        /// <summary>
        /// Why, recorded in the revision of a pause or resume, and given to the turn of a wake.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
