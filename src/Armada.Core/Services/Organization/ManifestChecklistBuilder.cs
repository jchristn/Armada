namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Collects what a person still has to provide after a manifest apply and puts it in the order to do it: captains and
    /// logins first, since nothing runs without them, then executives, authority, the answers in Needs You, and what this
    /// Admiral does not apply from a manifest yet.
    /// </summary>
    internal sealed class ManifestChecklistBuilder
    {
        #region Private-Members

        private static readonly ManifestChecklistKindEnum[] _Order =
        {
            ManifestChecklistKindEnum.Captain, ManifestChecklistKindEnum.Login, ManifestChecklistKindEnum.Executive, ManifestChecklistKindEnum.Authority,
            ManifestChecklistKindEnum.Approval, ManifestChecklistKindEnum.Skill, ManifestChecklistKindEnum.AgentCard, ManifestChecklistKindEnum.TeamConnection,
            ManifestChecklistKindEnum.Retired
        };

        private readonly List<ManifestChecklistItem> _Items = new List<ManifestChecklistItem>();

        #endregion

        #region Internal-Methods

        internal void Add(ManifestChecklistKindEnum kind, string text, IEnumerable<string> employees, string? command = null)
        {
            ManifestChecklistItem? same = _Items.FirstOrDefault(i => i.Kind == kind && String.Equals(i.Text, text, StringComparison.Ordinal));
            if (same == null)
            {
                same = new ManifestChecklistItem { Kind = kind, Text = text, Command = command };
                _Items.Add(same);
            }

            foreach (string name in employees.Where(n => !String.IsNullOrEmpty(n)))
            {
                if (!same.Employees.Contains(name, StringComparer.OrdinalIgnoreCase)) same.Employees.Add(name);
            }
        }

        internal void Captain(string name, string employee)
        {
            Add(ManifestChecklistKindEnum.Captain, "Add a captain named " + name.Trim() + ", then apply the manifest again to route to it, or change the routing that names it. Until then the employees below run on any captain their duties allow.",
                new[] { employee }, "armada captain add " + Quote(name.Trim()));
        }

        internal void Login(string name, string employee)
        {
            Add(ManifestChecklistKindEnum.Login, "Sign in a runtime login named " + name.Trim() + ", then apply the manifest again to route to it, or change the routing that names it.", new[] { employee }, "armada runtime-login add " + Quote(name.Trim()));
        }

        internal void Skill(string name, string employee)
        {
            Add(ManifestChecklistKindEnum.Skill, "Create a skill named " + name.Trim() + ", then apply the manifest again to attach it. Until then the employees below work without it.", new[] { employee });
        }

        internal List<ManifestChecklistItem> Build()
        {
            List<ManifestChecklistItem> ordered = _Items.OrderBy(i => Array.IndexOf(_Order, i.Kind)).ToList();
            for (int index = 0; index < ordered.Count; index++) ordered[index].Order = index + 1;
            return ordered;
        }

        #endregion

        #region Private-Methods

        private static string Quote(string text)
        {
            return text.IndexOf(' ') >= 0 ? "\"" + text + "\"" : text;
        }

        #endregion
    }
}
