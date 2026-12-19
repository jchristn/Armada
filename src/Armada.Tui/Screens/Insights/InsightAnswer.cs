namespace Armada.Tui.Screens.Insights
{
    using System.Collections.Generic;

    /// <summary>
    /// A question of the overview, its answer, and where the numbers behind it are.
    /// </summary>
    public sealed class InsightAnswer
    {
        /// <summary>
        /// English question.
        /// </summary>
        public string Question { get; init; } = "";

        /// <summary>
        /// Sentences of the answer, in the language of the person.
        /// </summary>
        public List<string> Lines { get; set; } = new List<string>();

        /// <summary>
        /// Route of the evidence.
        /// </summary>
        public string Route { get; set; } = InsightLinks.Path;

        /// <summary>
        /// Sign before the answer: "+" for good news, "!" for something to look at, empty for neither. The words say it too.
        /// </summary>
        public string Sign { get; set; } = "";

        /// <summary>
        /// English label of the evidence.
        /// </summary>
        public string Evidence { get; init; } = "";
    }
}
