namespace Armada.Core.Services.Remote
{
    using System;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a remote employee is told about a stage, and where its structured result is found (AG-4.13, AG-4.37). An agent
    /// outside this Admiral has no checkout, no MCP tools and no prompt of ours: the prior stage's handoff and the JSON
    /// Schema its answer must meet have to be in the text it is sent.
    /// </summary>
    internal static class RemoteStageText
    {
        private const string _Fence = "```";

        /// <summary>
        /// The text of a stage for a remote employee.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="handoff">The prior stage rendered for a reader without access, or null for a first stage.</param>
        /// <param name="contract">What the stage must submit, or null when its report is the result.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        internal static string Compose(Mission mission, HandoffRendering? handoff, StageSubmissionKindEnum? contract)
        {
            ArgumentNullException.ThrowIfNull(mission);
            string description = mission.Description ?? String.Empty;
            StringBuilder text = new StringBuilder(mission.Title).Append("\n\n").Append(description);
            if (handoff != null)
            {
                string filled = PipelineHandoffContext.Fill(description, handoff.Combined());
                if (String.Equals(filled, description, StringComparison.Ordinal)) text.Append("\n\n## Prior Stage Output\n\n").Append(handoff.Combined().TrimEnd());
                else text = new StringBuilder(mission.Title).Append("\n\n").Append(filled);
            }

            if (contract.HasValue)
            {
                text.Append("\n\n## Your answer\n\nYou work without a checkout of the repository: judge from what is in this message, and say so when something you need is missing. ")
                    .Append("Answer with one JSON object that meets the JSON Schema below, as a data part or as one ```json block in your text. An answer without it, or one that does not meet the schema, fails the stage.\n\n```\n")
                    .Append(JsonSerializer.Serialize(StageSubmissionSchema.For(contract.Value))).Append("\n```\n");
                if (contract.Value == StageSubmissionKindEnum.Verdict)
                    text.Append("\nExplain each of correctness, blastRadius and sourceFidelity in a sentence or more, and list in evidence what you inspected: a PASS without them is refused.\n");
            }

            return text.ToString();
        }

        /// <summary>
        /// The JSON object in an agent's text: the whole text, or the last fenced block that holds one. The caller checks it
        /// against the contract exactly as it checks a data part.
        /// </summary>
        /// <param name="text">What the agent wrote, or null.</param>
        /// <returns>The JSON, or null when there is none.</returns>
        internal static string? DataIn(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            if (IsObject(text)) return text.Trim();
            string? found = null;
            string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            int start = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].TrimStart().StartsWith(_Fence, StringComparison.Ordinal)) continue;
                if (start < 0)
                {
                    start = i;
                    continue;
                }

                string block = String.Join("\n", lines, start + 1, i - start - 1);
                if (IsObject(block)) found = block.Trim();
                start = -1;
            }

            return found;
        }

        private static bool IsObject(string text)
        {
            string trimmed = text.Trim();
            if (!trimmed.StartsWith('{')) return false;
            try
            {
                using JsonDocument document = JsonDocument.Parse(trimmed);
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
