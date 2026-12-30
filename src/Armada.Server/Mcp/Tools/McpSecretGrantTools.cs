namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Tools for secret grants (AG-8.4), and get_secret, the only tool that returns a value: to the employee it was granted to.
    /// A first grant is a person's act and has no tool.
    /// </summary>
    public static class McpSecretGrantTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registration delegate.</param>
        /// <param name="grants">Secret grants, or null: the tools then answer unavailable.</param>
        /// <param name="fetch">Gives a run the secrets it may have, or null: get_secret then answers unavailable.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, SecretGrantService? grants, SecretFetchService? fetch = null)
        {
            ArgumentNullException.ThrowIfNull(register);
            object fields = new
            {
                secret = new { type = "string", description = "The vault secret, by id (sec_ prefix) or name. Never a value." },
                employeeId = new { type = "string", description = "The employee that receives it: ID (emp_ prefix) or name" },
                toolServerId = new { type = "string", description = "For a grant to a tool server: the tool server the employee holds, by ID (tls_ prefix) or name" },
                scopes = new
                {
                    type = "array", maxItems = SecretGrant.MaxScopes, description = "Where it may be used: at least one Vessel, and for a registry key a Registry",
                    items = new { type = "object", properties = new { kind = new { type = "string", @enum = Enum.GetNames<SecretGrantScopeKindEnum>() }, value = new { type = "string", description = "Id or name, or * for every vessel" } }, required = new[] { "kind", "value" } }
                },
                deliveryMode = new { type = "string", @enum = Enum.GetNames<SecretDeliveryModeEnum>(), description = "How the run gets it. Default EnvironmentVariable" },
                variableName = new { type = "string", description = "The variable that holds the value, or the path of its file" },
                fileName = new { type = "string", description = "DeliveryMode File only: the name of the file" },
                harborId = new { type = "string", description = "A Harbor (hbr_ prefix) that a value the Admiral keeps may be sent to" },
                expiresUtc = new { type = "string", description = "ISO 8601 time when it ends. Default: when yours ends" },
                delegable = new { type = "boolean", description = "Whether the employee may pass it down in turn" },
                sourceGrantId = new { type = "string", description = "Your own grant (sgr_ prefix) to pass down, when you hold more than one" }
            };

            register("get_secret",
                "Get the value of a vault secret (password, token, API key, credential) that you were granted, when a person asks you to use it or your mission needs it. Needs no approval: the grant is the approval. Use the value for that request only, and never repeat it in a reply, a file or a commit. When it is refused, the answer says what to change.",
                new { type = "object", properties = new { secret = new { type = "string", description = "The secret, by name or id (sec_ prefix)" }, reason = new { type = "string", description = "What you need it for (optional)" } }, required = new[] { "secret" } },
                async args =>
                {
                    if (fetch == null) return McpToolError.Unavailable("Secrets are not available on this Admiral.");
                    SecretGetToolArgs asked = args.HasValue ? JsonSerializer.Deserialize<SecretGetToolArgs>(args.Value, _JsonOptions) ?? new SecretGetToolArgs() : new SecretGetToolArgs();
                    AuthorityResult<FetchedSecret> answer = await fetch.GetAsync(McpToolHelpers.ResolveCallerContext(), asked.Secret, asked.Reason, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return answer.Value == null ? Result(answer) : answer.Value.ToAnswer();
                });

            register("grant_secret",
                "Pass a secret you were granted down to an employee below you. Needs a grant of that secret that a person marked as delegable; what you give reaches no further than yours, is used the same way, and ends with it. A first grant is a person's act in the Vault and has no tool. Neither you nor this tool ever sees the value.",
                new { type = "object", properties = fields, required = new[] { "secret", "employeeId", "scopes" } },
                args => RunAsync(grants, async g => Result(await g.GrantAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("preview_secret_grant",
                "Say what grant_secret would do, and change nothing: which open missions would receive the secret, why the others would not, and what protects the value. Never returns a value.",
                new { type = "object", properties = fields, required = new[] { "secret", "employeeId", "scopes" } },
                args => RunAsync(grants, async g => Result(await g.PreviewAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("revoke_secret_grant",
                "Take a secret grant back. You take back the grants you passed down yourself; what was passed down from them stops too. A run that has the value keeps it until it ends. Never returns a value.",
                new { type = "object", properties = new { grantId = new { type = "string", description = "Secret grant ID (sgr_ prefix)" } }, required = new[] { "grantId" } },
                args => RunAsync(grants, async g => Result(await g.RevokeAsync(McpToolHelpers.ResolveCallerContext(), Read(args).GrantId, McpToolHelpers.CallToken).ConfigureAwait(false))));
        }

        private static async Task<object> RunAsync(SecretGrantService? grants, Func<SecretGrantService, Task<object>> act)
        {
            return grants == null ? McpToolError.Unavailable("Secret grants are not available on this Admiral.") : await act(grants).ConfigureAwait(false);
        }

        private static SecretGrantToolArgs Read(JsonElement? args)
        {
            SecretGrantToolArgs request = args.HasValue ? JsonSerializer.Deserialize<SecretGrantToolArgs>(args.Value, _JsonOptions) ?? new SecretGrantToolArgs() : new SecretGrantToolArgs();
            request.Employee = request.EmployeeId;
            request.ToolServer = request.ToolServerId;
            return request;
        }

        private static object Result<T>(AuthorityResult<T> result) where T : class
        {
            if (result.Code != null) AgentActScope.Refused(result.Code);
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok: return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: return McpToolError.NotFound(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: return McpToolError.Forbidden(result.Message, result.Code);
                default: return McpToolError.InvalidArgument(result.Message);
            }
        }
    }
}
