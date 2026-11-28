namespace Armada.Harbor
{
    using System;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Operator wording for the Logins tab: status names, Admiral errors, and the name an adopted login gets.
    /// </summary>
    public static class HarborLoginText
    {
        #region Public-Methods

        /// <summary>
        /// A status in plain words.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Text.</returns>
        public static string Status(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return "Signed in";
                case RuntimeLoginStatusEnum.SignedOut: return "Signed out";
                case RuntimeLoginStatusEnum.Expired: return "Expired";
                case RuntimeLoginStatusEnum.Unreachable: return "Host unreachable";
                case RuntimeLoginStatusEnum.Error: return "Check failed";
                case RuntimeLoginStatusEnum.Unverified:
                default:
                    return "Not verified";
            }
        }

        /// <summary>
        /// The resource brush for a status: success, warning, danger or idle (each readable in light and dark).
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Resource key.</returns>
        public static string StatusBrush(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return "HarborSuccessBrush";
                case RuntimeLoginStatusEnum.SignedOut:
                case RuntimeLoginStatusEnum.Expired:
                    return "HarborWarningBrush";
                case RuntimeLoginStatusEnum.Unreachable:
                case RuntimeLoginStatusEnum.Error:
                    return "HarborDangerBrush";
                case RuntimeLoginStatusEnum.Unverified:
                default:
                    return "HarborIdleBrush";
            }
        }

        /// <summary>
        /// A login mode in plain words.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>Text.</returns>
        public static string Mode(RuntimeLoginModeEnum mode)
        {
            switch (mode)
            {
                case RuntimeLoginModeEnum.HostDefault: return "Host default";
                case RuntimeLoginModeEnum.ApiKey: return "API key";
                case RuntimeLoginModeEnum.ConfigDirectory:
                default:
                    return "Own directory";
            }
        }

        /// <summary>
        /// Where a login keeps its sign-in: its directory, the harness's default location for a host default login, or,
        /// for an API-key login with no directory, that it runs with a key instead of a sign-in.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>The directory or a sentence.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string Location(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (entry.Mode != RuntimeLoginModeEnum.HostDefault && !String.IsNullOrWhiteSpace(entry.ConfigDirectory)) return entry.ConfigDirectory!;
            if (entry.Mode == RuntimeLoginModeEnum.ApiKey) return "Runs with an API key Armada holds on this computer; no sign-in directory";
            return "The harness's default location for this computer's user";
        }

        /// <summary>
        /// What an Admiral error means for the operator.
        /// </summary>
        /// <param name="ex">Error.</param>
        /// <param name="admiralLocal">Whether the Admiral is on this computer.</param>
        /// <returns>One sentence.</returns>
        /// <exception cref="ArgumentNullException">ex is null.</exception>
        public static string ApiError(ArmadaApiException ex, bool admiralLocal)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            if (ex.StatusCode == 0) return "cannot reach the Admiral (" + HarborUi.ApiErrorDetail(ex) + ").";
            if (ex.StatusCode == 401 || ex.StatusCode == 403)
                return admiralLocal
                    ? "not authorized; this Admiral's settings.json has no API key Harbor can use, or the key may not manage logins. Set an access key in Settings > General."
                    : "not authorized; set an access key (an Armada credential that may manage logins) in Settings > General.";
            if (ex.StatusCode == 404) return "the Admiral does not know this Harbor or its logins (" + ex.Message + ").";
            return ex.Message;
        }

        /// <summary>
        /// The name an adopted login gets: "Host default" for a harness's default location, else the directory's last
        /// segment, at most 64 characters.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>The name.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string AdoptName(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            string name = entry.Mode == RuntimeLoginModeEnum.HostDefault ? "Host default" : entry.Label;
            return name.Length > 64 ? name.Substring(0, 64) : name;
        }

        #endregion
    }
}
