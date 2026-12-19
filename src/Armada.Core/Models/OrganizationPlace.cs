namespace Armada.Core.Models
{
    /// <summary>
    /// Where an employee stands in the tree.
    /// </summary>
    internal sealed class OrganizationPlace
    {
        internal string Id { get; set; } = "";

        internal string Name { get; set; } = "";

        internal string? ManagerId { get; set; } = null;

        internal bool HasOffice { get; set; } = false;

        internal bool Retired { get; set; } = false;

        internal bool Remote { get; set; } = false;
    }
}
