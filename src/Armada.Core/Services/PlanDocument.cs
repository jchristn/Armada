namespace Armada.Core.Services
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// Reads a plan written by hand: a JSON file, or a Markdown file holding one armada-plan block. Comments and trailing
    /// commas are accepted, as in a captain's plan.
    /// </summary>
    public static class PlanDocument
    {
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        /// <summary>
        /// Read the plan in a file's text.
        /// </summary>
        /// <param name="text">The file's text.</param>
        /// <returns>The plan. It is not validated.</returns>
        /// <exception cref="ArgumentException">Thrown when the text holds no plan, two plans, or JSON that cannot be read. The message names the line.</exception>
        public static ArchitectPlan Read(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("The file is empty.");
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            int start = -1;
            int end = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (start < 0 && String.Equals(line, "```" + ArchitectPlanParser.FenceInfo, StringComparison.OrdinalIgnoreCase))
                {
                    start = i + 1;
                }
                else if (start >= 0 && end == lines.Length && line.StartsWith("```", StringComparison.Ordinal))
                {
                    end = i;
                }
                else if (end < lines.Length && String.Equals(line, "```" + ArchitectPlanParser.FenceInfo, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("line " + (i + 1) + ": a second " + ArchitectPlanParser.FenceInfo + " block; a file holds one plan.");
                }
            }

            // Blank lines stand in for what is above the block, so an error names its line in the file.
            string json = start < 0 ? String.Join('\n', lines) : new string('\n', start) + String.Join('\n', lines, start, end - start);
            try
            {
                return JsonSerializer.Deserialize<ArchitectPlan>(json, _Options) ?? throw new ArgumentException("The file holds no plan.");
            }
            catch (JsonException ex)
            {
                throw new ArgumentException(Describe(ex, json), ex);
            }
        }

        private static string Describe(JsonException ex, string json)
        {
            string where = (ex.LineNumber.HasValue ? "line " + (ex.LineNumber.Value + 1) : "the plan") + (String.IsNullOrEmpty(ex.Path) || ex.Path == "$" ? "" : ", " + CountFromOne(ex.Path.TrimStart('$', '.')));
            if (OnlyUnknownFields(json)) return where + " is not a field of the plan contract.";
            return where + ": " + ArchitectPlanParser.DescribeJsonError(ex) + ".";
        }

        // A JSON path counts from 0; every other message about a plan counts its missions from 1.
        private static string CountFromOne(string path)
        {
            const string Missions = "missions[";
            int end = path.IndexOf(']', StringComparison.Ordinal);
            if (!path.StartsWith(Missions, StringComparison.OrdinalIgnoreCase) || !Int32.TryParse(path.AsSpan(Missions.Length, Math.Max(0, end - Missions.Length)), out int index)) return path;
            return Missions + (index + 1) + path.Substring(end);
        }

        // Whether the text reads once unknown fields are allowed, so one of those is what stopped it.
        private static bool OnlyUnknownFields(string json)
        {
            try
            {
                JsonSerializer.Deserialize<ArchitectPlan>(json, new JsonSerializerOptions(_Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip });
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
