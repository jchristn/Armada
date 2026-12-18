namespace Armada.Tui.Freezes
{
    using Armada.Core.Enums;

    /// <summary>
    /// One thing a person can freeze from where they are.
    /// </summary>
    public class FreezeChoice
    {
        #region Public-Members

        /// <summary>
        /// Scope.
        /// </summary>
        public FreezeScopeEnum Scope { get; }

        /// <summary>
        /// Employee or lineage id, or null.
        /// </summary>
        public string? ScopeId { get; }

        /// <summary>
        /// Its name, or null.
        /// </summary>
        public string? Name { get; }

        /// <summary>
        /// Key of the choice in a list.
        /// </summary>
        public string Key
        {
            get { return Scope + ":" + ScopeId; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <param name="scopeId">Employee or lineage id, or null.</param>
        /// <param name="name">Its name, or null.</param>
        public FreezeChoice(FreezeScopeEnum scope, string? scopeId = null, string? name = null)
        {
            Scope = scope;
            ScopeId = scopeId;
            Name = name;
        }

        #endregion
    }
}
