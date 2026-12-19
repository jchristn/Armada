namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Armada.Core.Services.Secrets;
    using Microsoft.Extensions.Logging;
    using Radiant;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Owns the OpenTelemetry pipeline for the Admiral. When telemetry is enabled it starts a Radiant
    /// host that observes Armada's meter (<see cref="ArmadaMetrics.MeterName"/>) plus the web server and
    /// HTTP client instrumentation, exporting to an OTLP collector, an in-process Prometheus scrape
    /// endpoint, and/or Loki per <see cref="TelemetrySettings"/>. This is the one composition-root type
    /// that depends on Radiant; the rest of Armada emits through the base class library only.
    /// </summary>
    public class ArmadaTelemetryHost : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Name of the field that carries the lineage of the work a log line belongs to.
        /// </summary>
        public const string LineageField = "armada.lineage.id";

        /// <summary>
        /// Name of the field that carries the employee whose run wrote a log line.
        /// </summary>
        public const string EmployeeField = "armada.employee.id";

        /// <summary>
        /// Name of the field that carries the mission whose run wrote a log line.
        /// </summary>
        public const string MissionField = "armada.mission.id";

        /// <summary>
        /// Name of the field that carries the turn whose run wrote a log line.
        /// </summary>
        public const string TurnField = "armada.turn.id";

        /// <summary>
        /// Name of the field that carries the duty of the run that wrote a log line.
        /// </summary>
        public const string DutyField = "armada.duty";

        /// <summary>
        /// True when a telemetry host is running.
        /// </summary>
        public bool IsRunning => _Host != null;

        /// <summary>
        /// Extra meter and activity source names to observe alongside Armada's own (for example the TUI's
        /// <c>Armada.Tui</c> and TUIKit's <c>TUIKit</c> when Helm hosts <c>armada tui</c>). Set before
        /// <see cref="Start(TelemetrySettings)"/>. Never null.
        /// </summary>
        public List<string> AdditionalSources
        {
            get => _AdditionalSources;
            set => _AdditionalSources = value ?? new List<string>();
        }

        /// <summary>
        /// Number of log entries that could not be handed to the log exporter since this host was created.
        /// </summary>
        public long LogForwardingFailures => Interlocked.Read(ref _LogForwardingFailures);

        /// <summary>
        /// The logger log entries are exported to (tests substitute a capturing sink).
        /// </summary>
        internal Microsoft.Extensions.Logging.ILogger? ExportLogger
        {
            get => _LokiLogger;
            set => _LokiLogger = value;
        }

        /// <summary>
        /// The handler subscribed to log messages; Dispose unsubscribes it.
        /// </summary>
        internal Action<LogEntry>? MessageForwarder
        {
            get => _MessageForwarder;
            set => _MessageForwarder = value;
        }

        #endregion

        #region Private-Members

        private readonly LoggingModule _Logging;
        private readonly string _Header = "[ArmadaTelemetryHost] ";
        private RadiantHost? _Host = null;
        private SecretTagListener? _SecretTags = null;
        private List<string> _AdditionalSources = new List<string>();

        // When log export is active, we forward the SyslogLogging stream into a Radiant ILogger so every
        // _Logging.* line is shipped to Loki/OTLP alongside the console/file/syslog sinks. Message text and
        // exception text are redacted into one structured value. The exception object is not exported.
        // Held so we can unsubscribe on dispose.
        private Microsoft.Extensions.Logging.ILogger? _LokiLogger = null;
        private Action<LogEntry>? _MessageForwarder = null;
        private long _LogForwardingFailures = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate. The host is not started until <see cref="Start(TelemetrySettings)"/> is called.
        /// </summary>
        /// <param name="logging">Logging module. Required.</param>
        public ArmadaTelemetryHost(LoggingModule logging)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the telemetry host from the supplied settings. A no-op when settings are null or
        /// <see cref="TelemetrySettings.Enabled"/> is false, or when a host is already running.
        /// Failures are logged and swallowed so telemetry never blocks Admiral startup.
        /// </summary>
        /// <param name="settings">Telemetry settings.</param>
        public void Start(TelemetrySettings settings)
        {
            if (settings == null || !settings.Enabled) return;
            if (_Host != null) return;

            try
            {
                RadiantSettings radiant = new RadiantSettings(settings.ServiceName);
                radiant.DiagnosticCallback = message => _Logging.Debug(_Header + message);

                if (!String.IsNullOrWhiteSpace(settings.OtlpEndpoint))
                {
                    radiant.Otlp.Endpoint = settings.OtlpEndpoint;
                }
                else
                {
                    // OTLP push defaults on; disable it when no collector is configured so we do not
                    // spam a nonexistent default endpoint.
                    radiant.Otlp.Enable = false;
                }

                radiant.Prometheus.Enable = settings.PrometheusEnabled;
                if (settings.PrometheusEnabled)
                {
                    radiant.Prometheus.Port = settings.PrometheusPort;
                }

                if (!String.IsNullOrWhiteSpace(settings.LokiEndpoint))
                {
                    radiant.Loki.Enable = true;
                    radiant.Loki.Endpoint = settings.LokiEndpoint;
                }

                // Export logs (not just metrics/traces) when a Loki or OTLP sink is configured, so the
                // Admiral's own log stream -- especially exception traces -- lands in Loki for debugging.
                bool exportLogs = !String.IsNullOrWhiteSpace(settings.LokiEndpoint) || !String.IsNullOrWhiteSpace(settings.OtlpEndpoint);
                radiant.Logs.Enable = exportLogs;

                // Armada's own instruments, plus the web server and HTTP client instrumentation.
                // Subscribing to a name that emits nothing is harmless.
                radiant.Sources.AddMeter(ArmadaMetrics.MeterName);
                radiant.Sources.AddActivitySource(ArmadaMetrics.MeterName);
                radiant.Sources.AddMeter("Watson");
                radiant.Sources.AddActivitySource("Watson");
                radiant.Sources.AddMeter("Microsoft.AspNetCore.Hosting");
                radiant.Sources.AddMeter("System.Net.Http");
                foreach (string source in _AdditionalSources)
                {
                    if (String.IsNullOrWhiteSpace(source)) continue;
                    radiant.Sources.AddMeter(source);
                    radiant.Sources.AddActivitySource(source);
                }

                _SecretTags = new SecretTagListener();
                _Host = RadiantHost.Start(radiant);

                if (exportLogs && _Host.LoggerFactory != null)
                {
                    _LokiLogger = _Host.LoggerFactory.CreateLogger("Armada.Admiral");
                    _MessageForwarder = ForwardLogEntry;
                    _Logging.MessageLogged += _MessageForwarder;
                    _Logging.Debug(_Header + "bridging the Admiral log stream to the telemetry log exporter (Loki/OTLP)");
                }

                _Logging.Info(_Header + "telemetry host started for service '" + settings.ServiceName + "'" +
                    (settings.PrometheusEnabled ? " (Prometheus scrape " + radiant.Prometheus.ToScrapeUrl() + ")" : "") +
                    (!String.IsNullOrWhiteSpace(settings.OtlpEndpoint) ? " (OTLP " + settings.OtlpEndpoint + ")" : ""));
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "failed to start telemetry host: " + ex.ToString());
                _Host = null;
            }
        }

        /// <summary>
        /// Forward one SyslogLogging entry into the Radiant log exporter (Loki/OTLP). Info and above only, so
        /// Debug chatter (including Radiant's own diagnostic callback, which logs at Debug) is not shipped and
        /// cannot form a feedback loop. The message and any exception text are redacted and passed as one
        /// structured value, without the exception object, so the text is never parsed as a message template.
        /// A forwarding failure is counted and is not written back through the same logging module.
        /// </summary>
        internal void ForwardLogEntry(LogEntry entry)
        {
            if (entry == null) return;
            Microsoft.Extensions.Logging.ILogger? logger = _LokiLogger;
            if (logger == null) return;
            if (entry.Severity == Severity.Debug) return;

            try
            {
                string text = entry.Message ?? String.Empty;
                if (entry.Exception != null)
                {
                    text = text + Environment.NewLine + entry.Exception.ToString();
                }

                string redacted = SecretRedactor.Redact(text);
                LogLevel level = ToLogLevel(entry.Severity);
                RunWork? work = RunLogScope.Current;
                if (work == null)
                {
                    logger.Log(level, "{ArmadaMessage}", redacted);
                    return;
                }

                // The ids are fields of their own beside the message, for finding the lines of a run. They are never Loki labels.
                List<KeyValuePair<string, object?>> fields = new List<KeyValuePair<string, object?>>
                {
                    new KeyValuePair<string, object?>("ArmadaMessage", redacted),
                    new KeyValuePair<string, object?>("{OriginalFormat}", "{ArmadaMessage}")
                };
                if (work.LineageId != null) fields.Insert(1, new KeyValuePair<string, object?>(LineageField, work.LineageId));
                if (work.EmployeeId != null) fields.Insert(1, new KeyValuePair<string, object?>(EmployeeField, work.EmployeeId));
                if (work.MissionId != null) fields.Insert(1, new KeyValuePair<string, object?>(MissionField, work.MissionId));
                if (work.TurnId != null) fields.Insert(1, new KeyValuePair<string, object?>(TurnField, work.TurnId));
                if (work.Duty.HasValue) fields.Insert(1, new KeyValuePair<string, object?>(DutyField, TelemetryLabel.Name(work.Duty.Value)));
                logger.Log(level, default(EventId), fields, null, (_, _) => redacted);
            }
            catch
            {
                // Never let log forwarding throw back into the caller's logging path, and never log the
                // failure through the same module. The count is the record of the failure.
                Interlocked.Increment(ref _LogForwardingFailures);
            }
        }

        private static LogLevel ToLogLevel(Severity severity)
        {
            switch (severity)
            {
                case Severity.Debug: return LogLevel.Debug;
                case Severity.Info: return LogLevel.Information;
                case Severity.Warn: return LogLevel.Warning;
                case Severity.Error: return LogLevel.Error;
                case Severity.Alert:
                case Severity.Critical:
                case Severity.Emergency: return LogLevel.Critical;
                default: return LogLevel.Information;
            }
        }

        /// <summary>
        /// Dispose the telemetry host, flushing pending telemetry.
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (_MessageForwarder != null)
                {
                    _Logging.MessageLogged -= _MessageForwarder;
                    _MessageForwarder = null;
                }
                _LokiLogger = null;
                _Host?.Dispose();
                _SecretTags?.Dispose();
                _SecretTags = null;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error disposing telemetry host: " + ex.ToString());
            }
            finally
            {
                _Host = null;
            }

            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
