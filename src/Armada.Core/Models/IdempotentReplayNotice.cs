namespace Armada.Core.Models
{
    /// <summary>
    /// Answer to a repeated call whose first answer was not kept, because it carried a credential or was too large.
    /// </summary>
    public sealed class IdempotentReplayNotice
    {
        /// <summary>Identifier of what the first call made, or null when it named none.</summary>
        public string? Id { get; set; } = null;

        /// <summary>Why the first answer is not repeated.</summary>
        public string Message { get; set; } = "The first call with this idempotency key already did this. Its answer carried a value that is shown once and was not kept.";

        /// <summary>Always true.</summary>
        public bool ValueShownOnce { get; set; } = true;
    }
}
