namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What an employee may do of one authority kind.
    /// </summary>
    public class AuthorityPreviewLine
    {
        /// <summary>
        /// Authority kind.
        /// </summary>
        public AuthorityKindEnum Kind { get; set; } = AuthorityKindEnum.Dispatch;

        /// <summary>
        /// Whether an item that applies now gives it.
        /// </summary>
        public bool WithoutAsking { get; set; } = false;

        /// <summary>
        /// The answer in plain words, with the scope and the limits.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// Items that give it (aui_). A draft has no id.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> ItemIds { get; set; } = new List<string>();

        /// <summary>
        /// What each item and draft that covers the kind is limited to. Empty when nothing covers it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityPreviewGrant> Grants { get; set; } = new List<AuthorityPreviewGrant>();

        /// <summary>
        /// Whether a captain that runs every command without asking can do this on its own host, whatever is granted here.
        /// </summary>
        public bool CaptainsCanAnyway { get; set; } = false;

        /// <summary>
        /// Whether a person can grant the kind in this version.
        /// </summary>
        public bool CanBeGranted { get; set; } = true;
    }
}
