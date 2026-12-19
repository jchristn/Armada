namespace Armada.Core.Services.Releases
{
    using System;

    /// <summary>
    /// The platform of one image of an OCI index.
    /// </summary>
    public sealed class OciPlatform
    {
        /// <summary>
        /// Operating system.
        /// </summary>
        public string? Os { get; set; } = null;

        /// <summary>
        /// Processor architecture.
        /// </summary>
        public string? Architecture { get; set; } = null;

        /// <summary>
        /// Variant of the architecture.
        /// </summary>
        public string? Variant { get; set; } = null;

        /// <inheritdoc />
        public override string ToString()
        {
            return Os + "/" + Architecture + (String.IsNullOrEmpty(Variant) ? "" : "/" + Variant);
        }
    }
}
