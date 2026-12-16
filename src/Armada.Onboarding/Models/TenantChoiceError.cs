namespace Armada.Onboarding.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// 409 body when an email belongs to several tenants.
    /// </summary>
    public class TenantChoiceError : ApiErrorBody
    {
        /// <summary>
        /// Tenants to choose from.
        /// </summary>
        public List<TenantChoice> Tenants { get; set; } = new List<TenantChoice>();
    }
}
