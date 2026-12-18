namespace Armada.Server.Mcp
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Core;
    using Voltaic.Mcp;

    /// <summary>
    /// Shows a caller of <c>tools/list</c> only the tools it may call. Voltaic has no hook for it, so the library's own method
    /// is wrapped the way <see cref="McpRequiredArgumentGuard"/> wraps <c>tools/call</c>, and its answer is narrowed.
    /// </summary>
    public static class McpToolListFilter
    {
        #region Public-Members

        /// <summary>
        /// The MCP method this filter wraps.
        /// </summary>
        public const string ToolsListMethod = "tools/list";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Install the filter on the Admiral's MCP server.
        /// </summary>
        /// <param name="server">Server, before it starts to listen.</param>
        /// <param name="authority">Authority service.</param>
        /// <returns>False when the library's method could not be read, and then every caller sees every tool and the check at the
        /// call still holds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Install(McpHttpServer server, AuthorityService authority)
        {
            if (server == null) throw new ArgumentNullException(nameof(server));
            if (authority == null) throw new ArgumentNullException(nameof(authority));
            FieldInfo? field = typeof(McpHttpServer).GetField("_Methods", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(server) is not IDictionary methods || !methods.Contains(ToolsListMethod)) return false;
            if (methods[ToolsListMethod] is not Func<RpcParameters, CancellationToken, Task<object>> original) return false;
            server.RegisterMethod(ToolsListMethod, async (RpcParameters? parameters, CancellationToken token) =>
            {
                object answer = await original(parameters!, token).ConfigureAwait(false);
                if (answer is not McpListToolsResult list) return answer;
                AuthContext caller = McpToolHelpers.ResolveCallerContext();
                HashSet<string> shown = await authority.ListToolsAsync(caller, list.Tools.Select(t => t.Name).Where(name => !McpRunScope.IsReadOutsideRun(caller, name)), token).ConfigureAwait(false);
                list.Tools = list.Tools.Where(t => shown.Contains(t.Name)).ToList();
                return list;
            });
            return true;
        }

        #endregion
    }
}
