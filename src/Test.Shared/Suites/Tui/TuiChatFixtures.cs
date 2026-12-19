namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// Slack and Teams as a server tells them: two workspaces, two channels, a linked person and two posts.
    /// </summary>
    internal static class TuiChatFixtures
    {
        internal const string Slack = "chc_aju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Teams = "chc_bju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Office = "chl_aju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Direct = "chl_bju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Person = "chp_aju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Posted = "chm_aju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Refused = "chm_bju2k9x1q8z7w6v5u4t3s2r1";
        internal const string Blocked = "The app is not in this channel. Write /invite and the app's name there, then check again.";
        internal const string Manifest = "{\n  \"display_information\": { \"name\": \"Armada\" }\n}";
        internal const string Code = "K7PM2XQ9";

        internal static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiPublishingFixtures.Server();
            stub.Page("/api/v1/chat/connections/enumerate", Pages(Connections()));
            foreach (ChatConnection connection in Connections())
            {
                string path = "/api/v1/chat/connections/" + connection.Id;
                foreach (string method in new[] { "GET", "PUT" }) stub.Json(method, path, ArmadaJson.Serialize(connection));
                stub.Json("DELETE", path, "{}");
                stub.Json("POST", path + "/link-code", ArmadaJson.Serialize(new ChatLinkCodeResult { Code = Code, ExpiresUtc = DateTime.UtcNow.AddMinutes(10), Instruction = "Send this to the Armada app in Slack as a direct message: link " + Code }));
            }

            stub.Json("POST", "/api/v1/chat/connections/" + Slack + "/check-channel", ArmadaJson.Serialize(new ChatChannelCheck { ChannelId = "C0123456789", Name = "builds", Code = "not_in_channel", Message = Blocked }));
            stub.Json("GET", "/api/v1/chat/manifests/Slack", ArmadaJson.Serialize(new ChatAppManifest { Provider = ChatProviderEnum.Slack, Content = Manifest, CreateUrl = "https://api.slack.com/apps?new_app=1" }));
            stub.Json("GET", "/api/v1/chat/manifests/Teams", ArmadaJson.Serialize(new ChatAppManifest { Provider = ChatProviderEnum.Teams, Content = Manifest, CreateUrl = "https://dev.teams.microsoft.com/apps", Package = Convert.ToBase64String(new byte[] { 80, 75, 3, 4 }), PackageFileName = "armada-teams.zip", MessagingEndpoint = "https://armada.example.com/api/v1/chat/teams/" + Teams }));
            stub.Json("GET", "/api/v1/chat/connections/acme", ArmadaJson.Serialize(Connections()[0]));
            stub.Json("POST", "/api/v1/chat/connections", ArmadaJson.Serialize(Connections()[0]));
            stub.Page("/api/v1/chat/links/enumerate", Pages(Links()));
            foreach (ChatLink link in Links())
            {
                string path = "/api/v1/chat/links/" + link.Id;
                foreach (string method in new[] { "GET", "PUT" }) stub.Json(method, path, ArmadaJson.Serialize(link));
                stub.Json("DELETE", path, "{}");
                stub.Json("POST", path + "/test", ArmadaJson.Serialize(new ChatPost { Id = Posted, ConnectionId = Slack, LinkId = link.Id, ChannelId = link.ChannelId, Text = "Armada is here.", State = ChatPostStateEnum.Waiting }));
            }

            stub.Json("POST", "/api/v1/chat/links", ArmadaJson.Serialize(Links()[0]));
            stub.Page("/api/v1/chat/people/enumerate", Pages(new[] { new ChatPerson { Id = Person, ConnectionId = Slack, AccountId = "U0123ABCD", AccountName = "dana", UserId = "usr_admin", LastSeenUtc = DateTime.UtcNow.AddMinutes(-3) } }));
            stub.Json("DELETE", "/api/v1/chat/people/" + Person, "{}");
            stub.Page("/api/v1/chat/posts/enumerate", Pages(Posts()));
            return stub;
        }

        internal static List<ChatConnection> Connections()
        {
            return new List<ChatConnection>
            {
                new ChatConnection { Id = Slack, Name = "acme", Provider = ChatProviderEnum.Slack, Delivery = ChatDeliveryEnum.Socket, State = ChatConnectionStateEnum.Connected, WorkspaceName = "Acme Corporation", HasCredentials = true, LastEventUtc = DateTime.UtcNow.AddMinutes(-3), MissingPermissions = new List<ChatMissingPermission> { new ChatMissingPermission { Permission = "channels:read", Effect = "Names of channels are not shown." } } },
                new ChatConnection { Id = Teams, Name = "contoso-partners", Provider = ChatProviderEnum.Teams, Delivery = ChatDeliveryEnum.Https, State = ChatConnectionStateEnum.Failed, LastErrorCode = "invalid_auth", LastError = "Microsoft refused the client secret. Make a new one and enter its value.", WorkspaceId = "11111111-2222-3333-4444-555555555555", AppId = "66666666-7777-8888-9999-000000000000", HasCredentials = true, SecretExpiresUtc = DateTime.UtcNow.AddDays(5), InboundPath = "/api/v1/chat/teams/" + Teams }
            };
        }

        internal static List<ChatLink> Links()
        {
            return new List<ChatLink>
            {
                new ChatLink { Id = Office, ConnectionId = Slack, ChannelId = "C0123456789", ChannelName = "builds", Kind = ChatLinkKindEnum.Office, EmployeeId = "emp_reviewer", HasOutsidePeople = true },
                new ChatLink { Id = Direct, ConnectionId = Slack, ChannelId = ChatLink.Direct, Kind = ChatLinkKindEnum.NeedsYou }
            };
        }

        internal static List<ChatPost> Posts()
        {
            return new List<ChatPost>
            {
                new ChatPost { Id = Posted, ConnectionId = Slack, LinkId = Office, ChannelId = "C0123456789", AuthorName = "Builder", Text = "**To Director:** The build is green.", State = ChatPostStateEnum.Sent, SentUtc = DateTime.UtcNow },
                new ChatPost { Id = Refused, ConnectionId = Slack, LinkId = Office, ChannelId = "C0123456789", Text = "The nightly build is green again.", State = ChatPostStateEnum.Undelivered, ErrorCode = "not_in_channel", Error = "The app is not in this channel. Invite it there." }
            };
        }

        internal static string Pages<T>(IEnumerable<T> items)
        {
            return "[" + String.Join(",", items.Select(i => ArmadaJson.Serialize(i))) + "]";
        }
    }
}
