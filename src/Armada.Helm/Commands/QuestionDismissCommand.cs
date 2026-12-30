namespace Armada.Helm.Commands
{
    /// <summary>Dismiss a question set without starting a turn.</summary>
    public sealed class QuestionDismissCommand : QuestionAnswerCommand
    {
        /// <inheritdoc />
        protected override bool Dismiss => true;
    }
}
