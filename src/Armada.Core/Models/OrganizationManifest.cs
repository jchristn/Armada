namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An organization written to a file: its employees, where each stands in the tree, what each does and the authority each asks for. Secrets and secret grants are never part of it.
    /// </summary>
    public class OrganizationManifest
    {
        /// <summary>
        /// The format version this Admiral writes and reads.
        /// </summary>
        public const string CurrentApiVersion = "armada.organization/v1";

        /// <summary>
        /// The kind every organization manifest declares.
        /// </summary>
        public const string ManifestKind = "Organization";

        /// <summary>
        /// Most employees one manifest holds.
        /// </summary>
        public const int MaxEmployees = 1000;

        /// <summary>
        /// Most team connections one manifest holds.
        /// </summary>
        public const int MaxTeamConnections = 1000;

        /// <summary>
        /// Most authority asks of one employee in a manifest.
        /// </summary>
        public const int MaxAuthorityAsks = 32;

        /// <summary>
        /// Most standing orders of one employee.
        /// </summary>
        public const int MaxStandingOrders = 100;

        /// <summary>
        /// Most steps, checklist items, errors or notes of one manifest.
        /// </summary>
        public const int MaxSteps = 50000;

        /// <summary>
        /// Format version. This Admiral reads armada.organization/v1.
        /// </summary>
        public string ApiVersion { get; set; } = OrganizationManifest.CurrentApiVersion;

        /// <summary>
        /// Always Organization.
        /// </summary>
        public string Kind { get; set; } = ManifestKind;

        /// <summary>
        /// Name of the organization, for the record of an apply.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// What the organization is for.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Employees, each named once. A manager is named by its name, in the file or already in the organization.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxEmployees)]
        public List<ManifestEmployee> Employees { get; set; } = new List<ManifestEmployee>();

        /// <summary>
        /// Lines between two subtrees whose employees may contact each other.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxTeamConnections)]
        public List<ManifestTeamConnection> TeamConnections { get; set; } = new List<ManifestTeamConnection>();
    }
}
