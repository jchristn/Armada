namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Remote;

    /// <summary>
    /// The MCP tools of peers and remote employees (AG-4.24): add_remote_employee, refresh_remote_agent_card and remove_peer.
    /// The list of peers is the enumerate type peers. Registering or widening a peer and accepting a changed card are a
    /// person's acts, with no tool.
    /// </summary>
    public static class McpRemoteTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="peers">Peer service, or null when the server has none.</param>
        /// <param name="remotes">Remote employee service, or null when the server has none.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, PeerService? peers, RemoteEmployeeService? remotes)
        {
            ArgumentNullException.ThrowIfNull(register);

            register("add_remote_employee",
                "Hire an agent outside Armada as a remote employee, or accept one a peer announced (give its employeeId). For A2A, its Agent Card is fetched from endpoint and its signature checked; "
                + "for MCP, mcpTool names the tool that takes the work. A remote employee takes duties that need no repository (not Build, Test or Manage) and manages no one. Needs your Hire authority. "
                + "Sending it work afterwards needs ConsultOutside for it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "A draft employee a peer announced, to accept (emp_ prefix). Leave out to add a new one" },
                        name = new { type = "string", description = "Name; defaults to the card's" },
                        description = new { type = "string", description = "Description; defaults to the card's" },
                        protocol = new { type = "string", @enum = Enum.GetNames<RemoteProtocolEnum>(), description = "A2A or Mcp" },
                        endpoint = new { type = "string", description = "The agent's base URL (A2A) or MCP endpoint" },
                        mcpTool = new { type = "string", description = "For MCP: the tool that takes the work" },
                        credentialSecretId = new { type = "string", description = "Secret in the vault sent to that agent as its bearer token" },
                        duties = new { type = "array", items = new { type = "string", @enum = Enum.GetNames<DutyEnum>() }, description = "Duties" },
                        parentEmployeeId = new { type = "string", description = "Manager (emp_ prefix)" },
                        reason = new { type = "string", description = "Why" }
                    }
                },
                async args =>
                {
                    if (remotes == null) return McpToolError.Unavailable("Remote employees are not available on this server.");
                    McpRemoteToolArgs request = Read(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (!String.IsNullOrWhiteSpace(request.EmployeeId))
                        return await remotes.HireAsync(caller, request.EmployeeId, new RemoteHireRequest { ParentEmployeeId = request.ParentEmployeeId, Duties = request.Duties, Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (request.Protocol == null || String.IsNullOrWhiteSpace(request.Endpoint)) return McpToolError.InvalidArgument("protocol and endpoint are required to add a remote employee; employeeId to accept an announced one.");
                    RemoteEmployeeRequest body = new RemoteEmployeeRequest
                    {
                        Name = request.Name, Description = request.Description, Protocol = request.Protocol.Value, Endpoint = request.Endpoint, McpTool = request.McpTool,
                        CredentialSecretId = request.CredentialSecretId, Duties = request.Duties, ParentEmployeeId = request.ParentEmployeeId, Reason = request.Reason
                    };
                    return await remotes.AddAsync(caller, body, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("refresh_remote_agent_card",
                "Fetch a remote employee's Agent Card now. A changed card is kept aside and shown as a list of changes; the employee takes no work until a person accepts it. Needs ConsultOutside for the employee.",
                new { type = "object", properties = new { employeeId = new { type = "string", description = "Remote employee (emp_ prefix)" } }, required = new[] { "employeeId" } },
                async args =>
                {
                    if (remotes == null) return McpToolError.Unavailable("Remote employees are not available on this server.");
                    McpRemoteToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EmployeeId)) return McpToolError.InvalidArgument("employeeId is required");
                    return await remotes.RefreshAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("remove_peer",
                "Remove a peer: its credential stops working at once, and the tasks it sent stay in the audit trail. List peers with enumerate entityType peers. A person or a tenant admin's session does it.",
                new { type = "object", properties = new { peerId = new { type = "string", description = "Peer (apr_ prefix)" } }, required = new[] { "peerId" } },
                async args =>
                {
                    if (peers == null) return McpToolError.Unavailable("Peers are not available on this server.");
                    McpRemoteToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.PeerId)) return McpToolError.InvalidArgument("peerId is required");
                    return await peers.RemoveAsync(McpToolHelpers.ResolveCallerContext(), request.PeerId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static McpRemoteToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<McpRemoteToolArgs>(args.Value, _JsonOptions) ?? new McpRemoteToolArgs() : new McpRemoteToolArgs();
        }
    }
}
