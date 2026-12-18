namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One scope row of an authority item. Rows that name the same thing widen the scope; rows of different kinds narrow it.
    /// </summary>
    public class AuthorityScope
    {
        /// <summary>
        /// What the row names.
        /// </summary>
        public AuthorityScopeKindEnum Kind { get; set; } = AuthorityScopeKindEnum.Vessel;

        /// <summary>
        /// The id or name it covers, or * for any.
        /// </summary>
        public string Value { get; set; } = "";

        /// <summary>
        /// The value that covers everything of its kind.
        /// </summary>
        public const string Any = "*";

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AuthorityScope()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">What the row names.</param>
        /// <param name="value">The id or name, or * for any.</param>
        public AuthorityScope(AuthorityScopeKindEnum kind, string value)
        {
            Kind = kind;
            Value = value;
        }
    }
}
