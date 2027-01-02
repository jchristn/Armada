namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// The MCP tool ask_user: an employee asks the person in its conversation. People answer over REST; no tool answers for them.
    /// </summary>
    public static class McpQuestionTools
    {
        /// <summary>
        /// Name of the tool.
        /// </summary>
        public const string AskTool = "ask_user";

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tool.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="questions">Question service, or null when only the names of the tools are read.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, ConversationQuestionService? questions)
        {
            ArgumentNullException.ThrowIfNull(register);
            object option = new { type = "object", properties = new { label = new { type = "string" }, detail = new { type = "string" } }, required = new[] { "label" } };
            register(AskTool,
                "Ask the person in this conversation, on a card. Use it whenever you offer choices, need a yes or no or a decision before you go on, or are asked for multiple choice. "
                + "Then end your turn: the answer starts your next one. Unlike escalate, which goes to your manager, it asks this person.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        questions = new
                        {
                            type = "array",
                            minItems = 1,
                            maxItems = ConversationQuestionSet.MaxQuestions,
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    question = new { type = "string" },
                                    kind = new { type = "string", @enum = Enum.GetNames<ConversationQuestionKindEnum>(), description = "All take free text too" },
                                    header = new { type = "string" },
                                    options = new { type = "array", minItems = ConversationQuestion.MinOptions, maxItems = ConversationQuestion.MaxOptions, items = option, description = "For the choice kinds" },
                                    recommendation = new { type = "integer", description = "From 1; YesNo: 1 yes, 2 no" }
                                },
                                required = new[] { "question", "kind" }
                            }
                        }
                    },
                    required = new[] { "questions" }
                },
                async args =>
                {
                    if (questions == null) return McpToolError.Unavailable(McpConversationTools.UnavailableMessage);
                    AskUserRequest request;
                    try
                    {
                        request = args.HasValue ? JsonSerializer.Deserialize<AskUserRequest>(args.Value, _JsonOptions) ?? new AskUserRequest() : new AskUserRequest();
                    }
                    catch (JsonException ex)
                    {
                        return McpToolError.InvalidArgument("The questions could not be read at " + (ex.Path ?? "$") + ". kind is one of " + String.Join(", ", Enum.GetNames<ConversationQuestionKindEnum>()) + "; recommendation is one option number.");
                    }

                    try
                    {
                        ConversationQuestionSet set = await questions.AskAsync(McpToolHelpers.ResolveCallerContext(), request.Questions, McpToolHelpers.CallToken).ConfigureAwait(false);
                        return new AskUserResult { QuestionSetId = set.Id, MessageId = set.MessageId, State = set.State, Next = "The person sees your questions one at a time and sends the answers together. End your turn now, without repeating them. The answer starts your next turn." };
                    }
                    catch (ConversationQuestionRefusedException ex) when (ex.Code == ConversationQuestionRefusedException.NoConversationCode)
                    {
                        return McpToolError.Forbidden(ex.Message, ex.Code);
                    }
                    catch (ConversationQuestionRefusedException ex)
                    {
                        return McpToolError.FromException(ex);
                    }
                    catch (ArgumentException ex)
                    {
                        return McpToolError.InvalidArgument(ex.Message);
                    }
                });
        }
    }
}
