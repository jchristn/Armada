namespace Armada.Core.Models
{
    /// <summary>
    /// Why a manifest apply is reverted.
    /// </summary>
    public class ManifestRevertRequest
    {
        /// <summary>
        /// Why, recorded on the apply and on every revision the revert writes.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
