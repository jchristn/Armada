namespace Armada.Core.Models
{
    /// <summary>
    /// Body of PUT /api/v1/executives/{id}/members/{userId}.
    /// </summary>
    public class OfficeMemberRequest
    {
        /// <summary>
        /// Whether the person may approve for the executive. Default false: the person may talk to it.
        /// </summary>
        public bool CanApprove { get; set; } = false;
    }
}
