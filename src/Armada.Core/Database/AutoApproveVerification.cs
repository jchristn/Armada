namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that <c>vessels.auto_approve</c> may go (AG-2.24): every vessel whose switch was set has a rule for every
    /// command. Stateless and thread safe.
    /// </summary>
    internal sealed class AutoApproveVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly AutoApproveVerification Instance = new AutoApproveVerification();

        /// <inheritdoc />
        public string Name => "auto-approve of vessels against command rules";

        private AutoApproveVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.ColumnExistsAsync("vessels", "auto_approve", token).ConfigureAwait(false)) return new List<string>();
            return (await context.ReadColumnAsync("SELECT id FROM vessels WHERE auto_approve IS NOT NULL AND NOT EXISTS "
                + "(SELECT 1 FROM cli_permission_rules r WHERE r.vessel_id = vessels.id AND r.pattern = '*') ORDER BY id", token).ConfigureAwait(false))
                .Select(id => "the rule of vessel " + id + " is missing").ToList();
        }
    }
}
