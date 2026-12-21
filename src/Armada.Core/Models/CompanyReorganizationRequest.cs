namespace Armada.Core.Models
{
    /// <summary>
    /// A request to reorganize the caller's tenant into the company structure.
    /// </summary>
    public class CompanyReorganizationRequest
    {
        /// <summary>
        /// True to say what would change and change nothing. Default false.
        /// </summary>
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Why, recorded on the revisions the apply writes, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
