namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// The Data of a 400 for content refused because the redactor found a secret in it (AG-6.9).
    /// </summary>
    public class SecretContentErrorDetail
    {
        /// <summary>
        /// Always SecretInContent.
        /// </summary>
        public string Code { get; set; } = SecretContentRefusedException.ErrorCode;

        /// <summary>
        /// The rule that matched.
        /// </summary>
        public string Rule { get; set; } = String.Empty;

        /// <summary>
        /// Build from the exception.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">The exception is missing.</exception>
        public static SecretContentErrorDetail FromException(SecretContentRefusedException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new SecretContentErrorDetail { Rule = ex.Rule };
        }
    }
}
