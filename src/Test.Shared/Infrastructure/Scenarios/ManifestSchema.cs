namespace Test.Shared.Infrastructure.Scenarios
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.Json.Nodes;
    using Armada.Core.Services.Contracts;
    using Test.Shared.Infrastructure.ApiSurface;
    using YamlDotNet.Core;
    using YamlDotNet.RepresentationModel;

    /// <summary>
    /// Checks a manifest against the JSON Schema that is published for editors, not against the reader.
    /// </summary>
    public static class ManifestSchema
    {
        private static readonly Lazy<JsonSchemaNode> _Schema = new Lazy<JsonSchemaNode>(Load);

        /// <summary>
        /// Check a manifest.
        /// </summary>
        /// <param name="yaml">The manifest.</param>
        /// <returns>What does not fit. Empty when it validates.</returns>
        public static List<string> Check(string yaml)
        {
            YamlStream stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            return JsonSchemaCheck.Check(_Schema.Value, ToJson(stream.Documents[0].RootNode)!.ToJsonString());
        }

        private static JsonSchemaNode Load()
        {
            JsonObject root = JsonNode.Parse(File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", "schemas", "organization-manifest.v1.schema.json")))!.AsObject();
            string? error = JsonSchemaCheck.TryRead(Inline(root, root)!.ToJsonString(), out JsonSchemaNode? schema);
            if (error != null) throw new InvalidOperationException(error);
            return schema!;
        }

        // The checker knows no $ref, const or propertyNames: references are written out, and a constant is an enum of one.
        private static JsonNode? Inline(JsonNode? node, JsonObject root)
        {
            if (node is JsonArray list) return new JsonArray(list.Select(item => Inline(item, root)).ToArray());
            if (node is not JsonObject source) return node?.DeepClone();
            if (source["$ref"] is JsonNode reference)
            {
                JsonNode? target = root;
                foreach (string part in reference.GetValue<string>().TrimStart('#', '/').Split('/')) target = target?[part];
                return Inline(target ?? throw new InvalidOperationException("The schema has no " + reference), root);
            }

            JsonObject written = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> field in source)
            {
                if (field.Key is "$defs" or "propertyNames" || field.Key == "additionalProperties" && field.Value is JsonObject) continue;
                if (field.Key == "const") written["enum"] = new JsonArray(field.Value!.DeepClone());
                else written[field.Key] = Inline(field.Value, root);
            }

            return written;
        }

        private static JsonNode? ToJson(YamlNode node)
        {
            if (node is YamlSequenceNode list) return new JsonArray(list.Select(ToJson).ToArray());
            if (node is YamlMappingNode map)
            {
                JsonObject written = new JsonObject();
                foreach (KeyValuePair<YamlNode, YamlNode> field in map.Children) written[((YamlScalarNode)field.Key).Value!] = ToJson(field.Value);
                return written;
            }

            YamlScalarNode scalar = (YamlScalarNode)node;
            if (scalar.Style != ScalarStyle.Plain) return JsonValue.Create(scalar.Value);
            if (Boolean.TryParse(scalar.Value, out bool flag)) return JsonValue.Create(flag);
            if (Int64.TryParse(scalar.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number)) return JsonValue.Create(number);
            return JsonValue.Create(scalar.Value);
        }
    }
}
