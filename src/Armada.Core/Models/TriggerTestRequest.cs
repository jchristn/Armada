namespace Armada.Core.Models
{
    /// <summary>
    /// Body of POST /api/v1/triggers/{id}/test and the arguments of test_trigger: a sample payload, and whether to fire.
    /// </summary>
    public class TriggerTestRequest
    {
        /// <summary>
        /// The sample body, as the sender would post it. Empty uses a small sample of the trigger's kind.
        /// </summary>
        public string? Payload { get; set; } = null;

        /// <summary>
        /// For a GitHub trigger, the event the sample stands for (issues, pull_request, issue_comment, release,
        /// workflow_run); issues by default. For an Event trigger, the Armada event type.
        /// </summary>
        public string? EventName { get; set; } = null;

        /// <summary>
        /// False (the default) reports what would start and changes nothing. True fires it now, outside any batch, and
        /// records the fire as a test.
        /// </summary>
        public bool Fire { get; set; } = false;
    }
}
