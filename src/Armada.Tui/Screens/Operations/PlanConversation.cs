namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The "Plan this" entry points (a backlog item, an incident, the Workspace): open a conversation on the vessel with the
    /// plan prompt waiting in the composer (AG-3.13). Nothing is sent until the user presses Enter.
    /// </summary>
    public static class PlanConversation
    {
        /// <summary>
        /// Create the conversation and open it.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="title">Conversation title.</param>
        /// <param name="vesselId">Vessel, or null.</param>
        /// <param name="objectiveId">Objective the conversation is focused on, or null.</param>
        /// <param name="prompt">Composer text, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        public static void Open(TuiContext context, string title, string? vesselId, string? objectiveId, string? prompt)
        {
            ArgumentNullException.ThrowIfNull(context);
            ConversationCreateRequest request = new ConversationCreateRequest();
            request.Title = String.IsNullOrWhiteSpace(title) ? null : title;
            request.VesselId = String.IsNullOrEmpty(vesselId) ? null : vesselId;
            request.ObjectiveId = String.IsNullOrEmpty(objectiveId) ? null : objectiveId;
            _ = Task.Run(async () =>
            {
                try
                {
                    Conversation? conversation = await context.Client.Conversations.CreateAsync(request).ConfigureAwait(false);
                    if (conversation == null) return;
                    context.Dispatcher.Post(() =>
                    {
                        if (!String.IsNullOrEmpty(prompt)) context.Ask?.SeedDraft(conversation.Id, prompt);
                        context.Navigate("/conversations/" + Uri.EscapeDataString(conversation.Id));
                    });
                }
                catch (Exception ex)
                {
                    context.Dispatcher.Post(() => context.Notifications.Attention(String.IsNullOrEmpty(ex.Message) ? context.Loc.T("Failed to open a conversation.") : ex.Message));
                }
            });
        }
    }
}
