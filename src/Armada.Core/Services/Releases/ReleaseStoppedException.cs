namespace Armada.Core.Services.Releases
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A stage of a release cannot go on by itself. The message says what stopped it and what a person can do.
    /// </summary>
    public class ReleaseStoppedException : InvalidOperationException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What stopped it.</param>
        /// <param name="failed">Whether the stage failed. Otherwise the release waits for a person.</param>
        /// <param name="condition">The condition that does not hold, or null.</param>
        public ReleaseStoppedException(string message, bool failed = false, ReleaseConditionEnum? condition = null)
            : base(message)
        {
            Failed = failed;
            Condition = condition;
        }

        /// <summary>
        /// Whether the stage failed. Otherwise the release waits for a person.
        /// </summary>
        public bool Failed { get; }

        /// <summary>
        /// The condition that does not hold, or null.
        /// </summary>
        public ReleaseConditionEnum? Condition { get; }
    }
}
