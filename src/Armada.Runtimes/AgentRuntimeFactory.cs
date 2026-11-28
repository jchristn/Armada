namespace Armada.Runtimes
{
    using System.Collections.Concurrent;
    using SyslogLogging;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// Factory for creating agent runtime instances.
    /// </summary>
    public class AgentRuntimeFactory
    {
        #region Public-Members

        /// <summary>
        /// Context discovery for in-process API captains (RS-7.8): set on every <see cref="ApiAgentRuntime"/> this factory
        /// creates. Null skips discovery.
        /// </summary>
        public Func<ModelEndpoint, string?, System.Threading.CancellationToken, System.Threading.Tasks.Task>? ContextDiscovery { get; set; } = null;

        /// <summary>
        /// Resolves the runtime login each captain launches as. Every launch site passes it to
        /// <see cref="Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync"/> before starting a runtime this factory (or a
        /// launch router) created. Default <see cref="Armada.Core.Services.NullRuntimeLoginResolver.Instance"/>: no captain
        /// has a login, exactly as in 1.5.0.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Armada.Core.Services.IRuntimeLoginResolver LoginResolver
        {
            get => _LoginResolver;
            set => _LoginResolver = value ?? throw new ArgumentNullException(nameof(LoginResolver));
        }

        #endregion

        #region Private-Members

        private Armada.Core.Services.IRuntimeLoginResolver _LoginResolver = Armada.Core.Services.NullRuntimeLoginResolver.Instance;
        private string _Header = "[AgentRuntimeFactory] ";
        private LoggingModule _Logging;
        private Func<string, ModelEndpoint?>? _EndpointResolver;
        private Dictionary<string, Func<IAgentRuntime>> _CustomRuntimes = new Dictionary<string, Func<IAgentRuntime>>();
        private ConcurrentDictionary<AgentRuntimeEnum, Func<IAgentRuntime>> _Overrides = new ConcurrentDictionary<AgentRuntimeEnum, Func<IAgentRuntime>>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="endpointResolver">Optional resolver mapping a captain's model-endpoint id to a
        /// configured <see cref="ModelEndpoint"/>, enabling API-endpoint captains. Null disables them.</param>
        public AgentRuntimeFactory(LoggingModule logging, Func<string, ModelEndpoint?>? endpointResolver = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _EndpointResolver = endpointResolver;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create an agent runtime by type. An override registered with <see cref="Override"/> wins over the built-in adapter.
        /// </summary>
        /// <param name="runtimeType">Runtime type.</param>
        /// <returns>Agent runtime instance.</returns>
        public IAgentRuntime Create(AgentRuntimeEnum runtimeType)
        {
            if (_Overrides.TryGetValue(runtimeType, out Func<IAgentRuntime>? overridden)) return overridden();

            switch (runtimeType)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    return new ClaudeCodeRuntime(_Logging);
                case AgentRuntimeEnum.Codex:
                    return new CodexRuntime(_Logging);
                case AgentRuntimeEnum.Gemini:
                    return new GeminiRuntime(_Logging);
                case AgentRuntimeEnum.Cursor:
                    return new CursorRuntime(_Logging);
                case AgentRuntimeEnum.Mux:
                    return new MuxRuntime(_Logging);
                case AgentRuntimeEnum.OpenCode:
                    return new OpenCodeRuntime(_Logging);
                case AgentRuntimeEnum.Pi:
                    return new PiRuntime(_Logging);
                case AgentRuntimeEnum.Antigravity:
                    return new AntigravityRuntime(_Logging);
                case AgentRuntimeEnum.ApiEndpoint:
                    if (_EndpointResolver == null)
                        throw new InvalidOperationException("API-endpoint captains are not enabled: no model-endpoint resolver was configured.");
                    return new ApiAgentRuntime(_EndpointResolver, _Logging) { ContextDiscovery = ContextDiscovery };
                case AgentRuntimeEnum.Custom:
                    throw new InvalidOperationException("Use Create(string name) for custom runtimes");
                default:
                    throw new ArgumentOutOfRangeException(nameof(runtimeType), "Unknown runtime type: " + runtimeType);
            }
        }

        /// <summary>
        /// Create a custom agent runtime by name.
        /// </summary>
        /// <param name="name">Custom runtime name.</param>
        /// <returns>Agent runtime instance.</returns>
        public IAgentRuntime Create(string name)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            if (_CustomRuntimes.TryGetValue(name, out Func<IAgentRuntime>? factory))
            {
                return factory();
            }

            throw new InvalidOperationException("No custom runtime registered with name: " + name);
        }

        /// <summary>
        /// Replace the runtime created for a built-in runtime type (for example, a scripted stub captain in end-to-end
        /// tests, so no real agent CLI is launched). Pass null to restore the built-in runtime.
        /// </summary>
        /// <param name="runtimeType">Runtime type to replace.</param>
        /// <param name="factory">Factory for the replacement, or null to remove the override.</param>
        public void Override(AgentRuntimeEnum runtimeType, Func<IAgentRuntime>? factory)
        {
            if (factory == null)
            {
                _Overrides.TryRemove(runtimeType, out _);
                _Logging.Debug(_Header + "removed runtime override for " + runtimeType);
                return;
            }

            _Overrides[runtimeType] = factory;
            _Logging.Debug(_Header + "registered runtime override for " + runtimeType);
        }

        /// <summary>
        /// Remove an override registered with <see cref="Override"/>, restoring the built-in adapter.
        /// </summary>
        /// <param name="runtimeType">Runtime type.</param>
        /// <returns>True when an override was removed.</returns>
        public bool ClearOverride(AgentRuntimeEnum runtimeType)
        {
            return _Overrides.TryRemove(runtimeType, out _);
        }

        /// <summary>
        /// Register a custom runtime factory.
        /// </summary>
        /// <param name="name">Custom runtime name.</param>
        /// <param name="factory">Factory function to create the runtime.</param>
        public void Register(string name, Func<IAgentRuntime> factory)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            _CustomRuntimes[name] = factory;
            _Logging.Debug(_Header + "registered custom runtime: " + name);
        }

        #endregion
    }
}
