namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the freeze tools.
    /// </summary>
    internal sealed class FreezeToolArgs : FreezeRequest
    {
        /// <summary>
        /// Freeze to release.
        /// </summary>
        public string? FreezeId { get; set; } = null;
    }
}
