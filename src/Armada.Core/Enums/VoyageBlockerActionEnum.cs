namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A suggested action for a voyage blocker (R17-6.1). Each names one existing endpoint.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum VoyageBlockerActionEnum
    {
        /// <summary>Try to land the stage's work again: <c>POST /api/v1/missions/{id}/retry-landing</c>.</summary>
        RetryLanding,
        /// <summary>Approve the held review: <c>POST /api/v1/missions/{id}/review/approve</c>.</summary>
        ReleaseHold,
        /// <summary>Give the held stage a longer budget and restart it: <c>POST /api/v1/missions/{id}/restart</c> with <c>stageBudgetMinutes</c>.</summary>
        ExtendBudget,
        /// <summary>Run the stage on a captain of your choice: <c>POST /api/v1/missions/{id}/restart</c> with <c>requestedCaptainId</c>.</summary>
        ChooseCaptain,
        /// <summary>Start the stage again: <c>POST /api/v1/missions/{id}/restart</c>, or <c>PUT /api/v1/missions/{id}/status</c> to Pending for a Blocked stage.</summary>
        RestartStage,
        /// <summary>Let the stage's vessel run more voyages at once: <c>PUT /api/v1/vessels/{vesselId}</c> with <c>MaxParallelVoyages</c>.</summary>
        EditVessel
    }
}
