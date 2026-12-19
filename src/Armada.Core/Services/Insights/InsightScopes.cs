namespace Armada.Core.Services.Insights
{
    /// <summary>
    /// Names that Insights gives to work outside the tree.
    /// </summary>
    internal static class InsightScopes
    {
        // Work a person started with no executive.
        internal const string Direct = "direct";

        // Work from before attribution was written, or whose writer does not know who did it.
        internal const string Unattributed = "unattributed";
    }
}
