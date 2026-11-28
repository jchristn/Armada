namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// A named agent persona that defines a captain's role during a mission.
    /// Personas reference prompt templates that provide role-specific instructions.
    /// </summary>
    public class Persona
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier.
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owning user identifier (null for tenant-wide objects).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Ownership scope: tenant-wide objects are visible to everyone in the tenant but editable only by
        /// tenant/global admins; user-specific objects are owned by <see cref="UserId"/>. Defaults tenant-wide.
        /// </summary>
        public Armada.Core.Enums.ScopeEnum Scope { get; set; } = Armada.Core.Enums.ScopeEnum.TenantWide;

        /// <summary>
        /// Persona name (e.g. "Worker", "Architect", "Judge", "Test Engineer").
        /// </summary>
        public string Name
        {
            get => _Name;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Name));
                _Name = value;
            }
        }

        /// <summary>
        /// Human-readable description of what this persona does.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Name of the prompt template used by this persona (references PromptTemplate.Name).
        /// </summary>
        public string PromptTemplateName
        {
            get => _PromptTemplateName;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(PromptTemplateName));
                _PromptTemplateName = value;
            }
        }

        /// <summary>
        /// Whether this is a built-in system persona. Built-in personas cannot be deleted.
        /// </summary>
        public bool IsBuiltIn { get; set; } = false;

        /// <summary>
        /// Whether the persona is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Optional default (preferred) captain for this persona, referenced by captain id (cpt_ prefix).
        /// Applies only when CaptainPriorities is empty.
        /// At dispatch, each pipeline step for this persona is pre-filled with this captain, and any mission
        /// created for this persona inherits it as its preferred captain when none is explicitly dictated
        /// (including fan-out missions produced by an Architect stage). Null means no default; a dangling id
        /// (captain later deleted) resolves to "no default" at assignment time and falls back to normal
        /// persona/tier routing.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Ordered captain classes for assignment. Empty preserves legacy default-captain routing.
        /// A nonempty list supersedes DefaultCaptainId unless dispatch explicitly overrides the captain.
        /// At most <see cref="CollectionLimits.MaxConfigItems"/> entries; a write with more is rejected.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PersonaCaptainPriority> CaptainPriorities
        {
            get => _CaptainPriorities;
            set => _CaptainPriorities = value ?? new List<PersonaCaptainPriority>();
        }

        /// <summary>
        /// Ordered escalation ladder (RS-5.6): captain classes, lowest rung first, that a failed mission of this persona
        /// moves up when its captain cannot finish. Escalation goes to the first eligible captain on a rung above the
        /// failed captain's rung (rung 0 when it matches none). Empty means escalation picks a captain with a strictly
        /// higher effective tier. At most <see cref="CollectionLimits.MaxConfigItems"/> entries; a write with more is rejected.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PersonaCaptainPriority> EscalationLadder
        {
            get => _EscalationLadder;
            set => _EscalationLadder = value ?? new List<PersonaCaptainPriority>();
        }

        /// <summary>
        /// Selection strategy for this persona's missions, for example
        /// <see cref="CaptainSelectionStrategyEnum.MostRemainingAllowance"/> ("lowest usage", measured per login). Null
        /// keeps the server-wide usage selection strategy. A mission, voyage assignment or stage strategy wins over it.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>Unavailable-class policy. Defaults to FallThrough.</summary>
        public PersonaPriorityAvailabilityEnum PriorityAvailability { get; set; } = PersonaPriorityAvailabilityEnum.FallThrough;

        /// <summary>Exhausted-list policy. Defaults to Wait; ignored by WaitForFirstPriority.</summary>
        public PersonaPriorityExhaustionEnum PriorityExhaustion { get; set; } = PersonaPriorityExhaustionEnum.Wait;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private List<PersonaCaptainPriority> _CaptainPriorities = new List<PersonaCaptainPriority>();
        private List<PersonaCaptainPriority> _EscalationLadder = new List<PersonaCaptainPriority>();
        private string _Id = Constants.IdGenerator.GenerateKSortable("prs_", 24);
        private string _Name = "Worker";
        private string _PromptTemplateName = "persona.worker";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Persona()
        {
        }

        /// <summary>
        /// Instantiate with name and prompt template.
        /// </summary>
        /// <param name="name">Persona name.</param>
        /// <param name="promptTemplateName">Prompt template name.</param>
        public Persona(string name, string promptTemplateName)
        {
            Name = name;
            PromptTemplateName = promptTemplateName;
        }

        #endregion
    }
}
