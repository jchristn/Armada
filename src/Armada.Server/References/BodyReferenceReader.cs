namespace Armada.Server.References
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.Json;

    /// <summary>
    /// Finds the ids that a JSON body holds at given fields. It reads the body once from front to back, so a field that is sent
    /// twice, or once in each case, is found each time. Stateless and thread safe.
    /// </summary>
    internal static class BodyReferenceReader
    {
        /// <summary>
        /// The ids in a body.
        /// </summary>
        /// <param name="json">Body, or null.</param>
        /// <param name="fields">Kind of record by the path of its field.</param>
        /// <returns>The references in the order of the body; none when it is not JSON, which the route answers.</returns>
        /// <exception cref="ArgumentNullException">The fields are missing.</exception>
        internal static List<NamedReference> Read(string? json, IReadOnlyDictionary<string, ReferenceKindEnum> fields)
        {
            ArgumentNullException.ThrowIfNull(fields);
            List<NamedReference> found = new List<NamedReference>();
            if (String.IsNullOrWhiteSpace(json)) return found;
            Utf8JsonReader reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json), new JsonReaderOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            Stack<string> outer = new Stack<string>();
            string path = String.Empty;
            string prefix = String.Empty;
            try
            {
                while (reader.Read())
                {
                    switch (reader.TokenType)
                    {
                        case JsonTokenType.PropertyName:
                            path = prefix + reader.GetString();
                            break;
                        case JsonTokenType.StartObject:
                            outer.Push(prefix);
                            prefix = path.Length == 0 ? String.Empty : path + ".";
                            break;
                        case JsonTokenType.EndObject:
                            // Back to the field that holds the object, which the next item of a list belongs to.
                            path = prefix.TrimEnd('.');
                            prefix = outer.Pop();
                            break;
                        case JsonTokenType.String:
                            string? id = reader.GetString();
                            if (fields.TryGetValue(path, out ReferenceKindEnum kind) && !String.IsNullOrWhiteSpace(id)) found.Add(new NamedReference(path, kind, id));
                            break;
                    }
                }
            }
            catch (JsonException)
            {
                return new List<NamedReference>();
            }

            return found;
        }
    }
}
