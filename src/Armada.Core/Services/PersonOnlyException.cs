namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Only a signed-in person may do it. REST answers 403 with the code in Data.Code.
    /// </summary>
    public class PersonOnlyException : UnauthorizedAccessException
    {
        /// <summary>
        /// Code of the refusal.
        /// </summary>
        public const string ErrorCode = "PersonOnly";

        /// <summary>
        /// Code of this refusal: PersonOnly, or ElevationRequired for a person who has to show that they are present.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What only a person may do.</param>
        /// <param name="code">Code of the refusal.</param>
        public PersonOnlyException(string message, string code = ErrorCode) : base(message)
        {
            Code = code;
        }
    }
}
