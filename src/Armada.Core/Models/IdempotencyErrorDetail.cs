namespace Armada.Core.Models
{
    /// <summary>
    /// Data of a refusal over an idempotency key.
    /// </summary>
    public sealed class IdempotencyErrorDetail
    {
        /// <summary>Code of the refusal.</summary>
        public string Code { get; set; } = "IdempotencyConflict";

        /// <summary>Operation the key was first used for.</summary>
        public string? Operation { get; set; } = null;
    }
}
