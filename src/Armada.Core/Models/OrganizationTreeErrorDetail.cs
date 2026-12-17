namespace Armada.Core.Models
{
    /// <summary>
    /// Data of an error for a write that would break the organization tree.
    /// </summary>
    public class OrganizationTreeErrorDetail
    {
        /// <summary>
        /// Why the write was refused, a name of OrganizationTreeRefusalEnum.
        /// </summary>
        public string Code { get; set; } = "";
    }
}
