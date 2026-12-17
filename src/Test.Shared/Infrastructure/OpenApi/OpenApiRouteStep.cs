namespace Test.Shared.Infrastructure.OpenApi
{
    using System;

    /// <summary>
    /// One call of <see cref="OpenApiRouteTour"/>.
    /// </summary>
    public sealed class OpenApiRouteStep
    {
        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; }

        /// <summary>
        /// Route template after /api/v1/, with a query string where the route needs one.
        /// </summary>
        public string Route { get; }

        /// <summary>
        /// JSON body, or null. A name in double braces is replaced with the saved value of that name.
        /// </summary>
        public string? Body { get; }

        /// <summary>
        /// Name to save a value of the answer under, or null. A path parameter takes the value saved under the segment
        /// before it: /fleets/{id} takes "fleets".
        /// </summary>
        public string? SaveAs { get; }

        /// <summary>
        /// Where the saved value is in the answer, as property names joined with dots.
        /// </summary>
        public string SavePath { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="route">Route template after /api/v1/.</param>
        /// <param name="body">JSON body, or null.</param>
        /// <param name="saveAs">Name to save a value of the answer under, or null.</param>
        /// <param name="savePath">Where that value is in the answer.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="method"/> or <paramref name="route"/> is null.</exception>
        public OpenApiRouteStep(string method, string route, string? body = null, string? saveAs = null, string savePath = "Id")
        {
            Method = method ?? throw new ArgumentNullException(nameof(method));
            Route = route ?? throw new ArgumentNullException(nameof(route));
            Body = body;
            SaveAs = saveAs;
            SavePath = savePath ?? throw new ArgumentNullException(nameof(savePath));
        }
    }
}
