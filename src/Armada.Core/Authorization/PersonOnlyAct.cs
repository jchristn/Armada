namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One row of <see cref="PersonOnlyActs"/>: an act that no token, run or peer may do.
    /// </summary>
    public sealed class PersonOnlyAct
    {
        #region Public-Members

        /// <summary>
        /// Short name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Area of the plan's table.
        /// </summary>
        public PersonOnlyAreaEnum Area { get; }

        /// <summary>
        /// What the person does.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Whether the act needs an elevation from every client. A session that the CLI or the TUI opened needs one for every
        /// person-only act.
        /// </summary>
        public bool NeedsElevation { get; internal set; } = false;

        /// <summary>
        /// Whether the act takes the password itself, so that asking for it again would prove nothing more.
        /// </summary>
        public bool TakesPassword { get; internal set; } = false;

        /// <summary>
        /// Kind of approval that lets a harness token do it for its owner, or null when it cannot be lent.
        /// </summary>
        public LendableApprovalEnum? LendableKind { get; internal set; } = null;

        /// <summary>
        /// Whether the onboarding service of a hosted Admiral may do it.
        /// </summary>
        public bool AllowsProvisioning { get; internal set; } = false;

        /// <summary>
        /// Plan item that brings the act, or null when an operation of today performs it.
        /// </summary>
        public string? ArrivesWith { get; internal set; } = null;

        /// <summary>
        /// The service method that refuses the act, or null. Set when only the stored record says whether a call performs the
        /// act (a release is the act only when a guard placed the freeze), so that no route or tool can be matched to it.
        /// </summary>
        public string? CheckedIn { get; internal set; } = null;

        /// <summary>
        /// Whether the act stays at the Admiral (O-26): it is refused through the remote-access Proxy, and while somebody
        /// outside the tenant changed the account of the person who asks (AccountChangeService).
        /// </summary>
        public bool StaysAtAdmiral { get; internal set; } = false;

        /// <summary>
        /// The operations that perform it.
        /// </summary>
        public IReadOnlyList<PersonOnlyOperation> Operations
        {
            get { return _Operations; }
        }

        #endregion

        #region Private-Members

        private readonly List<PersonOnlyOperation> _Operations = new List<PersonOnlyOperation>();

        #endregion

        #region Constructors-and-Factories

        internal PersonOnlyAct(PersonOnlyAreaEnum area, string name, string description)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (String.IsNullOrEmpty(description)) throw new ArgumentNullException(nameof(description));
            Area = area;
            Name = name;
            Description = description;
        }

        #endregion

        #region Internal-Methods

        internal PersonOnlyAct Route(string route, Func<PersonOnlyArguments, bool>? when = null)
        {
            _Operations.Add(new PersonOnlyOperation(this, PersonOnlySurfaceEnum.Route, route, when));
            return this;
        }

        internal PersonOnlyAct Tool(string tool, Func<PersonOnlyArguments, bool>? when = null)
        {
            _Operations.Add(new PersonOnlyOperation(this, PersonOnlySurfaceEnum.Tool, tool, when));
            return this;
        }

        internal PersonOnlyAct Command(string command)
        {
            _Operations.Add(new PersonOnlyOperation(this, PersonOnlySurfaceEnum.Command, command, null));
            return this;
        }

        #endregion
    }
}
