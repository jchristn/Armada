namespace Armada.Helm.Commands
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Base of the commands that change one member of an office.
    /// </summary>
    /// <typeparam name="T">Settings.</typeparam>
    public abstract class ExecutiveMemberCommandBase<T> : ExecutiveCommandBase<T> where T : ExecutiveMemberSettings
    {
        /// <summary>
        /// The id of a person named by id or email.
        /// </summary>
        /// <param name="user">User id, or an email.</param>
        /// <returns>The id.</returns>
        /// <exception cref="ArgumentException">Thrown when nobody, or more than one person, has the email.</exception>
        protected async Task<string> ReadUserIdAsync(string user)
        {
            string wanted = user.Trim();
            if (wanted.StartsWith(Constants.UserIdPrefix, StringComparison.Ordinal) || !wanted.Contains('@')) return wanted;
            UserMaster[] found = (await GetAllAsync<UserMaster>("/api/v1/users").ConfigureAwait(false)).Objects.Where(u => String.Equals(u.Email, wanted, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (found.Length != 1) throw new ArgumentException((found.Length == 0 ? "Nobody has the email " : "More than one person has the email ") + wanted + ". Use the user ID.");
            return found[0].Id;
        }
    }
}
