namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a rollup row is kept by, and so what its numbers can be filtered by.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightDimensionEnum
    {
        /// <summary>The root executive.</summary>
        Executive = 0,
        /// <summary>The employee.</summary>
        Employee = 1,
        /// <summary>The duty.</summary>
        Duty = 2,
        /// <summary>The captain.</summary>
        Captain = 3,
        /// <summary>The runtime login.</summary>
        Login = 4,
        /// <summary>The vessel.</summary>
        Vessel = 5,
        /// <summary>The revision of the employee's definition.</summary>
        Revision = 6
    }
}
