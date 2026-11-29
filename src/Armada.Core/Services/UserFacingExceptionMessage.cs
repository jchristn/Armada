namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The text of an exception as it is shown to a person or a model in a REST error body, an MCP tool error or a
    /// login's status detail. For an <see cref="ArgumentException"/> that names its parameter, .NET appends
    /// " (Parameter 'name')" to the message; that suffix names a code identifier, so it is left out here.
    /// </summary>
    /// <remarks>
    /// This only formats text: nothing decides by the message. The suffix is produced by the runtime itself (the same
    /// exception type with an empty message and the same parameter name yields exactly the suffix), so it is removed by
    /// length when the message ends with it, and any other message is returned unchanged.
    /// <see cref="ArgumentNullException"/> keeps its suffix, because its default message ("Value cannot be null.") says
    /// nothing without the name.
    /// </remarks>
    public static class UserFacingExceptionMessage
    {
        #region Public-Methods

        /// <summary>
        /// The message of <paramref name="ex"/> without the parameter-name suffix .NET adds to argument exceptions.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Message for people.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ex"/> is null.</exception>
        public static string For(Exception ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            string text = ex.Message ?? String.Empty;
            if (ex is not ArgumentException argument || ex is ArgumentNullException) return text;
            if (String.IsNullOrEmpty(argument.ParamName)) return text;
            if (ex is ArgumentOutOfRangeException range && range.ActualValue != null) return text;

            string suffix = new ArgumentException(String.Empty, argument.ParamName).Message;
            if (suffix.Length == 0 || text.Length <= suffix.Length) return text;
            int start = text.Length - suffix.Length;
            if (String.CompareOrdinal(text, start, suffix, 0, suffix.Length) != 0) return text;
            return text.Substring(0, start).TrimEnd();
        }

        #endregion
    }
}
