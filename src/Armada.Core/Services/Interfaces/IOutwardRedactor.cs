namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Takes the values that were delivered to a run out of a text that leaves Armada (AG-8.7). The redactor by value
    /// implements it. The pattern rules of <see cref="Armada.Core.Services.SecretRedactor"/> run after it as a second layer.
    /// </summary>
    public interface IOutwardRedactor
    {
        /// <summary>
        /// Redact a text before it is posted where outsiders read.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="missionId">The run that wrote it, or null for a turn or a person.</param>
        /// <param name="text">The text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text without any delivered value.</returns>
        Task<string> RedactAsync(string tenantId, string? missionId, string text, CancellationToken token = default);
    }
}
