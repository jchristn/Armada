namespace Armada.Server.Mcp
{
    using System;
    using System.Collections;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;
    using Voltaic.Core;
    using Voltaic.Mcp;

    /// <summary>
    /// The one place that reads a method Voltaic already registered on an <see cref="McpHttpServer"/>, so that Armada can wrap
    /// it (the tools/list filter, the employee tools, the required-argument guard) and register the wrapper with
    /// McpHttpServer.RegisterMethod.
    /// </summary>
    /// <remarks>
    /// Voltaic gap (2.7.0): McpHttpServer offers RegisterMethod but no way to read a registered handler, so the built-in
    /// tools/list and tools/call cannot be decorated through the public API. Until Voltaic exposes one (for example a
    /// TryGetMethod), this class reads the private <c>_Methods</c> table by reflection. When the field is missing or its
    /// shape changes, every caller gets null and falls back to Voltaic's own behavior.
    /// </remarks>
    internal static class VoltaicMethodTable
    {
        private const string _FieldName = "_Methods";

        /// <summary>
        /// The handler registered for a method, or null when it cannot be read.
        /// </summary>
        /// <param name="server">The server, before it starts to listen.</param>
        /// <param name="method">The JSON-RPC method, for example tools/list.</param>
        /// <returns>The handler or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null or method is null or empty.</exception>
        internal static Func<RpcParameters, CancellationToken, Task<object>>? Find(McpHttpServer server, string method)
        {
            ArgumentNullException.ThrowIfNull(server);
            ArgumentException.ThrowIfNullOrEmpty(method);
            FieldInfo? field = typeof(McpHttpServer).GetField(_FieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(server) is not IDictionary methods || !methods.Contains(method)) return null;
            return methods[method] as Func<RpcParameters, CancellationToken, Task<object>>;
        }
    }
}
