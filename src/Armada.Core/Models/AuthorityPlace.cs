namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One part of the place an authority item reaches or does not reach, with the display name of what it points at, so
    /// that a client shows "Vessel: storefront" without looking the id up itself.
    /// </summary>
    public sealed class AuthorityPlace
    {
        /// <summary>
        /// What the part names.
        /// </summary>
        public AuthorityScopeKindEnum Kind { get; set; } = AuthorityScopeKindEnum.Vessel;

        /// <summary>
        /// The id or word as the scope stores it.
        /// </summary>
        public string Value { get; set; } = "";

        /// <summary>
        /// The display name of what an id points at, or null when the value is a word already or the record is gone.
        /// </summary>
        public string? Name { get; set; } = null;
    }
}
