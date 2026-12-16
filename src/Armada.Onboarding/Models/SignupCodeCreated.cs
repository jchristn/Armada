namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A newly created sign-up code, with the code itself (shown once).
    /// </summary>
    public class SignupCodeCreated : SignupCode
    {
        /// <summary>
        /// The code. It is not stored and cannot be shown again.
        /// </summary>
        public string Code { get; set; } = "";
    }
}
