namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// A new repository that the Admiral scaffolds, creates under an account with its own credential, pushes and registers as
    /// a vessel (AG-6.16). No token reaches a captain: a scaffolding mission writes files only.
    /// </summary>
    public class VesselScaffold
    {
        /// <summary>
        /// Scaffold id (vsf_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.VesselScaffoldIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The person who asked, or for whom the employee acts.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The employee that asked, or null for a person.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage of the asking run, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Repository name.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// Owning account.
        /// </summary>
        public string Account { get; set; } = String.Empty;

        /// <summary>
        /// Visibility.
        /// </summary>
        public RepositoryVisibilityEnum Visibility { get; set; } = RepositoryVisibilityEnum.Private;

        /// <summary>
        /// Fleet the vessel joins.
        /// </summary>
        public string FleetId { get; set; } = String.Empty;

        /// <summary>
        /// Template it started from, or null.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// Description.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// What the scaffolding mission was asked to write, or null.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Default branch.
        /// </summary>
        public string DefaultBranch { get; set; } = "main";

        /// <summary>
        /// Where it stands.
        /// </summary>
        public VesselScaffoldStateEnum State { get; set; } = VesselScaffoldStateEnum.Scaffolding;

        /// <summary>
        /// The directory the first version is written in, on the Admiral, until it is pushed. Never sent to a client.
        /// </summary>
        [JsonIgnore]
        public string? Directory { get; set; } = null;

        /// <summary>
        /// The scaffolding mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The repository's remote, once created.
        /// </summary>
        public string? RemoteUrl { get; set; } = null;

        /// <summary>
        /// The repository's page, once created, or null when the host has none.
        /// </summary>
        public string? WebUrl { get; set; } = null;

        /// <summary>
        /// The registered vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The CreateVessel item that allowed an employee's request, or null.
        /// </summary>
        public string? AuthorityItemId { get; set; } = null;

        /// <summary>
        /// Why it failed, or null.
        /// </summary>
        public string? ErrorText { get; set; } = null;

        /// <summary>
        /// When it was asked for.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was registered or failed, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
