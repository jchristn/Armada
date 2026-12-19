namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;

    /// <summary>
    /// The templates an executive can be created from. Each one but the VP of Product is the executive of a reference
    /// organization under examples/organizations: its title, description and instructions, without its team and authority. An executive with no template starts blank, with the instructions of
    /// the built-in one.
    /// </summary>
    public static class ExecutiveTemplateCatalog
    {
        /// <summary>
        /// Instructions of the VP of Product.
        /// </summary>
        public const string VpOfProductPrompt = "executive.vp_of_product";

        private static readonly Dictionary<string, string> _Instructions = new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly IReadOnlyList<ExecutiveTemplate> _Rows = new List<ExecutiveTemplate>
        {
            new ExecutiveTemplate
            {
                Id = "VpOfProduct",
                Title = "VP of Product",
                Description = "Looks after a product: decides what to work on next, turns it into missions, follows them and reports back.",
                PromptTemplateName = VpOfProductPrompt
            },
            Of("ReleaseDesk", "release-engineering", "executive.release_desk"),
            Of("Watcher", "watcher", "executive.watcher"),
            Of("ResearchLead", "research-team", "executive.research_lead"),
            Of("SupportDesk", "customer-support", "executive.support_desk"),
            Of("SiteReliability", "site-reliability-org", "executive.site_reliability"),
            Of("ChiefOfStaff", "chief-of-staff", "executive.chief_of_staff")
        }.AsReadOnly();

        /// <summary>
        /// Instructions of each template, by the name of its prompt template.
        /// </summary>
        internal static IReadOnlyDictionary<string, string> Prompts { get; } = new Dictionary<string, string>(_Instructions, StringComparer.Ordinal) { [VpOfProductPrompt] = ExecutivePrompts.VpOfProduct };

        /// <summary>
        /// Every template, in the order to show them.
        /// </summary>
        /// <returns>Copies, which the caller may change.</returns>
        public static List<ExecutiveTemplate> All()
        {
            return _Rows.Select(r => new ExecutiveTemplate { Id = r.Id, Title = r.Title, Description = r.Description, PromptTemplateName = r.PromptTemplateName, StandingOrder = ExecutiveTemplateOrders.Of(r.Id) }).ToList();
        }

        /// <summary>
        /// The template with an id.
        /// </summary>
        /// <param name="id">Template id, in any case.</param>
        /// <returns>The template, or null when there is none.</returns>
        public static ExecutiveTemplate? Find(string? id)
        {
            return All().FirstOrDefault(r => String.Equals(r.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static ExecutiveTemplate Of(string id, string organization, string prompt)
        {
            ManifestEmployee executive = ReferenceOrganizations.Executive(organization);
            _Instructions[prompt] = executive.Instructions!;
            return new ExecutiveTemplate { Id = id, Title = executive.Title!, Description = executive.Description!, PromptTemplateName = prompt };
        }
    }
}
