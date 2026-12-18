namespace Armada.Core.Models
{
    /// <summary>
    /// Join two subtrees (AG-3.11).
    /// </summary>
    public class TeamConnectionRequest
    {
        /// <summary>
        /// Top of one subtree, by ID.
        /// </summary>
        public string? FirstEmployeeId { get; set; } = null;

        /// <summary>
        /// Top of the other, by ID.
        /// </summary>
        public string? SecondEmployeeId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
