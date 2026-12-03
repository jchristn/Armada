namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why two slices of one plan may not run at the same time (R17-5.11), or <see cref="None"/> when they may.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SliceOverlapKindEnum
    {
        /// <summary>The slices are disjoint and may run concurrently.</summary>
        None,

        /// <summary>One slice depends on the other, directly or through its parents.</summary>
        Dependency,

        /// <summary>A slice names no owned paths, so it could touch anything.</summary>
        EmptyOwnedPaths,

        /// <summary>The slices' owned paths overlap.</summary>
        OwnedPaths,

        /// <summary>One slice owns a path the other reads.</summary>
        OwnedRead
    }
}
