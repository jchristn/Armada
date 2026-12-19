namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Voltaic.A2A;

    /// <summary>
    /// Push notification configurations of A2A tasks in the database (AG-4.11), so that they outlive a restart. The webhook's
    /// token and credentials are a secret of the tenant in the vault (kind WebhookSecret), deleted with the configuration. A caller sees and changes only the configurations of its own
    /// tasks, which the endpoint checked before it got here. Thread safe.
    /// </summary>
    internal sealed class ArmadaA2APushConfigStore : IA2APushConfigStore
    {
        private const string _SecretPrefix = "a2a-push.";
        private static readonly JsonSerializerOptions _Plain = new JsonSerializerOptions();
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;
        private readonly A2ACallers _Callers;

        internal ArmadaA2APushConfigStore(DatabaseDriver database, ISecretStore secrets, A2ACallers callers)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Callers = callers ?? throw new ArgumentNullException(nameof(callers));
        }

        /// <inheritdoc />
        public async Task SaveAsync(TaskPushNotificationConfig config, A2ACallContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(config);
            ArgumentNullException.ThrowIfNull(context);
            A2AAgentIds.TryParse(context.AgentId, out string tenantId, out string _);
            A2APushConfigRecord record = new A2APushConfigRecord
            {
                TenantId = tenantId.Length == 0 ? null : tenantId,
                AgentId = context.AgentId,
                ProtocolTaskId = config.TaskId,
                ConfigId = config.Id,
                Principal = context.Principal,
                Url = config.PushNotificationConfig.Url
            };
            A2APushSecrets secrets = new A2APushSecrets
            {
                Token = config.PushNotificationConfig.Token,
                Scheme = config.PushNotificationConfig.Authentication?.Scheme,
                Credentials = config.PushNotificationConfig.Authentication?.Credentials
            };
            A2APushConfigRecord? replaced = await FindAsync(context.AgentId, config.TaskId, config.Id, token).ConfigureAwait(false);
            if (record.TenantId != null && (secrets.Token != null || secrets.Scheme != null || secrets.Credentials != null))
            {
                Secret secret = await _Secrets.CreateAsync(record.TenantId, _SecretPrefix + record.Id, SecretKindEnum.WebhookSecret, JsonSerializer.Serialize(secrets, _Plain), "Authenticates the A2A push notifications of task " + config.TaskId + ".", null, token).ConfigureAwait(false);
                record.SecretId = secret.Id;
            }

            await _Database.A2A.SavePushConfigAsync(record, token).ConfigureAwait(false);
            if (replaced != null) await DeleteSecretAsync(replaced, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<TaskPushNotificationConfig?> GetAsync(string taskId, string configId, A2ACallContext context, CancellationToken token = default)
        {
            return (await ListAsync(taskId, context, token).ConfigureAwait(false)).FirstOrDefault(c => c.Id == configId);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TaskPushNotificationConfig>> ListAsync(string taskId, A2ACallContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            // Voltaic lists the configurations for a delivery too, with the same context.
            bool withSecrets = _Callers.Of(context)?.ReadsPushConfigs != true;
            List<TaskPushNotificationConfig> configs = new List<TaskPushNotificationConfig>();
            foreach (A2APushConfigRecord record in await _Database.A2A.EnumeratePushConfigsAsync(context.AgentId, taskId, token).ConfigureAwait(false))
            {
                if (!context.IsHost && !String.Equals(record.Principal, context.Principal, StringComparison.Ordinal)) continue;
                A2APushSecrets secrets = new A2APushSecrets();
                if (withSecrets && !String.IsNullOrEmpty(record.SecretId) && !String.IsNullOrEmpty(record.TenantId))
                {
                    string? plain = await _Secrets.UseAsync(record.TenantId, record.SecretId, token).ConfigureAwait(false);
                    if (plain != null) secrets = JsonSerializer.Deserialize<A2APushSecrets>(plain, _Plain) ?? new A2APushSecrets();
                }

                configs.Add(new TaskPushNotificationConfig
                {
                    Id = record.ConfigId,
                    TaskId = record.ProtocolTaskId,
                    PushNotificationConfig = new PushNotificationConfig
                    {
                        Id = record.ConfigId,
                        Url = record.Url,
                        Token = secrets.Token,
                        Authentication = secrets.Scheme == null ? null : new AuthenticationInfo { Scheme = secrets.Scheme, Credentials = secrets.Credentials }
                    }
                });
            }

            return configs;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string taskId, string configId, A2ACallContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            A2APushConfigRecord? record = await FindAsync(context.AgentId, taskId, configId, token).ConfigureAwait(false);
            await _Database.A2A.DeletePushConfigAsync(context.AgentId, taskId, configId, token).ConfigureAwait(false);
            if (record != null) await DeleteSecretAsync(record, token).ConfigureAwait(false);
        }

        private async Task<A2APushConfigRecord?> FindAsync(string agentId, string taskId, string? configId, CancellationToken token)
        {
            List<A2APushConfigRecord> records = await _Database.A2A.EnumeratePushConfigsAsync(agentId, taskId, token).ConfigureAwait(false);
            return records.FirstOrDefault(r => String.Equals(r.ConfigId, configId ?? String.Empty, StringComparison.Ordinal));
        }

        private async Task DeleteSecretAsync(A2APushConfigRecord record, CancellationToken token)
        {
            if (String.IsNullOrEmpty(record.SecretId) || String.IsNullOrEmpty(record.TenantId)) return;
            await _Secrets.DeleteAsync(record.TenantId, record.SecretId, token).ConfigureAwait(false);
        }
    }
}
