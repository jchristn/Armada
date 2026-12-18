namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The templates an executive can be created from. They are fixed in code, so there are no pages.
    /// </summary>
    public class ExecutiveTemplateList
    {
        /// <summary>
        /// The templates.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "Fixed in code")]
        public List<ExecutiveTemplate> Templates { get; set; } = new List<ExecutiveTemplate>();
    }
}
