namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Raised when an operation that needs a login to be idle (sign-in, import, API key rotation, directory change,
    /// delete) is attempted while missions are running on it. The REST layer maps it to 409 Conflict with
    /// <see cref="RunningMissionIds"/>.
    /// </summary>
    public class RuntimeLoginBusyException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// The busy login (rlg_ prefix).
        /// </summary>
        public string LoginId { get; }

        /// <summary>
        /// The operation that was refused, for example "delete".
        /// </summary>
        public string Operation { get; }

        /// <summary>
        /// Missions running on the login when the operation was refused. Empty when only a host-side lease (a usage check
        /// or a launch in progress) holds the login.
        /// </summary>
        public IReadOnlyList<string> RunningMissionIds { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="loginId">The busy login.</param>
        /// <param name="operation">The refused operation.</param>
        /// <param name="runningMissionIds">Missions running on the login, or null.</param>
        public RuntimeLoginBusyException(string loginId, string operation, IEnumerable<string>? runningMissionIds)
            : base(BuildMessage(loginId, operation, runningMissionIds))
        {
            LoginId = loginId ?? String.Empty;
            Operation = operation ?? String.Empty;
            RunningMissionIds = runningMissionIds != null ? new List<string>(runningMissionIds) : new List<string>();
        }

        #endregion

        #region Private-Methods

        private static string BuildMessage(string loginId, string operation, IEnumerable<string>? runningMissionIds)
        {
            List<string> ids = runningMissionIds != null ? new List<string>(runningMissionIds) : new List<string>();
            string what = String.IsNullOrWhiteSpace(operation) ? "This operation" : "The " + operation + " operation";
            if (ids.Count == 0)
                return what + " needs runtime login " + loginId + " to be idle, and it is in use on its host. Try again when it is idle, or drain it first.";
            return what + " needs runtime login " + loginId + " to be idle, and " + ids.Count + " mission(s) are running on it: " + String.Join(", ", ids) + ". Drain the login and continue when they finish.";
        }

        #endregion
    }
}
