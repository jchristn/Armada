namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// Request body for POST /api/v1/tenants/lookup: the email to look up and which page of matching tenants to
    /// return (querystring maxResults, skip and continuationToken override the body).
    /// </summary>
    public class TenantLookupRequest : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Email address to look up.
        /// </summary>
        public string Email
        {
            get => _Email;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Email));
                _Email = value;
            }
        }
        #endregion

        #region Private-Members

        private string _Email = "";
        #endregion
    }
}
