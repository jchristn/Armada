namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Takes one value out of a text, or fails.
    /// </summary>
    public sealed class StubOutwardRedactor : IOutwardRedactor
    {
        private readonly string? _Value;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="value">The value to take out, or null to fail.</param>
        public StubOutwardRedactor(string? value)
        {
            _Value = value;
        }

        /// <inheritdoc />
        public Task<string> RedactAsync(string tenantId, string? missionId, string text, CancellationToken token = default)
        {
            if (_Value == null) throw new InvalidOperationException("The vault is locked.");
            return Task.FromResult(text.Replace(_Value, "[redacted]", StringComparison.Ordinal));
        }
    }
}
