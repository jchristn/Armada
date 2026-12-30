namespace Armada.Server.Mcp.Tools
{
    /// <summary>
    /// Arguments of get_secret.
    /// </summary>
    internal sealed class SecretGetToolArgs
    {
        /// <summary>
        /// The secret, by id or name.
        /// </summary>
        public string? Secret { get; set; } = null;

        /// <summary>
        /// What it is for, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
