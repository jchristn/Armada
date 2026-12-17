namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Armada.Core.Protocol;

    /// <summary>
    /// Generates OpenAPI 3.1 component schemas from .NET types, reading the serializer's own metadata under the options
    /// the Admiral answers with (<see cref="ResponseOptions"/>), so names, enum values and omitted properties are what the
    /// wire carries. A type used in a request and in a response gets two components: the response one under the type's
    /// name, with every property that is always sent listed as required, and the request one under the name plus "Input",
    /// where nothing is required that the server does not require and computed properties are left out. Enums are components
    /// too. Not safe for concurrent use: build once, then read.
    /// </summary>
    public sealed class OpenApiComponentSchemas
    {
        #region Public-Members

        /// <summary>
        /// The options Watson serializes every Admiral response with (its DefaultSerializationHelper): property names as
        /// declared, nulls omitted, enums as strings.
        /// </summary>
        public static JsonSerializerOptions ResponseOptions { get; } = CreateResponseOptions();

        /// <summary>
        /// Component name to schema.
        /// </summary>
        public SortedDictionary<string, JsonObject> Schemas { get; } = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);

        /// <summary>
        /// What could not be described: an unknown converter, a name two types share, an enum requests cannot name. Empty
        /// when every registered type has an exact schema.
        /// </summary>
        public List<string> Problems { get; } = new List<string>();

        /// <summary>
        /// Component name of each response type described so far.
        /// </summary>
        public IReadOnlyDictionary<Type, string> ResponseComponents
        {
            get { return _ResponseNames; }
        }

        /// <summary>
        /// Component name of each request type described so far.
        /// </summary>
        public IReadOnlyDictionary<Type, string> RequestComponents
        {
            get { return _RequestNames; }
        }

        #endregion

        #region Private-Members

        private static readonly Type[] _AnyJsonTypes = new Type[] { typeof(object), typeof(JsonElement), typeof(JsonDocument), typeof(JsonNode), typeof(JsonValue) };

        private readonly Dictionary<Type, string> _ResponseNames = new Dictionary<Type, string>();
        private readonly Dictionary<Type, string> _RequestNames = new Dictionary<Type, string>();
        private readonly Dictionary<string, Type> _Owners = new Dictionary<string, Type>(StringComparer.Ordinal);
        private readonly Dictionary<Type, string> _Fixed = new Dictionary<Type, string>();
        private readonly NullabilityInfoContext _Nullability = new NullabilityInfoContext();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Use a schema written by hand for a type instead of a generated one.
        /// </summary>
        /// <param name="type">Type.</param>
        /// <param name="name">Component name; several types may share one.</param>
        /// <param name="schema">The schema.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void AddFixed(Type type, string name, JsonObject schema)
        {
            ArgumentNullException.ThrowIfNull(type);
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(schema);
            _Fixed[type] = name;
            _ResponseNames[type] = name;
            Schemas[name] = schema;
        }

        /// <summary>
        /// The schema of a response body. Describe every response before the first request: request components are named
        /// after the response components that exist.
        /// </summary>
        /// <param name="type">Type of the body.</param>
        /// <returns>A reference to a component, or an inline schema for a list, a map or a plain value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="type"/> is null.</exception>
        public JsonObject ForResponse(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            return SchemaOf(type, null, false, OpenApiJson.FriendlyName(type));
        }

        /// <summary>
        /// The schema of a request body.
        /// </summary>
        /// <param name="type">Type of the body.</param>
        /// <returns>A reference to a component, or an inline schema for a list, a map or a plain value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="type"/> is null.</exception>
        public JsonObject ForRequest(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            return SchemaOf(type, null, true, OpenApiJson.FriendlyName(type));
        }

        /// <summary>
        /// A reference to a component.
        /// </summary>
        /// <param name="name">Component name.</param>
        /// <returns>The reference object.</returns>
        public static JsonObject Reference(string name)
        {
            return new JsonObject { ["$ref"] = "#/components/schemas/" + name };
        }

        /// <summary>
        /// Component name of a type: the type's name, with generic arguments spelled out (EnumerationResultOfFleet).
        /// </summary>
        /// <param name="type">Type.</param>
        /// <returns>Name made of letters and digits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="type"/> is null.</exception>
        public static string NameOf(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            if (type.IsArray) return "ListOf" + NameOf(type.GetElementType()!);
            if (!type.IsGenericType) return type.Name;
            string name = type.Name.Substring(0, type.Name.IndexOf('`'));
            return name + "Of" + String.Join("And", type.GetGenericArguments().Select(NameOf));
        }

        #endregion

        #region Private-Methods

        private static JsonSerializerOptions CreateResponseOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
            options.Converters.Add(new JsonStringEnumConverter());
            options.MakeReadOnly();
            return options;
        }

        private JsonObject SchemaOf(Type declared, NullabilityInfo? nullability, bool request, string where)
        {
            Type type = Nullable.GetUnderlyingType(declared) ?? declared;
            if (_Fixed.TryGetValue(type, out string? fixedName)) return Reference(fixedName);
            if (_AnyJsonTypes.Contains(type)) return new JsonObject();
            if (type == typeof(JsonObject)) return new JsonObject { ["type"] = "object", ["additionalProperties"] = true };
            if (type == typeof(JsonArray)) return new JsonObject { ["type"] = "array", ["items"] = new JsonObject() };

            JsonObject? scalar = ScalarOf(type);
            if (scalar != null) return scalar;
            if (type.IsEnum) return EnumOf(type, request, where);

            JsonTypeInfo info = ResponseOptions.GetTypeInfo(type);
            if (info.PolymorphismOptions != null) Problems.Add(where + ": " + type.Name + " is polymorphic, which the generator does not describe");
            switch (info.Kind)
            {
                case JsonTypeInfoKind.Enumerable:
                    Type element = ElementTypeOf(type, typeof(IEnumerable<>), 0);
                    NullabilityInfo? elementNullability = nullability?.ElementType ?? nullability?.GenericTypeArguments.FirstOrDefault();
                    return new JsonObject { ["type"] = "array", ["items"] = WithNull(SchemaOf(element, elementNullability, request, where + "[]"), AllowsNull(element, elementNullability)) };
                case JsonTypeInfoKind.Dictionary:
                    Type value = ElementTypeOf(type, typeof(IEnumerable<>), 1);
                    NullabilityInfo? valueNullability = nullability != null && nullability.GenericTypeArguments.Length == 2 ? nullability.GenericTypeArguments[1] : null;
                    return new JsonObject { ["type"] = "object", ["additionalProperties"] = WithNull(SchemaOf(value, valueNullability, request, where + "{}"), AllowsNull(value, valueNullability)) };
                case JsonTypeInfoKind.Object:
                    return Reference(ObjectComponent(type, info, request));
                default:
                    Problems.Add(where + ": " + type.FullName + " is written by a converter the generator does not know");
                    return new JsonObject();
            }
        }

        private static JsonObject? ScalarOf(Type type)
        {
            if (type == typeof(string) || type == typeof(char) || type == typeof(TimeSpan)) return new JsonObject { ["type"] = "string" };
            if (type == typeof(bool)) return new JsonObject { ["type"] = "boolean" };
            if (type == typeof(int) || type == typeof(short) || type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte)) return new JsonObject { ["type"] = "integer", ["format"] = "int32" };
            if (type == typeof(long) || type == typeof(uint) || type == typeof(ulong)) return new JsonObject { ["type"] = "integer", ["format"] = "int64" };
            if (type == typeof(double) || type == typeof(decimal)) return new JsonObject { ["type"] = "number", ["format"] = "double" };
            if (type == typeof(float)) return new JsonObject { ["type"] = "number", ["format"] = "float" };
            if (type == typeof(DateTime) || type == typeof(DateTimeOffset)) return new JsonObject { ["type"] = "string", ["format"] = "date-time" };
            if (type == typeof(DateOnly)) return new JsonObject { ["type"] = "string", ["format"] = "date" };
            if (type == typeof(Guid)) return new JsonObject { ["type"] = "string", ["format"] = "uuid" };
            if (type == typeof(Uri)) return new JsonObject { ["type"] = "string", ["format"] = "uri" };
            if (type == typeof(byte[])) return new JsonObject { ["type"] = "string", ["contentEncoding"] = "base64" };
            return null;
        }

        private JsonObject EnumOf(Type type, bool request, string where)
        {
            // Request bodies are read without a global enum converter, so only an enum that names its own accepts names.
            if (request && type.GetCustomAttribute<JsonConverterAttribute>() == null)
                Problems.Add(where + ": " + type.Name + " has no JsonStringEnumConverter attribute, so a request cannot send its names");

            string name = NameOf(type);
            if (!Claim(name, type, where)) return Reference(name);
            _ResponseNames[type] = name;

            JsonArray values = new JsonArray();
            foreach (object value in Enum.GetValues(type).Cast<object>().Distinct()) values.Add(JsonSerializer.SerializeToNode(value, type, ResponseOptions));
            Schemas[name] = new JsonObject { ["type"] = "string", ["enum"] = values };
            return Reference(name);
        }

        private string ObjectComponent(Type type, JsonTypeInfo info, bool request)
        {
            Dictionary<Type, string> names = request ? _RequestNames : _ResponseNames;
            if (names.TryGetValue(type, out string? known)) return known;

            string name = NameOf(type) + (request && _ResponseNames.ContainsKey(type) ? "Input" : "");
            names[type] = name;
            if (!Claim(name, type, NameOf(type))) return name;

            JsonObject schema = new JsonObject { ["type"] = "object" };
            Schemas[name] = schema;

            JsonObject properties = new JsonObject();
            List<string> required = new List<string>();
            foreach (JsonPropertyInfo property in info.Properties)
            {
                if (request ? property.Set == null && property.AssociatedParameter == null : property.Get == null) continue;
                if (property.IsExtensionData)
                {
                    schema["additionalProperties"] = true;
                    continue;
                }

                PropertyInfo? member = property.AttributeProvider as PropertyInfo;
                bool nullable = request ? property.IsSetNullable : property.IsGetNullable;
                properties[property.Name] = WithNull(PropertySchema(property, member, request, name + "." + property.Name), nullable);
                if (request ? property.IsRequired : !nullable && !IsOmittedWhenDefault(member)) required.Add(property.Name);
            }

            if (properties.Count > 0) schema["properties"] = properties;
            if (required.Count > 0) schema["required"] = new JsonArray(required.Select(r => (JsonNode?)r).ToArray());
            return name;
        }

        private JsonObject PropertySchema(JsonPropertyInfo property, PropertyInfo? member, bool request, string where)
        {
            Type? converter = member?.GetCustomAttribute<JsonConverterAttribute>()?.ConverterType;
            if (converter == typeof(RawJsonStringConverter) || converter == typeof(TextOrRawJsonConverter)) return new JsonObject();
            NullabilityInfo? nullability = member != null && !NamesTypeParameter(member) ? _Nullability.Create(member) : null;
            return SchemaOf(property.PropertyType, nullability, request, where);
        }

        private bool Claim(string name, Type type, string where)
        {
            if (_Owners.TryAdd(name, type)) return true;
            if (_Owners[name] != type) Problems.Add(where + ": " + type.FullName + " and " + _Owners[name].FullName + " share the component name " + name);
            return false;
        }

        private static bool IsOmittedWhenDefault(PropertyInfo? member)
        {
            return member?.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition == JsonIgnoreCondition.WhenWritingDefault;
        }

        /// <summary>
        /// Whether a property is declared with a type parameter, like the records of a page. The runtime reports an
        /// unconstrained parameter as nullable, which would let every list hold nulls; none does.
        /// </summary>
        private static bool NamesTypeParameter(PropertyInfo member)
        {
            Type? owner = member.DeclaringType;
            return owner != null && owner.IsGenericType
                && owner.GetGenericTypeDefinition().GetProperty(member.Name)?.PropertyType.ContainsGenericParameters == true;
        }

        private static bool AllowsNull(Type type, NullabilityInfo? nullability)
        {
            if (Nullable.GetUnderlyingType(type) != null) return true;
            return !type.IsValueType && nullability?.ReadState == NullabilityState.Nullable;
        }

        private static JsonObject WithNull(JsonObject schema, bool nullable)
        {
            if (!nullable || schema.Count == 0) return schema;
            if (schema["type"] is JsonValue type)
            {
                schema["type"] = new JsonArray(type.GetValue<string>(), "null");
                return schema;
            }

            return new JsonObject { ["anyOf"] = new JsonArray(schema, new JsonObject { ["type"] = "null" }) };
        }

        private static Type ElementTypeOf(Type type, Type sequence, int pairArgument)
        {
            if (type.IsArray) return type.GetElementType()!;
            foreach (Type candidate in type.GetInterfaces().Prepend(type))
            {
                if (!candidate.IsGenericType || candidate.GetGenericTypeDefinition() != sequence) continue;
                Type argument = candidate.GetGenericArguments()[0];
                if (pairArgument == 0) return argument;
                if (argument.IsGenericType && argument.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)) return argument.GetGenericArguments()[pairArgument];
            }

            return typeof(object);
        }

        #endregion
    }
}
