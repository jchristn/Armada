namespace Armada.Server.Records
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Mcp;
    using ArmadaConstants = Armada.Core.Constants;

    /// <summary>
    /// What the Admiral records around every MCP call: whose work it is, its idempotency key, the agent audit, and the act
    /// of a person it stands for. It wraps the whole dispatch, so a refusal and a proposal are recorded like an act, and a
    /// repeat that is answered from its key is not.
    /// </summary>
    internal sealed class McpCallRecords
    {
        #region Private-Members

        private readonly AgentAuditService _Audit;
        private readonly AttentionService _Attention;
        private readonly IdempotencyService _Idempotency;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="audit">Agent audit.</param>
        /// <param name="attention">Attention ledger.</param>
        /// <param name="idempotency">Idempotency keys.</param>
        internal McpCallRecords(AgentAuditService audit, AttentionService attention, IdempotencyService idempotency)
        {
            _Audit = audit ?? throw new ArgumentNullException(nameof(audit));
            _Attention = attention ?? throw new ArgumentNullException(nameof(attention));
            _Idempotency = idempotency ?? throw new ArgumentNullException(nameof(idempotency));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The schema a tool is listed with: the tool's own, with the idempotency key when the tool takes one.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="inputSchema">The tool's own schema.</param>
        /// <returns>The schema.</returns>
        internal static object SchemaOf(string name, object inputSchema)
        {
            IdempotencyDeclaration? declaration = IdempotencyRegistry.FindTool(name);
            if (declaration == null || !declaration.TakesKey) return inputSchema;
            if (JsonSerializer.SerializeToNode(inputSchema) is not JsonObject schema) return inputSchema;
            if (schema["properties"] is not JsonObject properties)
            {
                properties = new JsonObject();
                schema["properties"] = properties;
            }

            properties[ArmadaConstants.IdempotencyKeyArgument] = new JsonObject { ["type"] = "string", ["description"] = "Unique key of this call. A retry with the same key runs nothing twice" };
            return schema;
        }

        /// <summary>
        /// Wrap a tool's handler, with everything that decides about the call inside it.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="handler">The handler.</param>
        /// <returns>The wrapped handler.</returns>
        internal Func<JsonElement?, Task<object>> Wrap(string name, Func<JsonElement?, Task<object>> handler)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            ArgumentNullException.ThrowIfNull(handler);
            ResourceOperationEnum operation = McpToolAuthorizationRegistry.GetOrDefault(name).Operation;
            IdempotencyDeclaration? declaration = IdempotencyRegistry.FindTool(name);
            AttentionRule? rule = AttentionRules.FindTool(name);

            return async (JsonElement? args) =>
            {
                AuthContext caller = McpToolHelpers.ResolveCallerContext();
                using (WorkContext.Push(WorkAttribution.Of(caller)))
                {
                    Func<JsonElement?, Task<object>> recorded = sent => RecordAsync(caller, name, operation, rule, sent, handler);
                    if (declaration == null || !declaration.TakesKey) return await recorded(args).ConfigureAwait(false);
                    JsonElement? rest = WithoutKey(args, out string? key);
                    return key == null ? await recorded(args).ConfigureAwait(false) : await RunOnceAsync(caller, name, declaration, key, rest, recorded).ConfigureAwait(false);
                }
            };
        }

        #endregion

        #region Private-Methods

        private async Task<object> RecordAsync(AuthContext caller, string name, ResourceOperationEnum operation, AttentionRule? rule, JsonElement? args, Func<JsonElement?, Task<object>> handler)
        {
            if (AgentAuditService.Audits(caller))
            {
                string? sent = args?.GetRawText();
                return await _Audit.RunAsync(caller, name, operation, sent, () => AskActionService.Describe(name, sent), () => handler(args)).ConfigureAwait(false);
            }

            if (rule == null || !AttentionService.IsPerson(caller)) return await handler(args).ConfigureAwait(false);
            AttentionSignals signals = new AttentionSignals { Client = AttentionClientEnum.Mcp };
            AttentionEvent? attention = await _Attention.BeginAsync(caller, rule, Argument(args, rule.ToolArgument), signals).ConfigureAwait(false);
            object answer = await handler(args).ConfigureAwait(false);
            if (answer is not McpToolError) await _Attention.CommitAsync(attention).ConfigureAwait(false);
            return answer;
        }

        private async Task<object> RunOnceAsync(AuthContext caller, string name, IdempotencyDeclaration declaration, string key, JsonElement? args, Func<JsonElement?, Task<object>> call)
        {
            if (!IdempotencyService.IsValidKey(key))
                return McpToolError.InvalidArgument(ArmadaConstants.IdempotencyKeyArgument + " must be 1 to " + IdempotencyService.MaxKeyLength + " printable ASCII characters.");

            bool credential = declaration.Mode == IdempotencyModeEnum.CredentialAnswer;
            IdempotencyClaim claim = await _Idempotency.ClaimAsync(caller, key, name, args?.GetRawText()).ConfigureAwait(false);
            switch (claim.Outcome)
            {
                case IdempotencyOutcomeEnum.Run:
                    break;
                case IdempotencyOutcomeEnum.Replay:
                    return Replay(claim.Record, credential);
                case IdempotencyOutcomeEnum.Conflict:
                    return McpToolError.Conflict(IdempotencyService.RefusalOf(claim), "IdempotencyConflict");
                case IdempotencyOutcomeEnum.InProgress:
                    return McpToolError.Unavailable(IdempotencyService.RefusalOf(claim));
                default:
                    return McpToolError.Conflict(IdempotencyService.RefusalOf(claim));
            }

            object? answer = null;
            bool safe = !credential;
            try
            {
                using (IdempotentCall.Begin(out IdempotentCall current))
                {
                    answer = await call(args).ConfigureAwait(false);
                    safe |= current.AnswerCarriesNoCredential;
                }
            }
            finally
            {
                if (answer == null || answer is McpToolError) await _Idempotency.ReleaseAsync(claim.Record).ConfigureAwait(false);
            }

            if (answer is not McpToolError) await _Idempotency.CompleteAsync(claim.Record, null, JsonSerializer.Serialize(answer), safe).ConfigureAwait(false);
            return answer;
        }

        // A result has no header, so a replay says so in a second text beside the first answer.
        private static object Replay(IdempotencyRecord record, bool credential)
        {
            string answer = record.Answer ?? JsonSerializer.Serialize(IdempotencyService.NoticeOf(record, credential));
            McpToolCallResult result = McpToolCallResult.FromText(answer);
            result.Content.Add(McpToolCallResult.FromText("{\"idempotencyReplayed\":true}").Content[0]);
            return result;
        }

        private static JsonElement? WithoutKey(JsonElement? args, out string? key)
        {
            key = null;
            if (!args.HasValue || args.Value.ValueKind != JsonValueKind.Object || JsonNode.Parse(args.Value.GetRawText()) is not JsonObject members) return args;
            if (members[ArmadaConstants.IdempotencyKeyArgument] is not JsonValue value) return args;
            key = value.ToString();
            members.Remove(ArmadaConstants.IdempotencyKeyArgument);
            return JsonSerializer.SerializeToElement(members);
        }

        private static string? Argument(JsonElement? args, string? name)
        {
            if (name == null || !args.HasValue || args.Value.ValueKind != JsonValueKind.Object) return null;
            JsonObject? members = JsonNode.Parse(args.Value.GetRawText()) as JsonObject;
            return members?[name]?.ToString();
        }

        #endregion
    }
}
