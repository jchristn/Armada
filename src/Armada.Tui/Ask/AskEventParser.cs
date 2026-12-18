namespace Armada.Tui.Ask
{
    using System;
    using System.Text.Json.Nodes;
    using Armada.Client.Socket;
    using Armada.Core.Models;

    /// <summary>
    /// Turns raw socket messages into <see cref="AskEvent"/> values (the dashboard's <c>parseAskEvent</c>): payloads are
    /// read case-insensitively, the thread id falls back to the nested entity's own thread id, and events missing what
    /// they need (a turn id, a delta, a thread) are dropped. Thread-safe (stateless).
    /// </summary>
    public static class AskEventParser
    {
        #region Public-Methods

        /// <summary>
        /// Parse a socket message, or return null when it is not a usable Ask event.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <returns>Event or null.</returns>
        public static AskEvent? Parse(ArmadaSocketMessage? message)
        {
            if (message == null || String.IsNullOrEmpty(message.Type)) return null;
            if (message.Data == null || !(message.Data is JsonObject)) return null;
            switch (message.Type)
            {
                case ArmadaEventTypes.ConversationChunk:
                case ArmadaEventTypes.ConversationThinking:
                    return ParseDelta(message);
                case ArmadaEventTypes.ConversationTool:
                    return ParseTool(message);
                case ArmadaEventTypes.TurnChanged:
                    return ParseTurn(message);
                case ArmadaEventTypes.ConversationMessage:
                    return ParseMessage(message);
                case ArmadaEventTypes.EmployeeInboxChanged:
                    return ParseInbox(message);
                case ArmadaEventTypes.ProposalChanged:
                    return ParseProposal(message);
                case ArmadaEventTypes.ConversationWork:
                    return ParseWork(message);
                case ArmadaEventTypes.ConversationChanged:
                    return ParseThread(message);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Text of a JSON node: a string value as-is, anything else as compact JSON, null for null.
        /// </summary>
        /// <param name="node">Node.</param>
        /// <returns>Text or null.</returns>
        public static string? NodeText(JsonNode? node)
        {
            if (node == null) return null;
            if (node is JsonValue value && value.TryGetValue<string>(out string? s)) return s;
            return node.ToJsonString();
        }

        #endregion

        #region Private-Methods

        private static AskEvent? ParseDelta(ArmadaSocketMessage message)
        {
            ConversationDeltaEvent? data = message.GetData<ConversationDeltaEvent>();
            if (data == null || String.IsNullOrEmpty(data.ConversationId) || String.IsNullOrEmpty(data.TurnId) || String.IsNullOrEmpty(data.Delta)) return null;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = data.ConversationId!;
            e.TurnId = data.TurnId!;
            e.Delta = data.Delta!;
            return e;
        }

        private static AskEvent? ParseTool(ArmadaSocketMessage message)
        {
            ConversationToolEvent? data = message.GetData<ConversationToolEvent>();
            if (data == null || String.IsNullOrEmpty(data.ConversationId) || String.IsNullOrEmpty(data.TurnId)) return null;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = data.ConversationId!;
            e.TurnId = data.TurnId!;
            e.ToolPhase = data.Phase;
            e.ToolId = data.Id;
            e.ToolName = data.Name;
            e.ToolArguments = NodeText(data.Arguments);
            e.ToolResult = NodeText(data.Result);
            e.ToolOk = data.Ok;
            e.ToolElapsedMs = data.ElapsedMs;
            e.ToolPermissionDenied = data.PermissionDenied;
            return e;
        }

        private static AskEvent? ParseTurn(ArmadaSocketMessage message)
        {
            TurnChangedEvent? data = message.GetData<TurnChangedEvent>();
            if (data == null || String.IsNullOrEmpty(data.ConversationId) || String.IsNullOrEmpty(data.TurnId)) return null;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = data.ConversationId!;
            e.TurnId = data.TurnId!;
            e.State = data.State ?? TurnPhaseEnum.Started;
            e.MessageId = String.IsNullOrEmpty(data.MessageId) ? null : data.MessageId;
            e.Error = !String.IsNullOrEmpty(data.Error) ? data.Error : (String.IsNullOrEmpty(data.ErrorText) ? null : data.ErrorText);
            return e;
        }

        private static AskEvent? ParseInbox(ArmadaSocketMessage message)
        {
            EmployeeInboxEvent? data = message.GetData<EmployeeInboxEvent>();
            if (data == null || String.IsNullOrEmpty(data.ConversationId)) return null;
            return new AskEvent { Type = message.Type!, ConversationId = data.ConversationId!, QueuedMessageIds = data.QueuedMessageIds ?? new System.Collections.Generic.List<string>(), WaitDetail = data.WaitDetail };
        }

        private static AskEvent? ParseMessage(ArmadaSocketMessage message)
        {
            ConversationMessageEvent? data = message.GetData<ConversationMessageEvent>();
            if (data == null || data.Message == null) return null;
            string conversationId = First(data.ConversationId, data.Message.ConversationId);
            if (conversationId.Length == 0) return null;
            if (String.IsNullOrEmpty(data.Message.ConversationId)) data.Message.ConversationId = conversationId;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = conversationId;
            e.Message = data.Message;
            return e;
        }

        private static AskEvent? ParseProposal(ArmadaSocketMessage message)
        {
            ProposalEvent? data = message.GetData<ProposalEvent>();
            if (data == null || data.Proposal == null) return null;
            string conversationId = First(data.ConversationId, data.Proposal.ConversationId);
            if (conversationId.Length == 0) return null;
            if (String.IsNullOrEmpty(data.Proposal.ConversationId)) data.Proposal.ConversationId = conversationId;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = conversationId;
            e.Proposal = data.Proposal;
            return e;
        }

        private static AskEvent? ParseWork(ArmadaSocketMessage message)
        {
            TrackedWorkEvent? data = message.GetData<TrackedWorkEvent>();
            if (data == null) return null;
            string conversationId = First(data.ConversationId, data.TrackedWork?.ConversationId);
            if (conversationId.Length == 0) conversationId = First(data.Snapshot?.ConversationId, null);
            if (conversationId.Length == 0) return null;
            string workId = First(data.TrackedWorkId, First(data.Snapshot?.TrackedWorkId, data.TrackedWork?.Id));
            if (workId.Length == 0) return null;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = conversationId;
            e.TrackedWorkId = workId;
            e.Snapshot = data.Snapshot;
            e.TrackedWork = data.TrackedWork;
            return e;
        }

        private static AskEvent? ParseThread(ArmadaSocketMessage message)
        {
            ConversationChangedEvent? data = message.GetData<ConversationChangedEvent>();
            if (data == null || data.Conversation == null) return null;
            string conversationId = First(data.ConversationId, data.Conversation.Id);
            if (conversationId.Length == 0) return null;
            if (String.IsNullOrEmpty(data.Conversation.Id)) data.Conversation.Id = conversationId;
            AskEvent e = new AskEvent();
            e.Type = message.Type;
            e.ConversationId = conversationId;
            e.Thread = data.Conversation;
            return e;
        }

        private static string First(string? a, string? b)
        {
            if (!String.IsNullOrEmpty(a)) return a!;
            if (!String.IsNullOrEmpty(b)) return b!;
            return "";
        }

        #endregion
    }
}
