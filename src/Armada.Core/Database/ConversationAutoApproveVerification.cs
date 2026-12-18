namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that <c>conversations.auto_approve</c> may go (AG-2.14): the owner of every conversation whose switch was on has
    /// the notice. Stateless and thread safe.
    /// </summary>
    internal sealed class ConversationAutoApproveVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly ConversationAutoApproveVerification Instance = new ConversationAutoApproveVerification();

        /// <inheritdoc />
        public string Name => "auto-approve of conversations against the notices";

        private ConversationAutoApproveVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ConversationAutoApprovePlan plan = await ConversationAutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false);
            if (plan.Notices.Count == 0) return new List<string>();
            HashSet<string> told = new HashSet<string>(await context.ReadColumnAsync("SELECT entity_id FROM events WHERE event_type = '" + ActInsideLimitsStep.NoticeEvent + "'", token).ConfigureAwait(false), StringComparer.Ordinal);
            return plan.Notices.Where(n => !told.Contains(n.EntityId!)).Select(n => "the notice of conversation " + n.EntityId + " is missing").ToList();
        }
    }
}
