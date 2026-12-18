namespace Armada.Core.Client
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;

    /// <summary>
    /// The names of an enum a newer server sent that this build does not have. Such a name reads as a negative value that
    /// is not a member of the enum, so nothing mistakes it for one, and is written back as the name it came as, so a client
    /// that reads a record and saves it does not change the value. Holds at most <see cref="MaxNames"/> names for the life
    /// of the process. Thread-safe.
    /// </summary>
    /// <typeparam name="TEnum">Enum type.</typeparam>
    public static class OpenEnumNames<TEnum> where TEnum : struct, Enum
    {
        #region Public-Members

        /// <summary>
        /// Most unknown names kept per enum.
        /// </summary>
        public const int MaxNames = 256;

        #endregion

        #region Private-Members

        private const int _First = -1000;
        private static readonly object _Lock = new object();
        private static readonly Dictionary<string, TEnum> _Values = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<TEnum, string> _Names = new Dictionary<TEnum, string>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The value of a name.
        /// </summary>
        /// <param name="text">Name.</param>
        /// <returns>The member, or the value that stands for an unknown name.</returns>
        /// <exception cref="JsonException">Thrown for an empty name, or when the enum has too many unknown names.</exception>
        public static TEnum Read(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) throw new JsonException("A " + typeof(TEnum).Name + " value is empty.");
            if (Enum.TryParse(text, true, out TEnum known)) return known;
            lock (_Lock)
            {
                if (_Values.TryGetValue(text, out TEnum value)) return value;
                if (_Values.Count >= MaxNames || Enum.GetUnderlyingType(typeof(TEnum)) != typeof(int))
                    throw new JsonException("'" + text + "' is not a " + typeof(TEnum).Name + " value.");
                value = (TEnum)Enum.ToObject(typeof(TEnum), _First - _Values.Count);
                _Values[text] = value;
                _Names[value] = text;
                return value;
            }
        }

        /// <summary>
        /// The name of a value: the member's name, or the unknown name the value stands for.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>The name.</returns>
        public static string Write(TEnum value)
        {
            if (Enum.IsDefined(value)) return value.ToString();
            lock (_Lock)
            {
                return _Names.TryGetValue(value, out string? name) ? name : value.ToString();
            }
        }

        #endregion
    }
}
