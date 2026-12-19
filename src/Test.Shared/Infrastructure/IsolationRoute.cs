namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// A route with a parameter, and the seeded record that fills it.
    /// </summary>
    public sealed class IsolationRoute
    {
        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; set; } = "GET";

        /// <summary>
        /// Route template without the version prefix.
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// Key of the seeded record, or null when the route is about something else.
        /// </summary>
        public string? Record { get; set; } = null;
    }
}
