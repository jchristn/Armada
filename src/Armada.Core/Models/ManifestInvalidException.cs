namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// A manifest that does not validate. The message names the line of each error.
    /// </summary>
    public class ManifestInvalidException : ArgumentException
    {
        /// <summary>
        /// Code of the refusal.
        /// </summary>
        public const string ErrorCode = "ManifestInvalid";

        /// <summary>
        /// Why the manifest does not validate.
        /// </summary>
        public List<ManifestValidationError> Errors { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="errors">Errors, each with its line.</param>
        public ManifestInvalidException(List<ManifestValidationError> errors) : base(Describe(errors))
        {
            Errors = errors ?? new List<ManifestValidationError>();
        }

        /// <summary>
        /// The errors as text, one per line, each starting with its line number.
        /// </summary>
        /// <param name="errors">Errors.</param>
        /// <returns>The text.</returns>
        public static string Describe(List<ManifestValidationError>? errors)
        {
            if (errors == null || errors.Count == 0) return "The manifest does not validate.";
            return "The manifest does not validate:\n" + String.Join("\n", errors.Select(e => (e.Line > 0 ? "line " + e.Line + ": " : "") + e.Message));
        }
    }
}
