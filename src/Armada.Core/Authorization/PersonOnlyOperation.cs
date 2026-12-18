namespace Armada.Core.Authorization
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A route, a tool or a command that performs a person-only act, always or for some arguments.
    /// </summary>
    public sealed class PersonOnlyOperation
    {
        #region Public-Members

        /// <summary>
        /// The act.
        /// </summary>
        public PersonOnlyAct Act { get; }

        /// <summary>
        /// Where it is called.
        /// </summary>
        public PersonOnlySurfaceEnum Surface { get; }

        /// <summary>
        /// Method and template of a route, or the name of a tool or a command.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Whether every call is the person's, whatever its arguments.
        /// </summary>
        public bool IsWholeOperation
        {
            get { return _Applies == null; }
        }

        #endregion

        #region Private-Members

        private readonly Func<PersonOnlyArguments, bool>? _Applies;

        #endregion

        #region Constructors-and-Factories

        internal PersonOnlyOperation(PersonOnlyAct act, PersonOnlySurfaceEnum surface, string name, Func<PersonOnlyArguments, bool>? applies)
        {
            Act = act ?? throw new ArgumentNullException(nameof(act));
            Surface = surface;
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Name = name;
            _Applies = applies;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a call with these arguments is the person's part. Arguments that cannot be read count as the person's.
        /// </summary>
        /// <param name="json">Body or arguments as JSON text, or null.</param>
        /// <returns>True when only a person may make the call.</returns>
        public bool AppliesTo(string? json)
        {
            if (_Applies == null) return true;
            PersonOnlyArguments? arguments = PersonOnlyArguments.Read(json);
            return arguments == null || _Applies(arguments);
        }

        #endregion
    }
}
