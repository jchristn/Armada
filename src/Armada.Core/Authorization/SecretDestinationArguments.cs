namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The arguments of a tool that can name a secret or the record that holds one, for <see cref="SecretDestinationRule"/>.
    /// </summary>
    internal sealed class SecretDestinationArguments
    {
        /// <summary>
        /// Notification endpoint that changes.
        /// </summary>
        public string? EndpointId { get; set; } = null;

        /// <summary>
        /// Tool server that changes, by id or name.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// Registry that changes.
        /// </summary>
        public string? RegistryId { get; set; } = null;

        /// <summary>
        /// Workflow profile that changes.
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Credential of a notification endpoint.
        /// </summary>
        public string? CredentialSecret { get; set; } = null;

        /// <summary>
        /// Key of a registry.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// Environment of a tool server.
        /// </summary>
        public List<ToolServerSecretReference>? Environment { get; set; } = null;

        /// <summary>
        /// Headers of a tool server.
        /// </summary>
        public List<ToolServerSecretReference>? Headers { get; set; } = null;

        /// <summary>
        /// Inputs of a workflow profile.
        /// </summary>
        public List<WorkflowInputReference>? RequiredInputs { get; set; } = null;

        /// <summary>
        /// Whether a secret is named.
        /// </summary>
        public bool NamesSecret
        {
            get
            {
                return !String.IsNullOrWhiteSpace(CredentialSecret) || !String.IsNullOrWhiteSpace(SecretId) || Environment?.Count > 0 || Headers?.Count > 0
                    || RequiredInputs != null && RequiredInputs.Any(SecretDestination.IsSecret);
            }
        }
    }
}
