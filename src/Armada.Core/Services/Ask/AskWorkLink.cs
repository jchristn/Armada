namespace Armada.Core.Services.Ask
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Work an executed action created or affected, resolved by <see cref="AskWorkLinker"/>.
    /// </summary>
    public class AskWorkLink
    {
        #region Public-Members

        /// <summary>
        /// Entity type.
        /// </summary>
        public TrackedEntityTypeEnum EntityType { get; set; } = TrackedEntityTypeEnum.Voyage;

        /// <summary>
        /// Entity identifier.
        /// </summary>
        public string EntityId
        {
            get => _EntityId;
            set => _EntityId = value ?? String.Empty;
        }

        /// <summary>
        /// True when the action only affects existing work (cancel_*): refresh the item if the conversation tracks it, but do
        /// not start tracking it.
        /// </summary>
        public bool RefreshOnly { get; set; } = false;

        /// <summary>
        /// True when the action sets work going again that may have ended before (a restart, a merge): the item is followed
        /// until it ends once more, and that end is reported too.
        /// </summary>
        public bool Reopens { get; set; } = false;

        #endregion

        #region Private-Members

        private string _EntityId = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskWorkLink()
        {
        }

        /// <summary>
        /// Instantiate with values.
        /// </summary>
        /// <param name="entityType">Entity type.</param>
        /// <param name="entityId">Entity identifier.</param>
        /// <param name="refreshOnly">Whether only an existing tracked item is refreshed.</param>
        public AskWorkLink(TrackedEntityTypeEnum entityType, string entityId, bool refreshOnly)
        {
            EntityType = entityType;
            EntityId = entityId;
            RefreshOnly = refreshOnly;
        }

        #endregion
    }
}
