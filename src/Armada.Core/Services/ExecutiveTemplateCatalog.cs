namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The templates an executive can be created from. An executive with no template starts blank, with the instructions of
    /// the built-in one.
    /// </summary>
    public static class ExecutiveTemplateCatalog
    {
        /// <summary>
        /// Instructions of the VP of Product.
        /// </summary>
        public const string VpOfProductPrompt = "executive.vp_of_product";

        private static readonly IReadOnlyList<ExecutiveTemplate> _Rows = new List<ExecutiveTemplate>
        {
            new ExecutiveTemplate
            {
                Id = "VpOfProduct",
                Title = "VP of Product",
                Description = "Looks after a product: decides what to work on next, turns it into missions, follows them and reports back.",
                PromptTemplateName = VpOfProductPrompt
            }
        }.AsReadOnly();

        /// <summary>
        /// Every template, in the order to show them.
        /// </summary>
        /// <returns>Copies, which the caller may change.</returns>
        public static List<ExecutiveTemplate> All()
        {
            return _Rows.Select(r => new ExecutiveTemplate { Id = r.Id, Title = r.Title, Description = r.Description, PromptTemplateName = r.PromptTemplateName }).ToList();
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
    }
}
