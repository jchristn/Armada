namespace Armada.Server.Mcp
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Services.Secrets;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// Takes delivered secret values out of what a run hands to a tool (AG-8.7), so a message, a memory, a submission, a proposal
    /// or an artifact never stores one, whichever tool it came through.
    /// </summary>
    internal static class McpDeliveredSecrets
    {
        /// <summary>
        /// Wrap a registration so every handler receives cleaned arguments.
        /// </summary>
        /// <param name="register">Inner registration.</param>
        /// <returns>Wrapping registration.</returns>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        internal static RegisterToolDelegate Decorate(RegisterToolDelegate register)
        {
            ArgumentNullException.ThrowIfNull(register);
            return (name, description, inputSchema, handler) =>
            {
                if (handler == null)
                {
                    register(name, description, inputSchema, handler!);
                    return;
                }

                Func<JsonElement?, Task<object>> cleaned = args => handler(Clean(args));
                register(name, description, inputSchema, cleaned);
            };
        }

        /// <summary>
        /// The arguments without any delivered value.
        /// </summary>
        /// <param name="args">Arguments.</param>
        /// <returns>The same arguments, or a cleaned copy.</returns>
        internal static JsonElement? Clean(JsonElement? args)
        {
            if (!args.HasValue || args.Value.ValueKind == JsonValueKind.Undefined) return args;
            string clean = DeliveredSecrets.Redact(args.Value.GetRawText(), out bool redacted);
            return redacted ? JsonSerializer.Deserialize<JsonElement>(clean) : args;
        }
    }
}
