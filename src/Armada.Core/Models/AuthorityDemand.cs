namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One thing an act needs an authority for: the kind, and what the act concerns.
    /// </summary>
    public class AuthorityDemand
    {
        /// <summary>
        /// Authority kind.
        /// </summary>
        public AuthorityKindEnum Kind { get; set; } = AuthorityKindEnum.Dispatch;

        /// <summary>
        /// What the act concerns, by scope kind. The values of one kind are names of the same thing, such as a pipeline's id and
        /// name. A kind with no entry is not known, and an item that narrows by it does not cover the act.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public Dictionary<AuthorityScopeKindEnum, List<string>> Subjects { get; set; } = new Dictionary<AuthorityScopeKindEnum, List<string>>();

        /// <summary>
        /// Whether the act adds running work, so that a parallel limit applies. Changing or cancelling work adds none.
        /// </summary>
        public bool AddsWork { get; set; } = true;

        /// <summary>
        /// Scope kinds that an item must name to cover the act. An item with no row of such a kind does not cover it, where it
        /// would cover any other kind it does not narrow. A public repository names its visibility this way.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScopeKindEnum> Named { get; set; } = new List<AuthorityScopeKindEnum>();

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AuthorityDemand()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">Authority kind.</param>
        public AuthorityDemand(AuthorityKindEnum kind)
        {
            Kind = kind;
        }

        /// <summary>
        /// Add a subject. A null or empty value is left out.
        /// </summary>
        /// <param name="kind">Scope kind.</param>
        /// <param name="value">Id or name.</param>
        /// <returns>This demand.</returns>
        public AuthorityDemand With(AuthorityScopeKindEnum kind, string? value)
        {
            if (System.String.IsNullOrWhiteSpace(value)) return this;
            if (!Subjects.TryGetValue(kind, out List<string>? values)) Subjects[kind] = values = new List<string>();
            if (!values.Contains(value)) values.Add(value);
            return this;
        }
    }
}
