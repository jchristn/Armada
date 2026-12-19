namespace Armada.Server.A2A
{
    using System;

    /// <summary>
    /// The id of an employee as an A2A agent: its tenant id and its handle, joined by a slash, which is also the end of its
    /// address (<c>/a2a/{tenant}/{handle}</c>).
    /// </summary>
    internal static class A2AAgentIds
    {
        internal static string Of(string tenantId, string handle)
        {
            return tenantId + "/" + handle;
        }

        internal static bool TryParse(string? agentId, out string tenantId, out string handle)
        {
            tenantId = String.Empty;
            handle = String.Empty;
            if (String.IsNullOrEmpty(agentId)) return false;
            int slash = agentId.IndexOf('/');
            if (slash <= 0 || slash == agentId.Length - 1 || agentId.IndexOf('/', slash + 1) >= 0) return false;
            tenantId = agentId.Substring(0, slash);
            handle = agentId.Substring(slash + 1);
            return true;
        }
    }
}
