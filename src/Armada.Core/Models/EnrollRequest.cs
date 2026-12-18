namespace Armada.Core.Models
{
    /// <summary>
    /// Request body for POST /api/v1/credentials/enroll: exchange an enrollment code for a token, once.
    /// </summary>
    public class EnrollRequest
    {
        /// <summary>
        /// The code.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// Name of the token, or null for the name the code's creator gave.
        /// </summary>
        public string? Name { get; set; } = null;
    }
}
