namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// Machine-readable detail carried in the Data field of a REST 400 Bad Request response when the paging members of a list
    /// query cannot be used.
    /// </summary>
    public class PagingErrorDetail
    {
        /// <summary>
        /// Stable error code: PagingStyleMixed, PagingValueInvalid, ContinuationTokenInvalid or ContinuationTokenMismatch.
        /// </summary>
        public string Code { get; set; } = String.Empty;

        /// <summary>
        /// Build the detail for an exception.
        /// </summary>
        /// <param name="ex">Paging exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ex"/> is null.</exception>
        public static PagingErrorDetail FromException(PagingException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new PagingErrorDetail { Code = ex.Code };
        }
    }
}
