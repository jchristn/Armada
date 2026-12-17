namespace Test.Shared.Infrastructure.OpenApi
{
    using System;
    using System.Collections;
    using System.Linq;
    using System.Reflection;

    /// <summary>
    /// Makes an instance of a contract type with every property set that can be set, so serializing it shows the whole
    /// shape. Setters that refuse the sample value keep their default.
    /// </summary>
    public static class OpenApiSampleFactory
    {
        private const int _MaxDepth = 4;

        /// <summary>
        /// Make an instance with its properties left as the constructor sets them.
        /// </summary>
        /// <param name="type">Type.</param>
        /// <returns>The instance, or null when no constructor accepts sample arguments.</returns>
        public static object? Empty(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            foreach (ConstructorInfo constructor in type.GetConstructors().OrderBy(c => c.GetParameters().Length))
            {
                try
                {
                    return constructor.Invoke(constructor.GetParameters().Select(p => Value(p.ParameterType, _MaxDepth - 1)).ToArray());
                }
                catch (TargetInvocationException)
                {
                    // This constructor refuses the sample arguments: try the next one.
                }
            }

            return null;
        }

        /// <summary>
        /// Make an instance with every property filled.
        /// </summary>
        /// <param name="type">Type.</param>
        /// <returns>The instance, or null when no constructor accepts sample arguments.</returns>
        public static object? Filled(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            return Filled(type, 0);
        }

        private static object? Filled(Type type, int depth)
        {
            object? instance = Empty(type);
            if (instance == null) return null;
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.SetMethod == null || !property.SetMethod.IsPublic || property.GetIndexParameters().Length > 0) continue;
                object? value = Value(property.PropertyType, depth + 1);
                if (value == null) continue;
                try
                {
                    property.SetValue(instance, value);
                }
                catch (TargetInvocationException)
                {
                    // The setter validates and refuses the sample: the default stays.
                }
            }

            return instance;
        }

        private static object? Value(Type declared, int depth)
        {
            Type type = Nullable.GetUnderlyingType(declared) ?? declared;
            if (type == typeof(string)) return "sample";
            if (type == typeof(DateTime)) return DateTime.UtcNow;
            if (type == typeof(DateTimeOffset)) return DateTimeOffset.UtcNow;
            if (type == typeof(Uri)) return new Uri("http://localhost/");
            if (type == typeof(object)) return "sample";
            if (type.IsEnum) return Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1);
            if (type.IsPrimitive && type != typeof(bool) && type != typeof(char) && type != typeof(IntPtr)) return Convert.ChangeType(1, type);
            if (type == typeof(bool)) return true;
            if (type.IsValueType) return Activator.CreateInstance(type);
            if (type.IsArray)
            {
                object? element = depth < _MaxDepth ? Value(type.GetElementType()!, depth + 1) : null;
                Array array = Array.CreateInstance(type.GetElementType()!, element != null ? 1 : 0);
                if (element != null) array.SetValue(element, 0);
                return array;
            }

            if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type)) return Collection(type, depth);
            if (type.IsAbstract || type.IsInterface) return null;
            return depth < _MaxDepth ? Filled(type, depth) : null;
        }

        private static object? Collection(Type type, int depth)
        {
            Type[] arguments = type.GetGenericArguments();
            Type concrete = !type.IsInterface && !type.IsAbstract ? type
                : arguments.Length == 2 ? typeof(System.Collections.Generic.Dictionary<,>).MakeGenericType(arguments)
                : typeof(System.Collections.Generic.List<>).MakeGenericType(arguments);
            if (!type.IsAssignableFrom(concrete) || concrete.GetConstructor(Type.EmptyTypes) == null) return null;
            object collection = Activator.CreateInstance(concrete)!;
            object?[] item = arguments.Select(a => depth < _MaxDepth ? Value(a, depth + 1) : null).ToArray();
            if (item.Any(i => i == null)) return collection;
            concrete.GetMethod("Add", arguments)?.Invoke(collection, item);
            return collection;
        }
    }
}
