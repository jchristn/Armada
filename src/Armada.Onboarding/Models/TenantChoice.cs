namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A tenant to choose at sign-in.
    /// </summary>
    public class TenantChoice
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string Name { get; set; } = "";
    }
}
