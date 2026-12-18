namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Reads the filter values of a list request.
    /// </summary>
    public static class EnumFilter
    {
        /// <summary>
        /// Parse an enum value by name, ignoring case.
        /// </summary>
        /// <typeparam name="T">The enum.</typeparam>
        /// <param name="name">The filter, for the message.</param>
        /// <param name="value">The text.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The text names no value.</exception>
        public static T Parse<T>(string name, string value) where T : struct, Enum
        {
            return EnumNames.TryParse((value ?? "").Trim(), true, out T parsed) ? parsed
                : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        /// <summary>
        /// A value trimmed, or null when blank.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The value, or null.</returns>
        public static string? Trimmed(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
