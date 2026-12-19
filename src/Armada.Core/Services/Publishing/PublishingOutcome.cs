namespace Armada.Core.Services.Publishing
{
    /// <summary>
    /// What came of an act of publishing: a value, or why not.
    /// </summary>
    /// <typeparam name="T">The value.</typeparam>
    public sealed class PublishingOutcome<T> where T : class
    {
        /// <summary>
        /// The value, or null when the act was refused.
        /// </summary>
        public T? Value { get; init; } = null;

        /// <summary>
        /// HTTP status of the outcome.
        /// </summary>
        public int Status { get; init; } = 200;

        /// <summary>
        /// Why it was refused, or null.
        /// </summary>
        public string? Message { get; init; } = null;

        internal static PublishingOutcome<T> Ok(T value, int status = 200)
        {
            return new PublishingOutcome<T> { Value = value, Status = status };
        }

        internal static PublishingOutcome<T> Fail(int status, string message)
        {
            return new PublishingOutcome<T> { Status = status, Message = message };
        }
    }
}
