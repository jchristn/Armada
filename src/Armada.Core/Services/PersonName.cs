namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// How a person is named to an executive: their name when they gave one, else the part of their address before the at
    /// sign, else their id.
    /// </summary>
    public static class PersonName
    {
        /// <summary>
        /// Name a person.
        /// </summary>
        /// <param name="user">The person, or null when they are gone.</param>
        /// <param name="userId">Their id.</param>
        /// <returns>The name, on one line.</returns>
        public static string Of(UserMaster? user, string userId)
        {
            if (user == null) return userId;
            string name = ((user.FirstName ?? String.Empty) + " " + (user.LastName ?? String.Empty)).Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (name.Length > 0) return name;
            int at = (user.Email ?? String.Empty).IndexOf('@', StringComparison.Ordinal);
            return at > 0 ? user.Email!.Substring(0, at) : userId;
        }

        /// <summary>
        /// Name a person in a record that people read: their name when they gave one, else their address, else their id.
        /// </summary>
        /// <param name="user">The person, or null when they are gone.</param>
        /// <param name="userId">Their id.</param>
        /// <returns>The name or address, on one line.</returns>
        public static string InRecords(UserMaster? user, string userId)
        {
            if (user == null || String.IsNullOrWhiteSpace(user.FirstName + user.LastName) && !String.IsNullOrWhiteSpace(user.Email)) return user?.Email.Trim() ?? userId;
            return Of(user, userId);
        }
    }
}
