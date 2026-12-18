namespace Armada.Core.Services
{
    using System;
    using System.Text;

    /// <summary>
    /// Turns an enum value into a metric label, so that a label always comes from a short, known list.
    /// </summary>
    public static class TelemetryLabel
    {
        /// <summary>
        /// Label of a value outside its enum, or of no value.
        /// </summary>
        public const string Other = "Other";

        /// <summary>
        /// The label of a value: its name in lower case with underscores.
        /// </summary>
        /// <typeparam name="T">Enum.</typeparam>
        /// <param name="value">Value, or null.</param>
        /// <returns>The label, or <see cref="Other"/>.</returns>
        public static string Of<T>(T? value) where T : struct, Enum
        {
            if (!value.HasValue || !Enum.IsDefined(value.Value)) return Other;
            string name = value.Value.ToString();
            StringBuilder label = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && Char.IsUpper(name[i])) label.Append('_');
                label.Append(Char.ToLowerInvariant(name[i]));
            }

            return label.ToString();
        }
    }
}
