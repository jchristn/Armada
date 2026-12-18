namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// The members of a list's query type as a caller names them on the wire.
    /// </summary>
    public static class ListQueryMembers
    {
        #region Public-Methods

        /// <summary>
        /// The members a query type declares itself, below <see cref="EnumerationQuery"/> and <see cref="PagedQuery"/>, in
        /// camel case.
        /// </summary>
        /// <param name="type">Query type.</param>
        /// <returns>Names.</returns>
        /// <exception cref="ArgumentNullException">Thrown when type is null.</exception>
        public static List<string> Own(Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            List<string> names = new List<string>();
            foreach (PropertyInfo property in Settable(type))
            {
                Type? owner = property.DeclaringType;
                if (owner == typeof(EnumerationQuery) || owner == typeof(PagedQuery) || owner == typeof(object)) continue;
                names.Add(WireName(property));
            }

            return names;
        }

        /// <summary>
        /// The member a caller names, ignoring case, or null.
        /// </summary>
        /// <param name="type">Query type.</param>
        /// <param name="name">Name on the wire.</param>
        /// <returns>The property, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when type is null.</exception>
        public static PropertyInfo? Find(Type type, string name)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            foreach (PropertyInfo property in Settable(type))
            {
                if (String.Equals(WireName(property), name, StringComparison.OrdinalIgnoreCase)) return property;
            }

            return null;
        }

        /// <summary>
        /// The name of a member on the wire, in camel case.
        /// </summary>
        /// <param name="property">Member.</param>
        /// <returns>Name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when property is null.</exception>
        public static string WireName(PropertyInfo property)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            string name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
            return Char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        #endregion

        #region Private-Methods

        private static IEnumerable<PropertyInfo> Settable(Type type)
        {
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || property.GetMethod == null || property.SetMethod == null || !property.SetMethod.IsPublic) continue;
                JsonIgnoreAttribute? ignore = property.GetCustomAttribute<JsonIgnoreAttribute>();
                if (ignore != null && ignore.Condition == JsonIgnoreCondition.Always) continue;
                yield return property;
            }
        }

        #endregion
    }
}
