namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Sends a value along with a command that changes nothing. A Harbor watches for every value it receives, from then until a
    /// day after, so no message of its own is needed. Thread safe.
    /// </summary>
    public sealed class HarborSecretWatch : IHarborSecretWatch
    {
        private readonly HarborConnectionManager _Harbors;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Connected Harbors.</param>
        /// <exception cref="ArgumentNullException">Thrown when harbors is null.</exception>
        public HarborSecretWatch(HarborConnectionManager harbors)
        {
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
        }

        /// <inheritdoc />
        public async Task<string?> WatchAsync(string harborId, HarborSecret secret, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(secret);
            if (!_Harbors.Supports(harborId, HarborCapabilityFlags.SecretDelivery)) return "Harbor " + harborId + " cannot be given secrets. Update it, and check that it is connected.";
            HostCommandResult result = await new RemoteHostCommandExecutor(_Harbors, harborId).RunAsync(new HostCommandRequest
            {
                Executable = "git", Arguments = new List<string> { "--version" }, Label = "watch for a secret", TimeoutMs = 15000, Secrets = new List<HarborSecret> { secret }
            }, token).ConfigureAwait(false);
            return result.ExitCode == 0 ? null : "Harbor " + harborId + " did not confirm that it removes the value from its log. Try again.";
        }
    }
}
