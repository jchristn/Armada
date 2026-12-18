namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Reads a multipart/form-data body (RFC 7578) that is already in memory. Strict: a body that does not follow the
    /// format is an <see cref="ArgumentException"/>.
    /// </summary>
    internal static class MultipartFormReader
    {
        #region Public-Methods

        /// <summary>
        /// Most parts in one body.
        /// </summary>
        internal const int MaxParts = 32;

        /// <summary>
        /// Whether a content type is multipart/form-data.
        /// </summary>
        /// <param name="contentType">Content type, or null.</param>
        /// <returns>True when it is.</returns>
        internal static bool IsMultipart(string? contentType)
        {
            return contentType != null && contentType.TrimStart().StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Read the parts.
        /// </summary>
        /// <param name="contentType">Content type with its boundary.</param>
        /// <param name="body">Body.</param>
        /// <returns>The parts in order.</returns>
        /// <exception cref="ArgumentException">Thrown when the body is not multipart/form-data.</exception>
        internal static List<MultipartFormPart> Read(string contentType, byte[]? body)
        {
            string? boundary = Parameter(contentType, "boundary");
            if (String.IsNullOrEmpty(boundary) || boundary.Length > 70) throw new ArgumentException("The multipart body has no valid boundary.", nameof(contentType));
            ReadOnlySpan<byte> rest = body ?? Array.Empty<byte>();
            byte[] delimiter = Encoding.ASCII.GetBytes("--" + boundary);
            byte[] between = Encoding.ASCII.GetBytes("\r\n--" + boundary);
            byte[] blank = Encoding.ASCII.GetBytes("\r\n\r\n");

            int start = rest.IndexOf(delimiter);
            if (start < 0) throw Malformed();
            rest = rest.Slice(start + delimiter.Length);
            List<MultipartFormPart> parts = new List<MultipartFormPart>();
            while (true)
            {
                if (rest.Length >= 2 && rest[0] == '-' && rest[1] == '-') return parts;
                if (rest.Length < 2 || rest[0] != '\r' || rest[1] != '\n') throw Malformed();
                if (parts.Count >= MaxParts) throw new ArgumentException("The multipart body has more than " + MaxParts + " parts.", nameof(body));
                int headerEnd = rest.IndexOf(blank);
                if (headerEnd < 0) throw Malformed();
                string headers = Encoding.UTF8.GetString(rest.Slice(0, headerEnd));
                rest = rest.Slice(headerEnd + blank.Length);

                // An empty part's closing line starts right after the blank line.
                int end = rest.IndexOf(between);
                if (end < 0) throw Malformed();
                parts.Add(Part(headers, rest.Slice(0, end).ToArray()));
                rest = rest.Slice(end + between.Length);
            }
        }

        #endregion

        #region Private-Methods

        private static ArgumentException Malformed()
        {
            return new ArgumentException("The multipart body is not valid multipart/form-data.");
        }

        private static MultipartFormPart Part(string headers, byte[] data)
        {
            string disposition = Header(headers, "Content-Disposition") ?? throw Malformed();
            return new MultipartFormPart
            {
                Name = Parameter(disposition, "name") ?? throw Malformed(),
                FileName = Parameter(disposition, "filename"),
                ContentType = Header(headers, "Content-Type"),
                Data = data
            };
        }

        private static string? Header(string headers, string name)
        {
            string? line = headers.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(h => h.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase));
            return line?.Substring(name.Length + 1).Trim();
        }

        // A parameter of a header value: name=value or name="value" with \" escapes.
        private static string? Parameter(string header, string name)
        {
            int i = header.IndexOf(';');
            while (i >= 0 && i < header.Length)
            {
                i++;
                while (i < header.Length && header[i] == ' ') i++;
                int equals = header.IndexOf('=', i);
                if (equals < 0) return null;
                string key = header.Substring(i, equals - i).Trim();
                StringBuilder value = new StringBuilder();
                i = equals + 1;
                if (i < header.Length && header[i] == '"')
                {
                    i++;
                    while (i < header.Length && header[i] != '"')
                    {
                        if (header[i] == '\\' && i + 1 < header.Length && header[i + 1] == '"') i++;
                        value.Append(header[i++]);
                    }
                }
                else
                {
                    while (i < header.Length && header[i] != ';') value.Append(header[i++]);
                }

                if (String.Equals(key, name, StringComparison.OrdinalIgnoreCase)) return value.ToString().Trim();
                i = header.IndexOf(';', Math.Min(i, header.Length));
            }

            return null;
        }

        #endregion
    }
}
