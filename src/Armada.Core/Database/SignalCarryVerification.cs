namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that the signals table may go (AG-7.18): every signal that <see cref="SignalCarryStep"/> carries has its event.
    /// Stateless and thread safe.
    /// </summary>
    internal sealed class SignalCarryVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly SignalCarryVerification Instance = new SignalCarryVerification();

        /// <inheritdoc />
        public string Name => "signals against their events";

        private SignalCarryVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("signals", token).ConfigureAwait(false)) return new List<string>();
            List<string> missing = await context.ReadColumnAsync("SELECT s.id FROM signals s WHERE " + SignalCarryStep.Carried
                + " AND NOT EXISTS (SELECT 1 FROM events e WHERE e.id = " + SignalCarryStep.EventId + ")", token).ConfigureAwait(false);
            return missing.Select(id => "signal " + id + " has no event").ToList();
        }
    }
}
