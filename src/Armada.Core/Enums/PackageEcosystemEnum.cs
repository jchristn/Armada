namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a package that one repository publishes and another uses comes from (AG-8.16).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PackageEcosystemEnum
    {
        /// <summary>A .NET package.</summary>
        NuGet,

        /// <summary>A JavaScript package.</summary>
        Npm,

        /// <summary>A Python package.</summary>
        PyPi,

        /// <summary>A container image used as a base image.</summary>
        ContainerImage
    }
}
