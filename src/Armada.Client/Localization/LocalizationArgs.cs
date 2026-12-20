namespace Armada.Client.Localization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Fluent builder for <see cref="ITextLocalizer.T(string, IDictionary{string, object})"/> placeholder values.
    /// </summary>
    public static class LocalizationArgs
    {
        #region Public-Methods

        /// <summary>
        /// One placeholder.
        /// </summary>
        /// <param name="name">Placeholder name.</param>
        /// <param name="value">Value.</param>
        /// <returns>Arguments.</returns>
        public static Dictionary<string, object?> Of(string name, object? value)
        {
            Dictionary<string, object?> args = new Dictionary<string, object?>(StringComparer.Ordinal);
            args[name] = value;
            return args;
        }

        /// <summary>
        /// Two placeholders.
        /// </summary>
        /// <param name="name1">First name.</param>
        /// <param name="value1">First value.</param>
        /// <param name="name2">Second name.</param>
        /// <param name="value2">Second value.</param>
        /// <returns>Arguments.</returns>
        public static Dictionary<string, object?> Of(string name1, object? value1, string name2, object? value2)
        {
            Dictionary<string, object?> args = Of(name1, value1);
            args[name2] = value2;
            return args;
        }

        /// <summary>
        /// Three placeholders.
        /// </summary>
        /// <param name="name1">First name.</param>
        /// <param name="value1">First value.</param>
        /// <param name="name2">Second name.</param>
        /// <param name="value2">Second value.</param>
        /// <param name="name3">Third name.</param>
        /// <param name="value3">Third value.</param>
        /// <returns>Arguments.</returns>
        public static Dictionary<string, object?> Of(string name1, object? value1, string name2, object? value2, string name3, object? value3)
        {
            Dictionary<string, object?> args = Of(name1, value1, name2, value2);
            args[name3] = value3;
            return args;
        }

        /// <summary>
        /// Four placeholders.
        /// </summary>
        /// <param name="name1">Name 1.</param>
        /// <param name="value1">Value 1.</param>
        /// <param name="name2">Name 2.</param>
        /// <param name="value2">Value 2.</param>
        /// <param name="name3">Name 3.</param>
        /// <param name="value3">Value 3.</param>
        /// <param name="name4">Name 4.</param>
        /// <param name="value4">Value 4.</param>
        /// <returns>Arguments.</returns>
        public static Dictionary<string, object?> Of(string name1, object? value1, string name2, object? value2, string name3, object? value3, string name4, object? value4)
        {
            Dictionary<string, object?> args = Of(name1, value1, name2, value2, name3, value3);
            args[name4] = value4;
            return args;
        }

        /// <summary>
        /// Five placeholders.
        /// </summary>
        /// <param name="name1">Name 1.</param>
        /// <param name="value1">Value 1.</param>
        /// <param name="name2">Name 2.</param>
        /// <param name="value2">Value 2.</param>
        /// <param name="name3">Name 3.</param>
        /// <param name="value3">Value 3.</param>
        /// <param name="name4">Name 4.</param>
        /// <param name="value4">Value 4.</param>
        /// <param name="name5">Name 5.</param>
        /// <param name="value5">Value 5.</param>
        /// <returns>Arguments.</returns>
        public static Dictionary<string, object?> Of(string name1, object? value1, string name2, object? value2, string name3, object? value3, string name4, object? value4, string name5, object? value5)
        {
            Dictionary<string, object?> args = Of(name1, value1, name2, value2, name3, value3, name4, value4);
            args[name5] = value5;
            return args;
        }

        #endregion
    }
}
