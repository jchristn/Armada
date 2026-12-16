namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>List models on the execution host using a previously validated login.</summary>
    public sealed class HarborCodexModelsRequest : HarborRuntimeLoginRequest
    {
        /// <summary>Credential source on the host.</summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>The bound login directory, never a browser-supplied path.</summary>
        public string? ConfigDirectory { get; set; }

        /// <inheritdoc/>
        public override HarborRuntimeLoginReply CreateReply() =>
            new HarborCodexModelsResult { RequestId = RequestId, CorrelationId = CorrelationId };
    }
}
