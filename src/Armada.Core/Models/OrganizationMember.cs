namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An employee named in a preview.
    /// </summary>
    public class OrganizationMember
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string? Title { get; set; } = null;
    }
}
