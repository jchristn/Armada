namespace Armada.Onboarding.Models
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Staff change of account state.
    /// </summary>
    public class AccountStateRequest
    {
        /// <summary>
        /// Active or Suspended.
        /// </summary>
        public AccountStateEnum State { get; set; } = AccountStateEnum.Active;

        /// <summary>
        /// Reason.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
