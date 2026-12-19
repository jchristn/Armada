namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.Json;
    using Voltaic.A2A;

    /// <summary>
    /// The text an employee reads of a message. Text and data parts are read, and a file sent in the message when it is text
    /// or JSON. Anything else is refused, as A2A 1.0 (3.1.1) asks, so that the caller knows the employee did not see it.
    /// </summary>
    internal static class A2AMessageText
    {
        internal static string Read(List<Part> parts)
        {
            ArgumentNullException.ThrowIfNull(parts);
            List<string> texts = new List<string>();
            foreach (Part part in parts)
            {
                string? text = part.Text;
                if (part.Url != null) throw Refused("A part names a file by address, which Armada does not fetch. Send its text in the message.");
                if (part.Raw != null)
                {
                    if (!IsText(part.MediaType)) throw Refused("The employee reads text and JSON, not " + (String.IsNullOrEmpty(part.MediaType) ? "a file without a media type" : part.MediaType) + ".");
                    text = Encoding.UTF8.GetString(part.Raw);
                }
                else if (part.Data != null)
                {
                    text = JsonSerializer.Serialize(part.Data);
                }

                if (!String.IsNullOrWhiteSpace(text)) texts.Add(text.Trim());
            }

            return String.Join("\n", texts);
        }

        private static bool IsText(string? mediaType)
        {
            string type = (mediaType ?? String.Empty).Split(';')[0].Trim();
            return type.StartsWith("text/", StringComparison.OrdinalIgnoreCase) || String.Equals(type, "application/json", StringComparison.OrdinalIgnoreCase);
        }

        private static A2AProtocolException Refused(string message)
        {
            return A2AErrors.Refusal(A2AErrorCode.ContentTypeNotSupported, message, "InvalidArgument");
        }
    }
}
