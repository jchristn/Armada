namespace Armada.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.Loader;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Postgresql;
    using Armada.Core.Services.Hosting;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Email;
    using Armada.Onboarding.Payments;
    using Armada.Onboarding.Services;
    using Armada.Onboarding.Settings;
    using SyslogLogging;

    /// <summary>
    /// Armada.Onboarding entry point.
    /// </summary>
    public class Program
    {
        private static LoggingModule? _Logging = null;

        static async Task<int> Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                Exception? ex = e.ExceptionObject as Exception;
                string msg = "[Program] FATAL unhandled exception: " + (ex?.ToString() ?? "unknown");
                try { _Logging?.Warn(msg); } catch { }
                Console.Error.WriteLine(msg);
                InitProcessExit.ExitIfNeeded(e.IsTerminating);
            };

            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                try { _Logging?.Warn("[Program] unobserved task exception: " + e.Exception?.Message); } catch { }
                e.SetObserved();
            };

            Console.WriteLine(Constants.ProductName + " Onboarding v" + Constants.ProductVersion);
            Console.WriteLine();

            OnboardingSettings settings;
            try
            {
                settings = OnboardingSettingsLoader.Load(GetExplicitConfigPath(args));
            }
            catch (Exception e) when (e is InvalidDataException || e is ArgumentException || e is System.Text.Json.JsonException || e is IOException)
            {
                Console.Error.WriteLine("Settings are not valid: " + e.Message);
                return 1;
            }

            Directory.CreateDirectory(settings.LogDirectory);
            _Logging = new LoggingModule();
            // Without this the library leaves the console off when standard output is not a terminal, and Docker, systemd and
            // a pipe would get no log lines. It must be set before EnableConsole.
            _Logging.Settings.DetectConsole = false;
            _Logging.Settings.EnableConsole = true;
            // Where the output is collected instead of shown, ANSI colors are noise.
            _Logging.Settings.EnableColors = !Console.IsOutputRedirected;
            _Logging.Settings.MinimumSeverity = settings.DebugLogging ? Severity.Debug : Severity.Info;
            _Logging.Settings.FileLogging = FileLoggingMode.FileWithDate;
            _Logging.Settings.LogFilename = Path.Combine(settings.LogDirectory, "onboarding.log");

            OnboardingDatabase database = new OnboardingDatabase(settings.Database.Type, settings.Database.ConnectionString);
            try
            {
                await database.WaitUntilReachableAsync(PostgresqlReadiness.DefaultLimit, reason => _Logging.Warn("[Program] waiting for the database: " + reason)).ConfigureAwait(false);
            }
            catch (DatabaseUnreachableException e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }

            await database.InitializeAsync().ConfigureAwait(false);
            SecretProtector protector = await SecretProtector.CreateAsync(settings.EncryptionKey, database, DateTime.UtcNow).ConfigureAwait(false);

            List<AdmiralGateway> gateways = settings.Admirals.Select(a => new AdmiralGateway(a)).ToList();
            AdmiralRegistry admirals = new AdmiralRegistry(gateways, settings.DefaultAdmiral.Id);
            foreach (AdmiralGateway gateway in gateways)
            {
                if (String.IsNullOrWhiteSpace(settings.FindAdmiral(gateway.AdmiralId)?.SysadminToken))
                {
                    _Logging.Warn("[Program] Admiral " + gateway.AdmiralId + " has no provisioning credential; set ARMADA_ONBOARDING_ADMIRAL_TOKEN. Sign-up and billing will fail.");
                }
            }

            IEmailSender email = String.IsNullOrWhiteSpace(settings.Email.SmtpHost)
                ? new OutboxEmailSender(settings.Email.OutboxDirectory, settings.Email.From)
                : new SmtpEmailSender(settings.Email);
            if (email is OutboxEmailSender) _Logging.Warn("[Program] no SMTP host is set; emails are written to " + settings.Email.OutboxDirectory);

            IPaymentProvider payments = settings.Payments.Enabled ? new StripePaymentProvider(settings.Payments) : new DisabledPaymentProvider();
            if (!payments.Enabled) _Logging.Info("[Program] billing is disabled (no payment secret key); only the free plan is offered");

            OnboardingContext context = new OnboardingContext(settings, database, admirals, email, payments, protector, TimeProvider.System, _Logging);
            using (OnboardingServices services = new OnboardingServices(context))
            {
                await services.Plans.SeedAsync().ConfigureAwait(false);
                await services.Staff.SeedAsync(
                    Environment.GetEnvironmentVariable(OnboardingSettingsLoader.StaffEmailVariable),
                    Environment.GetEnvironmentVariable(OnboardingSettingsLoader.StaffPasswordVariable)).ConfigureAwait(false);

                using (OnboardingServer server = new OnboardingServer(services))
                {
                    server.Start();
                    if (settings.RunJobs) services.Jobs.Start();
                    Console.WriteLine("Onboarding running on port " + settings.Port + ", public URL " + settings.PublicUrl);

                    ManualResetEventSlim stop = new ManualResetEventSlim(false);
                    AssemblyLoadContext.Default.Unloading += ctx => stop.Set();
                    Console.CancelKeyPress += (sender, e) =>
                    {
                        e.Cancel = true;
                        stop.Set();
                    };

                    stop.Wait();
                    _Logging.Info("[Program] stopping");
                }
            }

            foreach (AdmiralGateway gateway in gateways) gateway.Dispose();
            return 0;
        }

        private static string? GetExplicitConfigPath(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (String.Equals(args[i], "--config", StringComparison.OrdinalIgnoreCase) && (i + 1) < args.Length) return args[i + 1];
            }

            return null;
        }
    }
}
