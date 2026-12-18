namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Data of a 400 answer for a manifest that does not validate: the code ManifestInvalid and every error with its line.
    /// </summary>
    public class ManifestErrorDetail
    {
        /// <summary>
        /// Machine-readable code. Always ManifestInvalid.
        /// </summary>
        public string Code { get; set; } = ManifestInvalidException.ErrorCode;

        /// <summary>
        /// Why the manifest does not validate, each with its line.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most a few errors for each field of a manifest of at most 1,000 employees")]
        public List<ManifestValidationError> Errors { get; set; } = new List<ManifestValidationError>();
    }
}
