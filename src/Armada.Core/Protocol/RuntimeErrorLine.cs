namespace Armada.Core.Protocol
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The error fields a harness prints as one JSON line: a Mux <c>error</c> event (<c>eventType</c>, <c>code</c>,
    /// <c>message</c>), a Mux probe result (<c>success</c> false, <c>errorCode</c>, <c>errorMessage</c>), or a Codex
    /// <c>error</c> event (<c>type</c>, <c>message</c>).
    /// </summary>
    public class RuntimeErrorLine
    {
        #region Public-Members

        /// <summary>
        /// Mux event type, or null.
        /// </summary>
        [JsonPropertyName("eventType")]
        public string? EventType { get; set; } = null;

        /// <summary>
        /// Event type of other harnesses (Codex), or null.
        /// </summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>
        /// Whether the command succeeded (Mux probe), or null.
        /// </summary>
        [JsonPropertyName("success")]
        public bool? Success { get; set; } = null;

        /// <summary>
        /// Error code of an error event, or null.
        /// </summary>
        [JsonPropertyName("code")]
        public string? Code { get; set; } = null;

        /// <summary>
        /// Error code of a probe result, or null.
        /// </summary>
        [JsonPropertyName("errorCode")]
        public string? ErrorCode { get; set; } = null;

        /// <summary>
        /// Message of an error event, or null.
        /// </summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; } = null;

        /// <summary>
        /// Message of a probe result, or null.
        /// </summary>
        [JsonPropertyName("errorMessage")]
        public string? ErrorMessage { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The error a line reports, as "message (code)", or null when the line is not a harness error.
        /// </summary>
        /// <param name="line">Raw line.</param>
        /// <returns>The error, or null.</returns>
        public static string? Describe(string? line)
        {
            if (!RuntimeStreamJson.TryDeserializeLine<RuntimeErrorLine>(line, out RuntimeErrorLine? parsed) || parsed == null) return null;

            bool errorEvent = String.Equals(parsed.EventType, "error", StringComparison.Ordinal)
                || String.Equals(parsed.Type, "error", StringComparison.Ordinal);
            string? message = errorEvent ? (parsed.Message ?? parsed.ErrorMessage) : (parsed.Success == false ? parsed.ErrorMessage ?? parsed.Message : null);
            if (String.IsNullOrWhiteSpace(message)) return null;

            string? code = parsed.Code ?? parsed.ErrorCode;
            return message!.Trim() + (String.IsNullOrWhiteSpace(code) || message.Contains(code!, StringComparison.Ordinal) ? "" : " (" + code + ")");
        }

        #endregion
    }
}
