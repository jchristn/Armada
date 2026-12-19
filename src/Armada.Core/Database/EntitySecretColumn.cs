namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A 1.x column that held a secret in the clear, and the column that names the vault secret in its place (AG-8.3).
    /// </summary>
    internal sealed class EntitySecretColumn
    {
        /// <summary>
        /// Every such column.
        /// </summary>
        internal static readonly IReadOnlyList<EntitySecretColumn> All = new List<EntitySecretColumn>
        {
            new EntitySecretColumn("model_endpoints", "api_key", "api_key_secret_id", "model-endpoint", "api-key", "API key of model endpoint "),
            new EntitySecretColumn("vessels", "github_token_override", "github_token_secret_id", "vessel", "github-token", "GitHub token of vessel ")
        };

        /// <summary>
        /// The API key of a model endpoint.
        /// </summary>
        internal static EntitySecretColumn ModelEndpointKey => All[0];

        /// <summary>
        /// The GitHub token of a vessel.
        /// </summary>
        internal static EntitySecretColumn VesselToken => All[1];

        internal string Table { get; }

        internal string ClearColumn { get; }

        internal string SecretIdColumn { get; }

        private readonly string _Entity;
        private readonly string _What;
        private readonly string _Description;

        private EntitySecretColumn(string table, string clearColumn, string secretIdColumn, string entity, string what, string description)
        {
            Table = table;
            ClearColumn = clearColumn;
            SecretIdColumn = secretIdColumn;
            _Entity = entity;
            _What = what;
            _Description = description;
        }

        /// <summary>
        /// The name of the secret of one record. The same record always gets the same name, so a repeated write finds it.
        /// </summary>
        /// <param name="recordId">Id of the record.</param>
        /// <returns>The name.</returns>
        internal string SecretName(string recordId)
        {
            return _Entity + "." + recordId + "." + _What;
        }

        /// <summary>
        /// The record a secret name stands for, or null when the name is not one of this column's.
        /// </summary>
        internal string? RecordOf(string secretName)
        {
            string start = _Entity + ".";
            string end = "." + _What;
            return secretName.StartsWith(start, StringComparison.Ordinal) && secretName.EndsWith(end, StringComparison.Ordinal) && secretName.Length > start.Length + end.Length
                ? secretName.Substring(start.Length, secretName.Length - start.Length - end.Length)
                : null;
        }

        /// <summary>
        /// What the secret is for, in words.
        /// </summary>
        /// <param name="recordId">Id of the record.</param>
        /// <returns>The description.</returns>
        internal string Describe(string recordId)
        {
            return _Description + recordId;
        }
    }
}
