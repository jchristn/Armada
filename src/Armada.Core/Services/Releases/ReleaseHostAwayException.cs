namespace Armada.Core.Services.Releases
{
    using Armada.Core.Enums;

    /// <summary>
    /// The Harbor of a release cannot be reached now, or its link closed before it answered (AG-8.22). The release waits for it. What
    /// was asked may have been done.
    /// </summary>
    public class ReleaseHostAwayException : ReleaseBlockedException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">Which Harbor, and why.</param>
        public ReleaseHostAwayException(string message)
            : base(ReleaseConditionEnum.PublishingHost, message)
        {
        }
    }
}
