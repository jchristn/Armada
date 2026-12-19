namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using Armada.Core.Services;
    using Voltaic.A2A;

    /// <summary>
    /// The errors of the A2A bindings. Whatever raised one, its details are an array of <see cref="A2AErrorInfo"/> with the A2A
    /// reason and Armada's error code, so a client library finds them where the specification puts them.
    /// </summary>
    internal static class A2AErrors
    {
        internal const string ErrorInfoType = "type.googleapis.com/google.rpc.ErrorInfo";

        internal const string Domain = "a2a-protocol.org";

        internal const string CodeKey = "armadaCode";

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private static readonly byte[] _ErrorProperty = Encoding.UTF8.GetBytes("\"error\"");

        // An error Armada raises, with its own code.
        internal static A2AProtocolException Refusal(A2AErrorCode kind, string message, string armadaCode, Dictionary<string, string>? more = null)
        {
            A2AErrorInfo info = new A2AErrorInfo { Reason = ReasonOf((int)kind) ?? String.Empty };
            info.Metadata[CodeKey] = armadaCode;
            foreach (KeyValuePair<string, string> entry in more ?? new Dictionary<string, string>()) info.Metadata[entry.Key] = entry.Value;
            return new A2AProtocolException(kind, message, new List<A2AErrorInfo> { info });
        }

        // A guard's refusal carries its numbers too, so that a peer can act on them without reading the message.
        internal static A2AProtocolException Refusal(GuardTrippedException trip)
        {
            return Refusal(A2AErrorCode.InvalidRequest, trip.Message, GuardTrippedException.ErrorCode, new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["guard"] = trip.Guard.ToString(), ["limit"] = trip.Limit.ToString(CultureInfo.InvariantCulture), ["used"] = trip.Used.ToString(CultureInfo.InvariantCulture)
            });
        }

        // Voltaic leaves Armada's details out over HTTP+JSON, and writes its own over JSON-RPC as a plain object or not at
        // all. The answer is completed here; one that is no error is returned as it is.
        internal static ReadOnlyMemory<byte> Complete(ReadOnlyMemory<byte> body, bool rpc, A2AErrorInfo? refusal)
        {
            if (body.Length == 0 || body.Span.Slice(0, Math.Min(body.Length, 64)).IndexOf(_ErrorProperty) < 0) return body;
            try
            {
                if (rpc)
                {
                    A2ARpcErrorAnswer? answer = JsonSerializer.Deserialize<A2ARpcErrorAnswer>(body.Span, _Json);
                    if (answer?.Error == null) return body;
                    answer.Error.Message = Explain(answer.Error.Code, answer.Error.Message);
                    answer.Error.Data = Fill(answer.Error.Data, ReasonOf(answer.Error.Code), refusal);
                    return JsonSerializer.SerializeToUtf8Bytes(answer, _Json);
                }

                A2AHttpErrorAnswer? status = JsonSerializer.Deserialize<A2AHttpErrorAnswer>(body.Span, _Json);
                if (status?.Error == null) return body;
                status.Error.Details = Fill(status.Error.Details, ReasonOfStatus(status.Error.Status), refusal);
                return JsonSerializer.SerializeToUtf8Bytes(status, _Json);
            }
            catch (JsonException)
            {
                return body;
            }
        }

        // A path below an agent's address, or a verb, that is no A2A operation.
        internal static ReadOnlyMemory<byte> NoOperation(int status, string method, string rest, string address)
        {
            string message = rest == "/"
                ? method + " is not answered at an agent's address. POST a JSON-RPC 2.0 request here, or read the card: GET " + address + "/.well-known/agent-card.json."
                : method + " " + address + rest + " is no A2A operation. Over HTTP+JSON send with POST " + address + "/message:send; over JSON-RPC POST every method to " + address + ".";
            A2AErrorInfo info = new A2AErrorInfo { Reason = "METHOD_NOT_FOUND" };
            info.Metadata[CodeKey] = CodeOf(info.Reason)!;
            A2AHttpErrorAnswer answer = new A2AHttpErrorAnswer
            {
                Error = new A2AErrorDetails { Code = status, Status = status == 404 ? "NOT_FOUND" : "UNIMPLEMENTED", Message = message, Details = new List<A2AErrorInfo> { info } }
            };
            return JsonSerializer.SerializeToUtf8Bytes(answer, _Json);
        }

        // Voltaic's words for a request it could not read do not say what it would have read.
        private static string Explain(int code, string message)
        {
            switch ((A2AErrorCode)code)
            {
                case A2AErrorCode.ParseError: return "The body is not JSON.";
                case A2AErrorCode.InvalidRequest: return message + " Send {\"jsonrpc\": \"2.0\", \"id\": 1, \"method\": \"SendMessage\", \"params\": {...}} here, or HTTP+JSON to message:send below this address.";
                case A2AErrorCode.MethodNotFound: return message + " Armada speaks A2A 1.0, whose methods are SendMessage, SendStreamingMessage, GetTask, ListTasks, CancelTask, SubscribeToTask, GetExtendedAgentCard and the PushNotificationConfig methods. Names such as message/send are those of A2A 0.3.";
                default: return message;
            }
        }

        // The JSON-RPC error in a server-sent event, or null when the event is none.
        internal static ReadOnlyMemory<byte>? OfEvent(ReadOnlyMemory<byte> item)
        {
            string text = Encoding.UTF8.GetString(item.Span).Trim();
            if (!text.StartsWith("data:", StringComparison.Ordinal)) return null;
            byte[] body = Encoding.UTF8.GetBytes(text.Substring("data:".Length).Trim());
            try
            {
                if (JsonSerializer.Deserialize<A2ARpcErrorAnswer>(body, _Json)?.Error == null) return null;
                return body;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static List<A2AErrorInfo>? Fill(List<A2AErrorInfo>? details, string? reason, A2AErrorInfo? refusal)
        {
            List<A2AErrorInfo> entries = details ?? new List<A2AErrorInfo>();
            A2AErrorInfo? info = entries.FirstOrDefault(e => e.Type == ErrorInfoType);
            if (info == null)
            {
                reason = refusal?.Reason ?? reason;
                if (String.IsNullOrEmpty(reason)) return details;
                info = new A2AErrorInfo { Reason = reason };
                entries.Insert(0, info);
            }

            if (String.IsNullOrEmpty(info.Reason)) info.Reason = refusal?.Reason ?? reason ?? String.Empty;
            if (!info.Metadata.ContainsKey(CodeKey))
            {
                string? code = refusal?.Metadata.GetValueOrDefault(CodeKey) ?? CodeOf(info.Reason);
                if (code != null) info.Metadata[CodeKey] = code;
                if (refusal != null)
                    foreach (KeyValuePair<string, string> entry in refusal.Metadata) info.Metadata.TryAdd(entry.Key, entry.Value);
            }

            return entries;
        }

        private static string? ReasonOf(int code)
        {
            switch ((A2AErrorCode)code)
            {
                case A2AErrorCode.TaskNotFound: return "TASK_NOT_FOUND";
                case A2AErrorCode.TaskNotCancelable: return "TASK_NOT_CANCELABLE";
                case A2AErrorCode.PushNotificationNotSupported: return "PUSH_NOTIFICATION_NOT_SUPPORTED";
                case A2AErrorCode.UnsupportedOperation: return "UNSUPPORTED_OPERATION";
                case A2AErrorCode.ContentTypeNotSupported: return "CONTENT_TYPE_NOT_SUPPORTED";
                case A2AErrorCode.InvalidAgentResponse: return "INVALID_AGENT_RESPONSE";
                case A2AErrorCode.ExtendedAgentCardNotConfigured: return "EXTENDED_AGENT_CARD_NOT_CONFIGURED";
                case A2AErrorCode.ExtensionSupportRequired: return "EXTENSION_SUPPORT_REQUIRED";
                case A2AErrorCode.VersionNotSupported: return "VERSION_NOT_SUPPORTED";
                case A2AErrorCode.InvalidParams: return "INVALID_PARAMS";
                case A2AErrorCode.ParseError: return "PARSE_ERROR";
                case A2AErrorCode.InvalidRequest: return "INVALID_REQUEST";
                case A2AErrorCode.MethodNotFound: return "METHOD_NOT_FOUND";
                case A2AErrorCode.InternalError: return "INTERNAL_ERROR";
                default: return null;
            }
        }

        private static string? ReasonOfStatus(string? status)
        {
            switch (status)
            {
                case "INVALID_ARGUMENT": return "INVALID_PARAMS";
                case "UNIMPLEMENTED": return "METHOD_NOT_FOUND";
                case "INTERNAL": return "INTERNAL_ERROR";
                default: return null;
            }
        }

        private static string? CodeOf(string reason)
        {
            switch (reason)
            {
                case "TASK_NOT_FOUND": return "NotFound";
                case "TASK_NOT_CANCELABLE":
                case "UNSUPPORTED_OPERATION": return "Conflict";
                case "CONTENT_TYPE_NOT_SUPPORTED":
                case "INVALID_PARAMS": return "InvalidArgument";
                case "PARSE_ERROR": return "MalformedJson";
                case "INVALID_REQUEST": return "BadRequest";
                case "METHOD_NOT_FOUND":
                case "PUSH_NOTIFICATION_NOT_SUPPORTED":
                case "EXTENDED_AGENT_CARD_NOT_CONFIGURED":
                case "EXTENSION_SUPPORT_REQUIRED":
                case "VERSION_NOT_SUPPORTED": return "NotImplemented";
                case "INTERNAL_ERROR": return "InternalError";
                default: return null;
            }
        }
    }
}
