namespace Armada.Helm.Commands
{
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Operator text for captain selection reason codes: the 1.6.0 login reasons, each with the action that clears it,
    /// then the shared catalog (<see cref="UsageSelectionText"/>) for every other code.
    /// </summary>
    public static class SelectionReasonText
    {
        #region Public-Methods

        /// <summary>
        /// Text for a reason code.
        /// </summary>
        /// <param name="code">Reason code.</param>
        /// <returns>Text.</returns>
        public static string For(string? code)
        {
            switch (code)
            {
                case UsageSelectionReasonCodes.LoginMismatch:
                    return "The captain is not bound to the requested login. Bind it with armada captain update <captain> --login <login>.";
                case UsageSelectionReasonCodes.LoginSignedOut:
                    return "The captain's login is signed out or expired. Sign it in (armada runtime-login sign-in <login>), then verify it.";
                case UsageSelectionReasonCodes.LoginConcurrencyLimit:
                    return "The captain's login is already running its most missions at once. Wait, or raise --max-concurrent on the login.";
                case UsageSelectionReasonCodes.LoginCooldown:
                    return "The captain's login hit a usage limit and is cooling down. Wait for the reset, or target another login.";
                case UsageSelectionReasonCodes.ApiKeyLogin:
                    return "API-key login: no plan windows, ranked after subscription logins with known headroom.";
                case UsageSelectionReasonCodes.TargetMismatch:
                    return "The captain is not the captain, or not of the runtime and model, the target names.";
                case UsageSelectionReasonCodes.LessRemainingAllowance:
                    return "Another login has more remaining allowance.";
                default:
                    return UsageSelectionText.ForReason(code);
            }
        }

        #endregion
    }
}
