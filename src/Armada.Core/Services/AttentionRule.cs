namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One act of a person that the attention ledger records, with the route and the tool that do it.
    /// </summary>
    public sealed class AttentionRule
    {
        internal AttentionRule(string method, string route, string itemParameter, string? tool, string? toolArgument, AttentionItemKindEnum itemKind, AttentionActEnum act)
        {
            Method = method;
            Route = route;
            ItemParameter = itemParameter;
            Tool = tool;
            ToolArgument = toolArgument;
            ItemKind = itemKind;
            Act = act;
        }

        /// <summary>HTTP method.</summary>
        public string Method { get; }

        /// <summary>Route template.</summary>
        public string Route { get; }

        /// <summary>Parameter of the route that names the item.</summary>
        public string ItemParameter { get; }

        /// <summary>Tool that does the same, or null.</summary>
        public string? Tool { get; }

        /// <summary>Argument of that tool that names the item, or null.</summary>
        public string? ToolArgument { get; }

        /// <summary>What the act is about.</summary>
        public AttentionItemKindEnum ItemKind { get; }

        /// <summary>What the person does.</summary>
        public AttentionActEnum Act { get; }

        /// <summary>Whether it answers a waiting item or steps into open work.</summary>
        public AttentionClassEnum Class
        {
            get
            {
                switch (ItemKind)
                {
                    case AttentionItemKindEnum.Proposal:
                    case AttentionItemKindEnum.CliPermission:
                    case AttentionItemKindEnum.MissionReview:
                    case AttentionItemKindEnum.Deployment:
                    case AttentionItemKindEnum.ModelAlert:
                    case AttentionItemKindEnum.StandingOrder:
                    case AttentionItemKindEnum.Escalation:
                    case AttentionItemKindEnum.Dispute:
                        return AttentionClassEnum.Answer;
                    default:
                        return AttentionClassEnum.Intervention;
                }
            }
        }

        /// <summary>
        /// The item a request path names.
        /// </summary>
        /// <param name="path">Path without its query.</param>
        /// <returns>The identifier, or null.</returns>
        public string? ItemOf(string? path)
        {
            if (String.IsNullOrEmpty(path)) return null;
            string[] wanted = Route.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string[] sent = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            int index = Array.IndexOf(wanted, "{" + ItemParameter + "}");
            return index < 0 || index >= sent.Length ? null : Uri.UnescapeDataString(sent[index]);
        }
    }
}
