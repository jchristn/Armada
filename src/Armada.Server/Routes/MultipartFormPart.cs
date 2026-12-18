namespace Armada.Server.Routes
{
    /// <summary>
    /// One part of a multipart/form-data body.
    /// </summary>
    internal sealed class MultipartFormPart
    {
        /// <summary>
        /// Field name.
        /// </summary>
        internal string Name { get; init; } = "";

        /// <summary>
        /// File name, or null for a plain field.
        /// </summary>
        internal string? FileName { get; init; } = null;

        /// <summary>
        /// Content type of the part, or null.
        /// </summary>
        internal string? ContentType { get; init; } = null;

        /// <summary>
        /// The bytes.
        /// </summary>
        internal byte[] Data { get; init; } = System.Array.Empty<byte>();
    }
}
