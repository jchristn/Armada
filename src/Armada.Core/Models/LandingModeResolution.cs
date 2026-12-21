namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>The configured mode and the level that supplies it, before landing holds apply.</summary>
    public sealed class LandingModeResolution
    {
        /// <summary>The configured landing mode.</summary>
        public LandingModeEnum Mode { get; set; }

        /// <summary>Voyage, Vessel, Server, or BuiltInDefault.</summary>
        public string Source { get; set; } = "BuiltInDefault";
    }
}
