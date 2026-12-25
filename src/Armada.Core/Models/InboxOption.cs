namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// One answer an inbox kind takes.
    /// </summary>
    public sealed class InboxOption
    {
        /// <summary>
        /// Name to send, for example approve.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// Whether only a signed-in person may give it, apart from a token that was lent the approval of <see cref="LendableKind"/>.
        /// </summary>
        public bool PersonOnly { get; init; } = false;

        /// <summary>
        /// The kind of lent approval that covers it, or null when no token may give it.
        /// </summary>
        public LendableApprovalEnum? LendableKind { get; init; } = null;

        /// <summary>
        /// Whether it needs fresh proof that the person is present, in every client.
        /// </summary>
        public bool NeedsElevation { get; init; } = false;

        /// <summary>
        /// Whether it only counts with Confirm set, after the person read what it creates.
        /// </summary>
        public bool NeedsConfirmation { get; init; } = false;

        /// <summary>
        /// Tool that carries the answer out.
        /// </summary>
        [JsonIgnore]
        public string Tool { get; init; } = "";

        /// <summary>
        /// Argument of the tool that takes the item's id.
        /// </summary>
        [JsonIgnore]
        public string ItemArgument { get; init; } = "";

        /// <summary>
        /// Argument of the tool that takes the reason, or null when it takes none.
        /// </summary>
        [JsonIgnore]
        public string? ReasonArgument { get; init; } = null;

        /// <summary>
        /// Argument that takes when the question was asked that the person read, or null when the tool knows itself.
        /// </summary>
        public string? SeenArgument { get; init; } = null;

        /// <summary>
        /// Argument that takes the ArgumentsBasis of the proposal the person read, or null when the kind has none.
        /// </summary>
        [JsonIgnore]
        public string? BasisArgument { get; init; } = null;

        /// <summary>
        /// Argument of the tool that says which answer it is, or null.
        /// </summary>
        [JsonIgnore]
        public string? ChoiceArgument { get; init; } = null;

        /// <summary>
        /// Value of <see cref="ChoiceArgument"/>, or null when the answer's own Choice is sent.
        /// </summary>
        [JsonIgnore]
        public string? ChoiceValue { get; init; } = null;
    }
}
