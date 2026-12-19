namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Size of a piece of work by files changed, steps and context needed (AG-6.5). The track record counts first-pass rates by
    /// band, and the measured envelope of an employee is the largest band it passed first time reliably. See
    /// <see cref="Armada.Core.Services.Routing.SizeBands"/> for the limits of each band.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SizeBandEnum
    {
        /// <summary>One file, a few steps, little context.</summary>
        Tiny,
        /// <summary>A few files.</summary>
        Small,
        /// <summary>Up to eight files.</summary>
        Medium,
        /// <summary>Up to twenty files.</summary>
        Large,
        /// <summary>Anything larger.</summary>
        Huge
    }
}
