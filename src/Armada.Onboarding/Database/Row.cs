namespace Armada.Onboarding.Database
{
    using System;
    using System.Data.Common;
    using System.Globalization;

    /// <summary>
    /// Typed reads of stored values from a row.
    /// </summary>
    public static class Row
    {
        /// <summary>
        /// Text column (empty for null).
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value.</returns>
        public static string Text(DbDataReader reader, string column)
        {
            return TextOrNull(reader, column) ?? "";
        }

        /// <summary>
        /// Nullable text column.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value or null.</returns>
        public static string? TextOrNull(DbDataReader reader, string column)
        {
            object value = reader.GetValue(reader.GetOrdinal(column));
            if (value is DBNull) return null;
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Integer column (0 for null).
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value.</returns>
        public static long Long(DbDataReader reader, string column)
        {
            return LongOrNull(reader, column) ?? 0;
        }

        /// <summary>
        /// Nullable integer column.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value or null.</returns>
        public static long? LongOrNull(DbDataReader reader, string column)
        {
            object value = reader.GetValue(reader.GetOrdinal(column));
            if (value is DBNull) return null;
            return Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Nullable 32-bit integer column.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value or null.</returns>
        public static int? IntOrNull(DbDataReader reader, string column)
        {
            long? value = LongOrNull(reader, column);
            return value.HasValue ? (int)value.Value : null;
        }

        /// <summary>
        /// Boolean column stored as 0 or 1.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value.</returns>
        public static bool Bool(DbDataReader reader, string column)
        {
            return Long(reader, column) != 0;
        }

        /// <summary>
        /// Timestamp column (MinValue for null).
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>UTC time.</returns>
        public static DateTime Time(DbDataReader reader, string column)
        {
            return TimeOrNull(reader, column) ?? DateTime.MinValue;
        }

        /// <summary>
        /// Nullable timestamp column.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>UTC time or null.</returns>
        public static DateTime? TimeOrNull(DbDataReader reader, string column)
        {
            string? text = TextOrNull(reader, column);
            if (String.IsNullOrEmpty(text)) return null;
            return DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        }

        /// <summary>
        /// Enum column stored as its name.
        /// </summary>
        /// <typeparam name="T">Enum type.</typeparam>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <param name="fallback">Value when the text is null or unknown.</param>
        /// <returns>Value.</returns>
        public static T Enum<T>(DbDataReader reader, string column, T fallback) where T : struct, System.Enum
        {
            string? text = TextOrNull(reader, column);
            if (text != null && System.Enum.TryParse<T>(text, true, out T value)) return value;
            return fallback;
        }

        /// <summary>
        /// Nullable enum column.
        /// </summary>
        /// <typeparam name="T">Enum type.</typeparam>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Value or null.</returns>
        public static T? EnumOrNull<T>(DbDataReader reader, string column) where T : struct, System.Enum
        {
            string? text = TextOrNull(reader, column);
            if (text != null && System.Enum.TryParse<T>(text, true, out T value)) return value;
            return null;
        }

        /// <summary>
        /// Binary column.
        /// </summary>
        /// <param name="reader">Reader.</param>
        /// <param name="column">Column.</param>
        /// <returns>Bytes or null.</returns>
        public static byte[]? Bytes(DbDataReader reader, string column)
        {
            object value = reader.GetValue(reader.GetOrdinal(column));
            if (value is DBNull) return null;
            return (byte[])value;
        }
    }
}
