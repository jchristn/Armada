namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Enums;

    internal sealed class ExposureToolArgs
    {
        /// <summary>
        /// Employee whose exposure changes.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The exposure.
        /// </summary>
        public EmployeeExposureEnum? Exposure { get; set; } = null;
    }
}
