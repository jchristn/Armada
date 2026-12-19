namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The addresses of Microsoft that the Teams connector uses. Only a test names others.
    /// </summary>
    internal sealed class TeamsAddresses
    {
        internal string Login { get; set; } = "https://login.microsoftonline.com/";

        internal string OpenId { get; set; } = "https://login.botframework.com/v1/.well-known/openidconfiguration";

        // Where a first message goes before an activity named an address.
        internal string Service { get; set; } = "https://smba.trafficmanager.net/teams/";

        internal IReadOnlyList<string> Sockets { get; set; } = new[]
        {
            "https://amer.botapi.skype.com/v3/websockets/connect", "https://emea.botapi.skype.com/v3/websockets/connect", "https://apac.botapi.skype.com/v3/websockets/connect"
        };

        // A socket that is silent for so long is gone. Microsoft pings every 15 seconds.
        internal TimeSpan SocketSilence { get; set; } = TimeSpan.FromSeconds(30);

        internal bool AllowsPlainHttp { get; set; } = false;
    }
}
