namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Nodes;
    using Armada.Core.Services;

    /// <summary>
    /// A built-in quick action offered by the composer of a conversation, with its argument schema.
    /// </summary>
    public class ConversationAction
    {
        #region Public-Members

        /// <summary>
        /// Stable name, for example dispatch (the command without the slash).
        /// </summary>
        public string Name
        {
            get => _Name;
            set => _Name = value ?? String.Empty;
        }

        /// <summary>
        /// Slash command, for example /dispatch.
        /// </summary>
        public string Command
        {
            get => _Command;
            set => _Command = value ?? String.Empty;
        }

        /// <summary>
        /// Display title.
        /// </summary>
        public string Title
        {
            get => _Title;
            set => _Title = value ?? String.Empty;
        }

        /// <summary>
        /// One-line description.
        /// </summary>
        public string Description
        {
            get => _Description;
            set => _Description = value ?? String.Empty;
        }

        /// <summary>
        /// MCP tool the form submits through POST .../actions.
        /// </summary>
        public string ToolName
        {
            get => _ToolName;
            set => _ToolName = value ?? String.Empty;
        }

        /// <summary>
        /// Whether the tool is on the read-only allowlist (never needs approval).
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Whether the tool requires a tenant admin.
        /// </summary>
        public bool RequiresTenantAdmin { get; set; } = false;

        /// <summary>
        /// Form fields, in display order.
        /// </summary>
        [CollectionBound(16, Reason = "Arguments of the code-defined quick action catalog (ConversationActionCatalog); no action declares more than a handful.")]
        public List<ConversationActionArgument> Arguments
        {
            get => _Arguments;
            set => _Arguments = value ?? new List<ConversationActionArgument>();
        }

        /// <summary>
        /// JSON schema of the tool arguments (type object, properties, required), or null.
        /// </summary>
        [CollectionBound(3, Reason = "ConversationActionCatalog.BuildSchema writes exactly type, properties, and required.")]
        public JsonObject? ArgumentsSchema { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Name = String.Empty;
        private string _Command = String.Empty;
        private string _Title = String.Empty;
        private string _Description = String.Empty;
        private string _ToolName = String.Empty;
        private List<ConversationActionArgument> _Arguments = new List<ConversationActionArgument>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationAction()
        {
        }

        #endregion
    }
}
