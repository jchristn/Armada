namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Why an act was refused, as a registered code and a message. On REST it is the Data of the error answer.
    /// </summary>
    public class ActRefusal
    {
        /// <summary>
        /// The caller is not a signed-in person.
        /// </summary>
        public const string PersonOnly = "PersonOnly";

        /// <summary>
        /// The session has no fresh elevation.
        /// </summary>
        public const string ElevationRequired = "ElevationRequired";

        /// <summary>
        /// The Admiral holds no copy of the value.
        /// </summary>
        public const string NotRevealable = "NotRevealable";

        /// <summary>
        /// Somebody outside the tenant changed the caller's account, which has to wait.
        /// </summary>
        public const string AccountHeld = "AccountHeld";

        /// <summary>
        /// Registered error code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// What to tell the caller.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">Registered error code.</param>
        /// <param name="message">What to tell the caller.</param>
        /// <exception cref="ArgumentNullException">A value is missing.</exception>
        public ActRefusal(string code, string message)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            Message = message ?? throw new ArgumentNullException(nameof(message));
        }
    }
}
