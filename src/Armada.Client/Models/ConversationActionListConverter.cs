namespace Armada.Client.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// Reads <see cref="ConversationActionList"/> from a JSON array of actions or from an object wrapper with a
    /// QuickActions, Actions, or Objects array. Null reads as an empty list; any other token is a
    /// <see cref="JsonException"/>. Writes a bare array.
    /// </summary>
    public class ConversationActionListConverter : JsonConverter<ConversationActionList>
    {
        #region Public-Methods

        /// <inheritdoc />
        public override ConversationActionList? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            ConversationActionList result = new ConversationActionList();
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    return result;
                case JsonTokenType.StartArray:
                    result.Actions = JsonSerializer.Deserialize<List<ConversationAction>>(ref reader, options) ?? new List<ConversationAction>();
                    return result;
                case JsonTokenType.StartObject:
                    ConversationActionEnvelope? envelope = JsonSerializer.Deserialize<ConversationActionEnvelope>(ref reader, options);
                    result.Actions = envelope?.QuickActions ?? envelope?.Actions ?? envelope?.Objects ?? new List<ConversationAction>();
                    return result;
                default:
                    throw new JsonException("Quick actions must be an array or an object wrapper.");
            }
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, ConversationActionList value, JsonSerializerOptions options)
        {
            JsonSerializer.Serialize(writer, value?.Actions ?? new List<ConversationAction>(), options);
        }

        #endregion
    }
}
