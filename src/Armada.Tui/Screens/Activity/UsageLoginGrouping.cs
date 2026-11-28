namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Groups usage snapshots by the runtime login they were captured under (ML-8.5, UX2-T19): a snapshot belongs to
    /// its <see cref="UsageSnapshotView.LoginId"/>, never to the login a member captain was bound to later; snapshots
    /// captured under the host default login go to "Host default login", listed last. Logins are ordered by name.
    /// </summary>
    public static class UsageLoginGrouping
    {
        #region Public-Methods

        /// <summary>
        /// Group snapshots by the login they were captured under.
        /// </summary>
        /// <param name="views">Snapshots, or null.</param>
        /// <param name="loginByCaptain">Login summary of each bound captain, by captain ID; used to name the logins.</param>
        /// <returns>Groups; empty when there are no snapshots.</returns>
        public static List<UsageLoginGroup> Group(IEnumerable<UsageSnapshotView>? views, IReadOnlyDictionary<string, RuntimeLoginSummary>? loginByCaptain)
        {
            List<UsageLoginGroup> groups = new List<UsageLoginGroup>();
            if (views == null) return groups;
            Dictionary<string, RuntimeLoginSummary> known = new Dictionary<string, RuntimeLoginSummary>(StringComparer.Ordinal);
            if (loginByCaptain != null)
            {
                foreach (RuntimeLoginSummary summary in loginByCaptain.Values)
                {
                    if (summary != null && !String.IsNullOrEmpty(summary.Id)) known[summary.Id] = summary;
                }
            }

            Dictionary<string, UsageLoginGroup> byLogin = new Dictionary<string, UsageLoginGroup>(StringComparer.Ordinal);
            UsageLoginGroup? unbound = null;
            foreach (UsageSnapshotView view in views)
            {
                UsageLoginGroup group;
                if (String.IsNullOrEmpty(view.LoginId))
                {
                    if (unbound == null) unbound = new UsageLoginGroup();
                    group = unbound;
                }
                else if (!byLogin.TryGetValue(view.LoginId, out group!))
                {
                    RuntimeLoginSummary login = known.TryGetValue(view.LoginId, out RuntimeLoginSummary? found) && found != null
                        ? found
                        : new RuntimeLoginSummary { Id = view.LoginId, Name = view.LoginId };
                    group = new UsageLoginGroup { LoginId = view.LoginId, Login = login };
                    byLogin[view.LoginId] = group;
                }

                group.Views.Add(view);
            }

            groups.AddRange(byLogin.Values.OrderBy(g => g.Login!.Name, StringComparer.OrdinalIgnoreCase).ThenBy(g => g.LoginId, StringComparer.Ordinal));
            if (unbound != null) groups.Add(unbound);
            return groups;
        }

        /// <summary>
        /// Section title of a group: "Login: name (account) on host", or "Host default login".
        /// </summary>
        /// <param name="group">Group.</param>
        /// <param name="translate">Translator for English text.</param>
        /// <returns>Title.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Title(UsageLoginGroup group, Func<string, string> translate)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (translate == null) throw new ArgumentNullException(nameof(translate));
            if (group.Login == null) return translate("Host default login");
            string account = String.IsNullOrEmpty(group.Login.AccountEmail) ? "" : " (" + group.Login.AccountEmail + ")";
            return translate("Login") + ": " + group.Login.Name + account + ", " + group.Login.HostName;
        }

        #endregion
    }
}
