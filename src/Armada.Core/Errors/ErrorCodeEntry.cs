namespace Armada.Core.Errors
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One code a caller can receive.
    /// </summary>
    public sealed class ErrorCodeEntry
    {
        /// <summary>
        /// The code, as it is sent.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// What the code says.
        /// </summary>
        public ErrorCodeKindEnum Kind { get; }

        /// <summary>
        /// True when the code of a refusal also names why work waits.
        /// </summary>
        public bool AlsoWait { get; }

        /// <summary>
        /// When the code is raised.
        /// </summary>
        public string Meaning { get; }

        /// <summary>
        /// What the caller should do next.
        /// </summary>
        public string CallerAction { get; }

        /// <summary>
        /// The plan item that will raise the code, or null once product code raises it.
        /// </summary>
        public string? PlannedBy { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">The code, as it is sent.</param>
        /// <param name="kind">What the code says.</param>
        /// <param name="meaning">When the code is raised.</param>
        /// <param name="callerAction">What the caller should do next.</param>
        /// <param name="plannedBy">The plan item that will raise the code, or null once product code raises it.</param>
        /// <param name="alsoWait">Whether the code of a refusal also names why work waits.</param>
        /// <exception cref="ArgumentException">The code, the meaning or the action is null or blank.</exception>
        public ErrorCodeEntry(string code, ErrorCodeKindEnum kind, string meaning, string callerAction, string? plannedBy = null, bool alsoWait = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            ArgumentException.ThrowIfNullOrWhiteSpace(meaning);
            ArgumentException.ThrowIfNullOrWhiteSpace(callerAction);
            Code = code;
            Kind = kind;
            Meaning = meaning;
            CallerAction = callerAction;
            PlannedBy = plannedBy;
            AlsoWait = alsoWait;
        }
    }
}
