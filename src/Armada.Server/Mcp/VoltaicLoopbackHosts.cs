namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Reflection;
    using Armada.Core.Services;
    using Voltaic.Mcp;

    /// <summary>
    /// Lets an MCP listener bound to one loopback name answer to all of them: <c>localhost</c>, <c>127.0.0.1</c> and <c>[::1]</c>.
    /// </summary>
    /// <remarks>
    /// Voltaic gap (2.7.0): McpHttpServer takes one host name, and .NET binds <c>localhost</c> to the first address it resolves
    /// to, which is ::1 on macOS. A client that was given http://127.0.0.1 was then refused, while the REST port answered.
    /// Until Voltaic takes several host names, this class adds the others to its private listener by reflection. When the field
    /// is missing, or an address cannot be bound, the listener keeps the name it has.
    /// </remarks>
    internal static class VoltaicLoopbackHosts
    {
        private const string _FieldName = "_Listener";

        private static readonly string[] _Hosts = new string[] { "localhost", "127.0.0.1", "[::1]" };

        /// <summary>
        /// Add the other loopback names to a server that listens on one of them.
        /// </summary>
        /// <param name="server">The server, after it started to listen.</param>
        /// <param name="hostname">The host name it was bound with.</param>
        /// <param name="port">Its port.</param>
        /// <returns>The names that could not be added, each with its reason. Empty when the host is not a loopback name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        internal static List<string> AddMissing(McpHttpServer server, string? hostname, int port)
        {
            ArgumentNullException.ThrowIfNull(server);
            List<string> failed = new List<string>();
            if (!ArmadaMcpConfigBuilder.IsLoopbackHost(hostname)) return failed;
            HttpListener? listener = ListenerOf(server);
            if (listener == null)
            {
                failed.Add("the listener of the MCP library could not be read");
                return failed;
            }

            foreach (string host in _Hosts)
            {
                string prefix = "http://" + host + ":" + port + "/";
                try
                {
                    if (!listener.Prefixes.Contains(prefix)) listener.Prefixes.Add(prefix);
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is System.Net.Sockets.SocketException || ex is ArgumentException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
                {
                    failed.Add(host + " (" + ex.Message + ")");
                }
            }

            return failed;
        }

        /// <summary>
        /// The listener a server holds.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <returns>The listener, or null when this version of the library keeps it elsewhere.</returns>
        internal static HttpListener? ListenerOf(McpHttpServer server)
        {
            return typeof(McpHttpServer).GetField(_FieldName, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(server) as HttpListener;
        }
    }
}
