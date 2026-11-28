namespace Armada.Helm.Commands
{
    using Armada.Core.Services;

    /// <summary>
    /// Operator text for captain selection reason codes, from the shared catalog (<see cref="UsageSelectionText"/>), which
    /// covers the 1.6.0 login, target and ranking reasons with the action that clears each.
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
            return UsageSelectionText.ForReason(code);
        }

        #endregion
    }
}
