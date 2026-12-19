namespace Armada.Core.Models
{

    /// <summary>
    /// What the author of a finding says about the answer.
    /// </summary>
    public class FindingVerifyRequest
    {
        /// <summary>
        /// What was checked. Required to reopen.
        /// </summary>
        public string? Evidence { get; set; } = null;
    }
}
