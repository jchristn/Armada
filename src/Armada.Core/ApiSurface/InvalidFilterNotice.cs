namespace Armada.Core.ApiSurface
{
    using System;

    /// <summary>
    /// The refusal of a list query whose filter has a value the list cannot read (code <see cref="InvalidFilterCode"/>). Such a
    /// value would otherwise match nothing, or be left out, and the caller would take the answer for a true one.
    /// </summary>
    public sealed class InvalidFilterNotice
    {
        /// <summary>
        /// The refusal's code.
        /// </summary>
        public const string InvalidFilterCode = "FilterValueInvalid";

        /// <summary>
        /// Always <see cref="InvalidFilterCode"/>.
        /// </summary>
        public string Code { get; set; } = InvalidFilterCode;

        /// <summary>
        /// The filter, as the caller spelled it.
        /// </summary>
        public string Filter { get; set; } = String.Empty;

        /// <summary>
        /// The value that was sent.
        /// </summary>
        public string Value { get; set; } = String.Empty;

        /// <summary>
        /// What the value must be, for example "one of Open or Closed".
        /// </summary>
        public string Expected { get; set; } = String.Empty;

        /// <summary>
        /// The message a person reads.
        /// </summary>
        /// <returns>Message.</returns>
        public string ToMessage()
        {
            string value = Value.Length <= 80 ? Value : Value.Substring(0, 77) + "...";
            return "The filter " + Filter + " has the value '" + value + "'. It must be " + Expected + ".";
        }
    }
}
