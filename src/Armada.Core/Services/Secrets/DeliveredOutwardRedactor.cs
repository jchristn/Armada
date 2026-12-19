namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Takes every value that was delivered to a run out of a text before it is posted where outsiders read (AG-8.7, AG-8.18). It
    /// looks for the values of all runs and not only of the one that writes, because one run can pass a value to another.
    /// </summary>
    public sealed class DeliveredOutwardRedactor : IOutwardRedactor
    {
        /// <inheritdoc />
        public Task<string> RedactAsync(string tenantId, string? missionId, string text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(text);
            token.ThrowIfCancellationRequested();
            return Task.FromResult(DeliveredSecrets.Redact(text, out _));
        }
    }
}
