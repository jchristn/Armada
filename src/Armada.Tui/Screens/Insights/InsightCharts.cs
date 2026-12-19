namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The chart of each table of Insights. The forms are those of the Grafana panels and of the dashboard: counts over time
    /// as columns, a rate or a median as a line over them, a rate of somebody as a dot in its interval.
    /// </summary>
    public static class InsightCharts
    {
        private static readonly InsightChartSpec _None = new InsightChartSpec(InsightFormEnum.None, "");
        private static readonly Dictionary<string, InsightChartSpec> _Specs = new Dictionary<string, InsightChartSpec>(StringComparer.Ordinal)
        {
            ["Attention/trend"] = Trend("changesShipped", "attentionPerChange"),
            ["Attention/by_kind_trend"] = Stack("attentionActs", "attentionWait"),
            ["Attention/by_kind"] = Bars("attentionActs"),
            ["Attention/by_executive"] = Bars("attentionActs"),
            ["Attention/by_employee"] = Bars("attentionActs"),
            ["Attention/heatmap"] = new InsightChartSpec(InsightFormEnum.Heatmap, "attentionActs"),
            ["Escalations/by_level"] = Bars("escalations"),
            ["Escalations/by_level_trend"] = Stack("escalations"),
            ["Escalations/by_employee"] = Bars("escalations"),
            ["Organization/trend"] = Trend("changesLanded", "firstPassRate"),
            ["Organization/by_executive"] = Intervals("firstPassRate"),
            ["Organization/by_subtree"] = Intervals("firstPassRate"),
            ["Organization/by_employee"] = Intervals("firstPassRate"),
            ["Organization/retunes"] = Intervals("firstPassRate"),
            ["People/by_employee"] = Intervals("firstPassRate"),
            ["People/trend"] = Trend("missionsFinished", "firstPassRate"),
            ["People/by_duty"] = Intervals("firstPassRate"),
            ["People/by_captain"] = Intervals("firstPassRate"),
            ["People/by_revision"] = Intervals("firstPassRate"),
            ["Feedback/by_disposition_trend"] = Stack("findingsReceived"),
            ["Feedback/by_disposition"] = Bars("findingsReceived"),
            ["Feedback/by_reviewer"] = Intervals("reviewerPrecision"),
            ["Feedback/by_author"] = Bars("findingsReceived"),
            ["Guards/by_guard"] = Bars("guardTrips"),
            ["Guards/by_guard_trend"] = Stack("guardTrips", "lineagesFrozen"),
            ["Guards/trend"] = Trend("guardTrips", "lineagesFrozen"),
            ["Guards/by_employee"] = Bars("guardTrips"),
            ["Wakes/trend"] = Trend("wakes", "wakeYield"),
            ["Wakes/by_outcome_trend"] = Stack("wakes", "wakeLag"),
            ["Wakes/by_outcome"] = Bars("wakes"),
            ["Wakes/by_employee"] = Intervals("wakeYield"),
            ["A2a/by_state_trend"] = Stack("remoteTasks"),
            ["A2a/by_state"] = Bars("remoteTasks"),
            ["A2a/by_peer"] = Bars("remoteTasks"),
            ["A2a/by_employee"] = Bars("remoteTasks"),
            ["Publishing/releases"] = Bars("releaseDuration"),
            ["Publishing/trend"] = Trend("changesLanded", "releaseSuccess"),
            ["Publishing/by_vessel"] = Intervals("releaseSuccess"),
            ["Capacity/allowance"] = Bars("allowanceUsed"),
            ["Capacity/allowance_share"] = Bars("allowanceShare"),
            ["Capacity/trend"] = Trend("seatTime", "capacityWait"),
            ["Capacity/by_executive"] = Bars("seatTime"),
            ["Capacity/by_subtree"] = Bars("seatTime"),
            ["Capacity/by_employee"] = Bars("seatTime"),
            ["Capacity/by_login"] = Bars("tokens"),
            ["Capacity/by_captain"] = Bars("seatTime"),
            ["Capacity/by_gate"] = Bars("capacityWait"),
            ["Capacity/tier_regret"] = Bars("lowerTierSlices"),
            ["Cost/trend"] = Trend("tokens", "cost"),
            ["Cost/by_employee"] = Bars("cost"),
            ["Cost/by_subtree"] = Bars("cost"),
            ["Cost/by_executive"] = Bars("cost"),
            ["Cost/by_lineage"] = Bars("cost"),
            ["Cost/by_login"] = Bars("cost"),
            ["Cost/unpriced"] = Bars("unpricedTokens")
        };

        /// <summary>
        /// The chart of a table.
        /// </summary>
        /// <param name="view">View.</param>
        /// <param name="tableId">Table id.</param>
        /// <returns>Chart; one of form <see cref="InsightFormEnum.None"/> for a table that has none.</returns>
        public static InsightChartSpec For(InsightViewEnum view, string? tableId)
        {
            return _Specs.TryGetValue(view + "/" + tableId, out InsightChartSpec? spec) ? spec : _None;
        }

        private static InsightChartSpec Trend(string measure, string line)
        {
            return new InsightChartSpec(InsightFormEnum.Trend, measure, line);
        }

        private static InsightChartSpec Stack(string measure, string? line = null)
        {
            return new InsightChartSpec(InsightFormEnum.Stack, measure, line);
        }

        private static InsightChartSpec Bars(string measure)
        {
            return new InsightChartSpec(InsightFormEnum.Bars, measure);
        }

        private static InsightChartSpec Intervals(string measure)
        {
            return new InsightChartSpec(InsightFormEnum.Intervals, measure);
        }
    }
}
