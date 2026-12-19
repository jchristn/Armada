namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A new repository to create and register as a vessel (AG-6.16).
    /// </summary>
    public class VesselScaffoldRequest
    {
        /// <summary>
        /// Repository name: letters, digits, dots, dashes and underscores, at most 100.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// The account (user or organization) that owns the repository on its host.
        /// </summary>
        public string Account { get; set; } = String.Empty;

        /// <summary>
        /// Who can see the repository. Default Private.
        /// </summary>
        public RepositoryVisibilityEnum Visibility { get; set; } = RepositoryVisibilityEnum.Private;

        /// <summary>
        /// Fleet (flt_) the vessel joins.
        /// </summary>
        public string FleetId { get; set; } = String.Empty;

        /// <summary>
        /// Template to start from: the name of a directory under the configured template directory. Null starts from nothing.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// One line about the repository, used for its description and its first README.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// What a mission writes before the first commit. Null commits the template, or a README, as it is.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Default branch. Default main.
        /// </summary>
        public string? DefaultBranch { get; set; } = null;
    }
}
