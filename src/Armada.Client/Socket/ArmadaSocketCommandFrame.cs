namespace Armada.Client.Socket
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A command as it goes over the socket.
    /// </summary>
    internal sealed class ArmadaSocketCommandFrame
    {
        public string Route { get; } = "command";

        public string Action { get; }

        public string RequestId { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Id { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string>? Path { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? Query { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? Data { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EntityType { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FilePath { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OutputPath { get; }

        internal ArmadaSocketCommandFrame(string action, string requestId, ArmadaSocketCommand? arguments)
        {
            Action = action;
            RequestId = requestId;
            Id = arguments?.Id;
            Path = arguments?.Path;
            Query = arguments?.Query;
            Data = arguments?.Data;
            EntityType = arguments?.EntityType;
            FilePath = arguments?.FilePath;
            OutputPath = arguments?.OutputPath;
        }
    }
}
