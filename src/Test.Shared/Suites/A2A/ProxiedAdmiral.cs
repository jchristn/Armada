namespace Test.Shared.Suites.A2A
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Proxy;
    using Armada.Proxy.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A real Admiral behind a real proxy on loopback, with the tunnel between them open.
    /// </summary>
    internal sealed class ProxiedAdmiral : IDisposable
    {
        internal A2AWorld World { get; private set; } = null!;

        internal ArmadaProxyServer Proxy { get; private set; } = null!;

        internal ProxySettings Settings { get; private set; } = null!;

        // The address of the Admiral at the proxy.
        internal string Address => "http://127.0.0.1:" + Settings.Port + "/instances/" + World.Server.Settings.RemoteControl.InstanceId;

        internal static async Task<ProxiedAdmiral> StartAsync(string label, string instance, string password, Action<ProxySettings>? configure = null)
        {
            string directory = TestTemp.NewDirectory(label);
            ProxySettings settings = new ProxySettings { Hostname = "127.0.0.1", Password = password, DataDirectory = directory, LogDirectory = Path.Combine(directory, "logs") };
            configure?.Invoke(settings);
            settings.InitializeDirectories();
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            ProxiedAdmiral home = new ProxiedAdmiral { Settings = settings };
            try
            {
                home.Proxy = await TestPorts.StartOnFreePortsAsync(1, async ports =>
                {
                    settings.Port = ports[0];
                    ArmadaProxyServer candidate = new ArmadaProxyServer(quiet, settings, quiet: true);
                    try
                    {
                        await candidate.StartAsync().ConfigureAwait(false);
                        return candidate;
                    }
                    catch
                    {
                        candidate.Dispose();
                        throw;
                    }
                }).ConfigureAwait(false);
                home.World = await A2AWorld.StartAsync(label + "-home", admiral =>
                {
                    admiral.RemoteControl.Enabled = true;
                    admiral.RemoteControl.TunnelUrl = "ws://127.0.0.1:" + settings.Port + "/tunnel";
                    admiral.RemoteControl.Password = password;
                    admiral.RemoteControl.InstanceId = instance;
                    admiral.A2A.PublicBaseUrl = "http://127.0.0.1:" + settings.Port + "/instances/" + instance;
                }).ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(home.World.Server.Server!.Components.RemoteTunnel.GetStatus().State == RemoteTunnelStateEnum.Connected), A2AWorld.TimeoutMs).ConfigureAwait(false), "the tunnel connects");
                return home;
            }
            catch
            {
                home.Dispose();
                throw;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            World?.Dispose();
            Proxy?.Dispose();
        }
    }
}
