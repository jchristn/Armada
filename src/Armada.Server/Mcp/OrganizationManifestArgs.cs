namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of the organization manifest, advice and stage resolution tools.
    /// </summary>
    public class OrganizationManifestArgs : PagingArgs
    {
        /// <summary>
        /// Manifest text (YAML).
        /// </summary>
        public string? Manifest { get; set; } = null;

        /// <summary>
        /// Why; recorded on the apply and on every revision it writes.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Grant the authority the manifest asks for (a signed-in person with an elevation).
        /// </summary>
        public bool GrantAuthority { get; set; } = false;

        /// <summary>
        /// Apply only these employees of the manifest.
        /// </summary>
        public List<string>? Only { get; set; } = null;

        /// <summary>
        /// Manifest apply id (mfa_ prefix).
        /// </summary>
        public string? ApplyId { get; set; } = null;

        /// <summary>
        /// Employee id or name: the top of the subtree to export or advise on, or the employee to assign in a stage preview.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Name written in the exported manifest.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Advice kind filter.
        /// </summary>
        public OrganizationAdviceKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Pipeline name or id.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// Employee whose dispatch the stage preview pretends to be.
        /// </summary>
        public string? DispatchingEmployee { get; set; } = null;

        /// <summary>
        /// Duty assigned in a stage preview.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;
    }
}
