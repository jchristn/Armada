namespace Armada.Client.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// Quick actions from GET /api/v1/conversations/actions, which may be a bare array or an object wrapper
    /// (<see cref="ConversationActionEnvelope"/>). The shape is chosen by the JSON token type in
    /// <see cref="ConversationActionListConverter"/>, not by inspecting text.
    /// </summary>
    [JsonConverter(typeof(ConversationActionListConverter))]
    public class ConversationActionList
    {
        #region Public-Members

        /// <summary>
        /// Actions. Never null.
        /// </summary>
        public List<ConversationAction> Actions
        {
            get { return _Actions; }
            set { _Actions = value ?? new List<ConversationAction>(); }
        }

        #endregion

        #region Private-Members

        private List<ConversationAction> _Actions = new List<ConversationAction>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationActionList()
        {
        }

        #endregion
    }
}
