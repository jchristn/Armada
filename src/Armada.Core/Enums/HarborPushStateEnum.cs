namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a Harbor knows of one push (AG-8.22).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborPushStateEnum
    {
        /// <summary>
        /// It began and may still run.
        /// </summary>
        Running,

        /// <summary>
        /// Its command or its requests ended well.
        /// </summary>
        Succeeded,

        /// <summary>
        /// It ended with an error. The registry may still hold some of it.
        /// </summary>
        Failed,

        /// <summary>
        /// It began, the Harbor stopped, and nobody saw its end.
        /// </summary>
        Unknown,

        /// <summary>
        /// It never began here and cannot begin any more.
        /// </summary>
        Closed
    }
}
