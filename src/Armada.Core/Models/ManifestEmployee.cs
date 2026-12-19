namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One employee of an organization manifest. The name is its key: an apply changes the employee of that name, or hires one.
    /// </summary>
    public class ManifestEmployee
    {
        /// <summary>
        /// Name, unique in the organization.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Handle, kept through a rename, or null.
        /// </summary>
        public string? Handle { get; set; } = null;

        /// <summary>
        /// Title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// An employee template (by name or id, built-in ones included) whose title, description, duties and instructions
        /// fill what this entry leaves out, as they do for a hire.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// What it does, in a sentence or two.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Whether it is an executive with an office. Only a signed-in person creates one.
        /// </summary>
        public bool Executive { get; set; } = false;

        /// <summary>
        /// Name of its manager, or null for an employee at the top of a tree.
        /// </summary>
        public string? Manager { get; set; } = null;

        /// <summary>
        /// Whether any organization of the tenant may give it work.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Whether the apply retires it. An employee the file leaves out is left as it is.
        /// </summary>
        public bool Retired { get; set; } = false;

        /// <summary>
        /// Duties, the first being its main one.
        /// </summary>
        [CollectionBound(16, Reason = "One per duty")]
        public List<DutyEnum> Duties { get; set; } = new List<DutyEnum>();

        /// <summary>
        /// Name of the prompt template that holds its instructions, or null for the template of its first duty.
        /// </summary>
        public string? PromptTemplate { get; set; } = null;

        /// <summary>
        /// Text of that prompt template, when it is not one of the templates every Admiral ships.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Names of the skills it uses.
        /// </summary>
        [CollectionBound(EmployeeSkillsRequest.MaxSkills)]
        public List<string> Skills { get; set; } = new List<string>();

        /// <summary>
        /// Which captains run its work.
        /// </summary>
        public ManifestRouting? Routing { get; set; } = null;

        /// <summary>
        /// Overrides of fields of its Agent Card, by field name.
        /// </summary>
        [CollectionBound(16, Reason = "One per Agent Card field a manifest may write")]
        public Dictionary<string, string> Card { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Authority it asks for. An apply grants only what the person who applies may grant, and only when asked to.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxAuthorityAsks)]
        public List<ManifestAuthorityRequest> Authority { get; set; } = new List<ManifestAuthorityRequest>();

        /// <summary>
        /// Standing orders it follows.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxStandingOrders)]
        public List<ManifestStandingOrder> StandingOrders { get; set; } = new List<ManifestStandingOrder>();

        /// <summary>
        /// Its envelopes, one per duty and tier.
        /// </summary>
        [CollectionBound(EmployeeEnvelope.MaxPerEmployee)]
        public List<ManifestEnvelope> Envelopes { get; set; } = new List<ManifestEnvelope>();
    }
}
