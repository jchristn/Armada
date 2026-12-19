namespace Armada.Core.Models
{
    /// <summary>
    /// Ask to withdraw a published version (AG-8.15). A person approves it.
    /// </summary>
    public class ReleaseWithdrawRequest
    {
        /// <summary>
        /// Why it is withdrawn.
        /// </summary>
        public string Reason { get; set; } = "";
    }
}
