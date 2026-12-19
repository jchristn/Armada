namespace Armada.Core.Models
{
    /// <summary>
    /// Go on with a release that stopped (AG-8.10).
    /// </summary>
    public class ReleaseResumeRequest
    {
        /// <summary>
        /// Whether the person accepts what stopped it: a registry that holds what cannot be told apart, or a smoke command that failed after the publish. Without it the stage is tried again.
        /// </summary>
        public bool Accept { get; set; } = false;
    }
}
