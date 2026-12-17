namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Raised when the paging members of a list query cannot be used: two starting points are given, or the continuation
    /// token is damaged or belongs to another list, filter or order. REST maps it to 400 Bad Request with Code in Data, MCP to
    /// ErrorCode InvalidArgument with the same Code.
    /// </summary>
    public class PagingException : ArgumentException
    {
        /// <summary>
        /// ContinuationToken was combined with another starting point: Skip, or BeforeSequence for Ask messages.
        /// </summary>
        public const string MixedCode = "PagingStyleMixed";

        /// <summary>
        /// A paging number in a querystring is not a whole number.
        /// </summary>
        public const string InvalidValueCode = "PagingValueInvalid";

        /// <summary>
        /// The continuation token cannot be read: cut short, changed, or from another version of Armada.
        /// </summary>
        public const string InvalidTokenCode = "ContinuationTokenInvalid";

        /// <summary>
        /// The continuation token was issued for another list, filter, order or caller scope.
        /// </summary>
        public const string MismatchedTokenCode = "ContinuationTokenMismatch";

        /// <summary>
        /// Stable machine-readable code, one of the constants of this type.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">One of the constants of this type.</param>
        /// <param name="message">Human-readable message that says what to change.</param>
        public PagingException(string code, string message) : base(message)
        {
            Code = code ?? String.Empty;
        }

        internal static PagingException Mixed(string message)
        {
            return new PagingException(MixedCode, message);
        }

        internal static PagingException InvalidValue(string name)
        {
            return new PagingException(InvalidValueCode, name + " must be a whole number.");
        }

        internal static PagingException InvalidToken()
        {
            return new PagingException(InvalidTokenCode, "The continuation token cannot be read. Send it exactly as the last result gave it, or leave it out to start over.");
        }

        internal static PagingException MismatchedToken()
        {
            return new PagingException(MismatchedTokenCode, "The continuation token was issued for another list, filter or order. Keep the query the same while following a token, or leave the token out to start over.");
        }
    }
}
