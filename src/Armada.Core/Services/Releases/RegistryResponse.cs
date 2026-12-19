namespace Armada.Core.Services.Releases
{
    using System;
    using System.Text.Json;

    /// <summary>
    /// What a registry answered to one request.
    /// </summary>
    public sealed class RegistryResponse
    {
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// HTTP status.
        /// </summary>
        public int Status { get; init; }

        /// <summary>
        /// Body.
        /// </summary>
        public byte[] Body { get; init; } = Array.Empty<byte>();

        /// <summary>
        /// Digest a container registry names in a header, or null.
        /// </summary>
        public string? Digest { get; init; }

        /// <summary>
        /// Where an upload goes on, or null.
        /// </summary>
        public Uri? Location { get; init; }

        /// <summary>
        /// Address a bearer token comes from, or null.
        /// </summary>
        public string? BearerChallenge { get; init; }

        /// <summary>
        /// Whether the status says the request worked.
        /// </summary>
        public bool Success
        {
            get { return Status >= 200 && Status < 300; }
        }

        /// <summary>
        /// Whether the registry refused the caller.
        /// </summary>
        public bool Refused
        {
            get { return Status == 401 || Status == 403; }
        }

        /// <summary>
        /// Read the body as JSON.
        /// </summary>
        /// <typeparam name="T">Type.</typeparam>
        /// <returns>The value.</returns>
        /// <exception cref="JsonException">Thrown when it is not JSON of that shape.</exception>
        public T Read<T>() where T : class
        {
            return JsonSerializer.Deserialize<T>(Body, _Json) ?? throw new JsonException("The answer is empty.");
        }
    }
}
