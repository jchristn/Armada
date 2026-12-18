namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.Models;

    /// <summary>
    /// The stored form of the playbooks chosen for a conversation on a vessel (<c>conversations.selected_playbooks_json</c>).
    /// </summary>
    internal static class ConversationPlaybooks
    {
        /// <summary>
        /// The column value: null for an empty list.
        /// </summary>
        /// <param name="playbooks">Playbooks.</param>
        /// <returns>JSON, or null.</returns>
        internal static string? Serialize(List<SelectedPlaybook>? playbooks)
        {
            return playbooks == null || playbooks.Count == 0 ? null : JsonSerializer.Serialize(playbooks);
        }

        /// <summary>
        /// The list a column value holds; empty for null.
        /// </summary>
        /// <param name="json">Column value.</param>
        /// <param name="conversationId">Conversation, named when the value does not parse.</param>
        /// <returns>Playbooks.</returns>
        /// <exception cref="InvalidOperationException">The stored value is not a list of playbooks.</exception>
        internal static List<SelectedPlaybook> Deserialize(string? json, string conversationId)
        {
            if (String.IsNullOrWhiteSpace(json)) return new List<SelectedPlaybook>();
            try
            {
                return JsonSerializer.Deserialize<List<SelectedPlaybook>>(json) ?? new List<SelectedPlaybook>();
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException("Invalid JSON in selected_playbooks_json for conversation " + conversationId + ".", exception);
            }
        }
    }
}
