namespace Armada.Tui.Screens.ChatSetup
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Asks what a chat connection, a linked channel or a linked account needs, and does it.
    /// </summary>
    public class ChatDialogs
    {
        #region Public-Members

        /// <summary>
        /// Event that says a connection, a link, a linked account or a post changed.
        /// </summary>
        public const string ChangedEvent = "chat.changed";

        /// <summary>
        /// Pause between two looks at something that Armada is doing.
        /// </summary>
        public TimeSpan LookEvery { get; set; } = TimeSpan.FromSeconds(1);

        #endregion

        #region Private-Members

        private const int _Looks = 20;
        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI services.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public ChatDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The channels an employee can be allowed to write in first, and each connection as a whole. A channel that people from outside
        /// read is left out, because that permission does not count there.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>Options, whose value is a link or a connection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static async Task<List<SelectOption<string>>> SpeakableAsync(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<ChatConnection> connections = await ConnectionsAsync(context).ConfigureAwait(false);
            List<ChatLink> links = (await LinksAsync(context).ConfigureAwait(false)).Where(l => l.ChannelId != ChatLink.Direct && !l.HasOutsidePeople).ToList();
            return links.Select(l => new SelectOption<string>(l.Id, ChatWords.Channel(context.Loc, l.ChannelId, l.ChannelName) + " (" + (connections.FirstOrDefault(c => c.Id == l.ConnectionId)?.Name ?? l.ConnectionId) + ")"))
                .Concat(connections.Where(c => links.Any(l => l.ConnectionId == c.Id)).Select(c => new SelectOption<string>(c.Id, context.Loc.T("Every linked channel of {{name}}", LocalizationArgs.Of("name", c.Name))))).ToList();
        }

        /// <summary>
        /// The names of the channels and connections that a permission can be for, by id.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>Names.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static async Task<List<KeyValuePair<string, string>>> ScopeNamesAsync(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<ChatConnection> connections = await ConnectionsAsync(context).ConfigureAwait(false);
            return (await LinksAsync(context).ConfigureAwait(false)).Select(l => new KeyValuePair<string, string>(l.Id, ChatWords.Channel(context.Loc, l.ChannelId, l.ChannelName)))
                .Concat(connections.Select(c => new KeyValuePair<string, string>(c.Id, c.Name))).ToList();
        }

        /// <summary>
        /// Whether the signed-in person may set chat up.
        /// </summary>
        /// <param name="context">TUI services.</param>
        /// <returns>True for an administrator.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public static bool CanManage(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Session.IsTenantAdmin || context.Session.IsGlobalAdmin;
        }

        /// <summary>
        /// Connect Slack or Teams, or change a connection.
        /// </summary>
        /// <param name="connection">Connection to change, or null for a new one.</param>
        /// <param name="changed">Called with the connection when it is stored, and again when its state is known.</param>
        /// <returns>The dialog.</returns>
        public FormModal Connection(ChatConnection? connection = null, Action<ChatConnection>? changed = null)
        {
            bool creating = connection == null;
            ChatConnection now = connection ?? new ChatConnection { Delivery = ChatDeliveryEnum.Https };
            FormFields fields = new FormFields(_Context);
            InputField name = fields.Line("Name in Armada", now.Name, null, "acme");
            SelectField<string>? service = !creating ? null : fields.Choose("Service", nameof(ChatProviderEnum.Slack), new[]
            {
                new SelectOption<string>(nameof(ChatProviderEnum.Slack), ChatWords.Provider(ChatProviderEnum.Slack), _Context.Loc.T("Works without a public address. You need to be allowed to add an app to the workspace.")),
                new SelectOption<string>(nameof(ChatProviderEnum.Teams), ChatWords.Provider(ChatProviderEnum.Teams), _Context.Loc.T("You need an app registration in Microsoft Entra. Microsoft calls Armada, so it needs a public https address, or you use a preview that needs none."))
            });
            string keep = creating ? "" : _Context.Loc.T("Leave empty to keep the stored one") + ". ";
            InputField app = Masked(fields.Line("App-level token", "", keep + _Context.Loc.T("Starts with xapp-. Basic Information, App-Level Tokens, scope connections:write.")));
            InputField bot = Masked(fields.Line("Bot token", "", keep + _Context.Loc.T("Starts with xoxb-. OAuth & Permissions, after you install the app.")));
            InputField tenant = fields.Line("Directory (tenant) ID", now.Provider == ChatProviderEnum.Teams ? now.WorkspaceId : "", "From the Overview page of the app registration.");
            InputField application = fields.Line("Application (client) ID", now.Provider == ChatProviderEnum.Teams ? now.AppId : "", "From the Overview page of the app registration.");
            InputField secret = Masked(fields.Line("Client secret", "", keep + _Context.Loc.T("Its Value, not its ID. Certificates & secrets.")));
            InputField ends = fields.Line("The secret ends on (optional)", now.SecretExpiresUtc.HasValue ? now.SecretExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "", null, "2027-03-31");
            SelectField<string> delivery = fields.Choose("Choose how Teams reaches Armada", now.Delivery.ToString(), Enum.GetValues<ChatDeliveryEnum>().OrderByDescending(d => d).Select(d => new SelectOption<string>(d.ToString(), _Context.Loc.T(ChatWords.Delivery(d)))));

            void Follow()
            {
                bool teams = (service == null ? now.Provider.ToString() : service.Value) == nameof(ChatProviderEnum.Teams);
                app.Visible = bot.Visible = !teams;
                tenant.Visible = application.Visible = secret.Visible = ends.Visible = delivery.Visible = teams;
            }

            Follow();
            if (service != null) service.ValueChanged += (s, e) => Follow();
            ChatConnection? stored = null;
            FormModal modal = fields.Dialog(creating ? "Connect Slack or Microsoft Teams" : "Edit the connection", creating ? "Connect" : "Save", _Context.Loc.T("Armada keeps them in the vault and never shows them again."));
            modal.SubmitAsync = async () =>
            {
                ChatProviderEnum provider = service == null ? now.Provider : Enum.Parse<ChatProviderEnum>(service.Value ?? nameof(ChatProviderEnum.Slack));
                bool teams = provider == ChatProviderEnum.Teams;
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                string? wrong = teams ? null : WrongToken(app.Value, "xapp-", creating) ?? WrongToken(bot.Value, "xoxb-", creating);
                if (wrong != null) return wrong;
                if (teams && creating && String.IsNullOrWhiteSpace(secret.Value)) return "Enter the client secret.";
                DateTime? endsUtc = null;
                if (teams && !String.IsNullOrWhiteSpace(ends.Value))
                {
                    // The secret works through the whole of that day.
                    if (!DateTime.TryParseExact(ends.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime day)) return "Enter the date as year-month-day, for example 2027-03-31.";
                    endsUtc = day.AddDays(1).AddSeconds(-1).ToUniversalTime();
                }

                ChatConnectionRequest request = new ChatConnectionRequest
                {
                    SecretExpiresUtc = endsUtc,
                    Name = name.Value.Trim(),
                    Provider = creating ? provider : null,
                    AppToken = teams ? null : EntityUi.Blank(app.Value),
                    BotToken = teams ? null : EntityUi.Blank(bot.Value),
                    WorkspaceId = teams ? EntityUi.Blank(tenant.Value) : null,
                    AppId = teams ? EntityUi.Blank(application.Value) : null,
                    ClientSecret = teams ? EntityUi.Blank(secret.Value) : null,
                    Delivery = teams ? Enum.Parse<ChatDeliveryEnum>(delivery.Value ?? nameof(ChatDeliveryEnum.Https)) : null
                };
                stored = creating ? await _Context.Client.Chat.CreateConnectionAsync(request).ConfigureAwait(false) : await _Context.Client.Chat.UpdateConnectionAsync(now.Id, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || stored == null) return;
                Changed(stored, changed);
            });
            return modal;
        }

        /// <summary>
        /// Show the manifest that creates the app in Slack, to copy.
        /// </summary>
        public void SlackApp()
        {
            ScreenOps.Run(_Context, () => _Context.Client.Chat.GetManifestAsync(ChatProviderEnum.Slack), manifest =>
            {
                if (manifest == null) return;
                string text = _Context.Loc.T("On Slack's page for apps, choose Create New App, From a manifest, and paste this.") + "\nhttps://api.slack.com/apps\n\n" + manifest.Content;
                ViewerModal viewer = new ViewerModal("Create the app in Slack", new JsonOrTextViewer(text), _Context.Loc, _Context.Theme.Current);
                viewer.CopyRequested += (s, e) => _Context.Clipboard.Copy(manifest.Content, "Manifest");
                _Context.Modals.Show(viewer);
            }, "The manifest could not be read.");
        }

        /// <summary>
        /// Save the app package of a Teams connection, and say what to do with it.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public FormModal TeamsApp(ChatConnection connection)
        {
            ArgumentNullException.ThrowIfNull(connection);
            FormFields fields = new FormFields(_Context);
            InputField address = fields.Line("Public address of this Admiral", "", "Empty: the one the server is set to.", "https://armada.example.com");
            address.Visible = connection.Delivery == ChatDeliveryEnum.Https;
            InputField path = fields.Line("Save to", "armada-teams.zip", "A file on this computer.");
            ChatAppManifest? manifest = null;
            FormModal modal = fields.Dialog("App package for Teams", "Save", _Context.Loc.T("Import this package into the Teams Developer Portal, or upload it in Teams."));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(path.Value)) return "Enter a file.";
                manifest = await _Context.Client.Chat.GetManifestAsync(ChatProviderEnum.Teams, connectionId: connection.Id, address: EntityUi.Blank(address.Value)).ConfigureAwait(false);
                if (manifest?.Package == null) return "The app package could not be made.";
                if (address.Visible && manifest.MessagingEndpoint == null) return manifest.Note;
                _Context.External.SaveFile(path.Value.Trim(), Convert.FromBase64String(manifest.Package));
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || manifest == null) return;
                List<string> steps = new List<string>();
                if (manifest.MessagingEndpoint != null) steps.Add(_Context.Loc.T("Enter this as the messaging endpoint of the bot:") + "\n" + manifest.MessagingEndpoint);
                else steps.Add(_Context.Loc.T("In the Teams Developer Portal, choose Socket mode for the bot."));
                steps.Add(_Context.Loc.T("Import this package into the Teams Developer Portal, or upload it in Teams.") + "\n" + path.Value.Trim() + "\n" + manifest.CreateUrl);
                steps.Add(_Context.Loc.T("Install the app in your team and for yourself."));
                ViewerModal viewer = new ViewerModal("App package for Teams", new JsonOrTextViewer(String.Join("\n\n", steps)), _Context.Loc, _Context.Theme.Current);
                viewer.CopyRequested += (s, e) => _Context.Clipboard.Copy(manifest.MessagingEndpoint ?? manifest.CreateUrl, "Address");
                _Context.Modals.Show(viewer);
            });
            return modal;
        }

        /// <summary>
        /// Turn a connection on or off.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="changed">Called with the connection when it is stored, and again when its state is known.</param>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public void Switch(ChatConnection connection, Action<ChatConnection>? changed = null)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ScreenOps.Run(_Context, () => _Context.Client.Chat.UpdateConnectionAsync(connection.Id, new ChatConnectionRequest { Enabled = !connection.Enabled }), stored =>
            {
                if (stored != null) Changed(stored, changed);
            }, "The change could not be saved.");
        }

        /// <summary>
        /// Remove a connection after a question.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="removed">Called when it is gone.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public ConfirmDialog Remove(ChatConnection connection, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(connection);
            return Ask(_Context.Loc.T("Remove {{name}}?", LocalizationArgs.Of("name", connection.Name)), _Context.Loc.T("Armada stops reading and posting there, and forgets its tokens, its channels and the linked accounts. Conversations stay."), "Remove",
                () => _Context.Client.Chat.DeleteConnectionAsync(connection.Id), "{{name}} is removed.", connection.Name, removed);
        }

        /// <summary>
        /// Link a channel, or change a link.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="link">Link to change, or null for a new one.</param>
        /// <param name="changed">Called when it is stored.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public FormModal Link(ChatConnection connection, ChatLink? link = null, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ChatLink now = link ?? new ChatLink();
            FormFields fields = new FormFields(_Context);
            InputField? channel = link != null ? null : fields.Line("Which channel?", "", "Paste the link of the channel, or write direct for direct messages to the app.", connection.Provider == ChatProviderEnum.Slack ? "https://acme.slack.com/archives/C0123456789" : "https://teams.microsoft.com/l/channel/...");
            SelectField<string>? kind = link != null ? null : fields.Choose("What is it for?", now.Kind.ToString(), fields.Options<ChatLinkKindEnum>(ChatWords.Kind));
            SelectField<string> employee = fields.Choose("Executive or manager", now.EmployeeId, new[] { fields.Option("", "None") });
            InputField lineage = fields.Line("Lineage", now.LineageId, "Its ID, from the page of the work.", "lin_");
            SelectField<string> listen = fields.Choose("It listens to", now.Listen.ToString(), fields.Options<ChatListenEnum>(ChatWords.Listen), "With every message it reads the channel a few messages at a time and decides itself whether to answer.");
            SelectField<string> show = fields.Choose("It shows", now.Show.ToString(), fields.Options<ChatShowEnum>(ChatWords.Show));
            SelectField<string> posters = fields.Choose("Who may write", now.Posters.ToString(), fields.Options<ChatPostersEnum>(ChatWords.Posters));
            MultiSelectField<string> people = fields.ChooseMany("People", now.UserIds, now.UserIds.Select(id => new SelectOption<string>(id, _Context.Names.Person(id) ?? id)));
            ToggleField outside = fields.Toggle("People from outside the organization read this channel", now.HasOutsidePeople, "They can read everything that is posted here.");
            ToggleField strangers = fields.Toggle("People who have not linked an account may wake it", now.OutsidersMayWake, "It reads what they write as information, never as an order.");
            MultiSelectField<string> answers = fields.ChooseMany("Answered in chat", now.AnswerKinds, ChatWords.AnswerKinds.Select(k => new SelectOption<string>(k.Key, _Context.Loc.T(k.Value[0]),
                _Context.Loc.T("Buttons: {{answers}}", LocalizationArgs.Of("answers", _Context.Loc.T(k.Value[1]))))), ChatWords.AnswerKindsHint);

            void Follow()
            {
                string chosen = kind == null ? now.Kind.ToString() : kind.Value ?? "";
                employee.Visible = chosen == nameof(ChatLinkKindEnum.Office) || chosen == nameof(ChatLinkKindEnum.TeamFeed);
                lineage.Visible = chosen == nameof(ChatLinkKindEnum.Lineage);
                listen.Visible = chosen == nameof(ChatLinkKindEnum.Office) && now.ChannelId != ChatLink.Direct;
                strangers.Visible = listen.Visible;
                answers.Visible = chosen == nameof(ChatLinkKindEnum.NeedsYou);
                people.Visible = posters.Value == nameof(ChatPostersEnum.NamedPeople);
            }

            Follow();
            if (kind != null) kind.ValueChanged += (s, e) => Follow();
            posters.ValueChanged += (s, e) => Follow();
            string? warned = null;
            FormModal modal = fields.Dialog(link == null ? "Link a channel" : "Edit the linked channel", link == null ? "Link it" : "Save", connection.Name + (link == null ? "\n" + _Context.Loc.T(connection.Provider == ChatProviderEnum.Slack ? "In Slack: right-click the channel, Copy, Copy link. Its name works too, such as #builds. Invite the app to the channel first." : "In Teams: More options on the channel, Get link to channel. The app has to be installed in its team.") : ", " + ChatWords.Channel(_Context.Loc, now.ChannelId, now.ChannelName)));
            modal.SubmitAsync = async () =>
            {
                ChatLinkRequest request = new ChatLinkRequest
                {
                    Employee = employee.Visible ? EntityUi.Blank(employee.Value) : null,
                    LineageId = lineage.Visible ? EntityUi.Blank(lineage.Value) : null,
                    Listen = Enum.Parse<ChatListenEnum>(listen.Value ?? nameof(ChatListenEnum.Mentions)),
                    Show = Enum.Parse<ChatShowEnum>(show.Value ?? nameof(ChatShowEnum.Summaries)),
                    Posters = Enum.Parse<ChatPostersEnum>(posters.Value ?? nameof(ChatPostersEnum.LinkedPeople)),
                    UserIds = people.Visible ? people.Values.ToList() : null,
                    HasOutsidePeople = outside.Value,
                    OutsidersMayWake = strangers.Visible ? strangers.Value : null,
                    AnswerKinds = answers.Visible ? answers.Values.ToList() : null
                };
                if (employee.Visible && request.Employee == null) return "Choose an employee.";
                if (lineage.Visible && request.LineageId == null) return "Enter the ID of the lineage.";
                if (people.Visible && request.UserIds!.Count == 0) return "Choose who may write.";
                if (link != null)
                {
                    await _Context.Client.Chat.UpdateLinkAsync(link.Id, request).ConfigureAwait(false);
                    return null;
                }

                if (String.IsNullOrWhiteSpace(channel!.Value)) return connection.Provider == ChatProviderEnum.Slack ? "Paste the link of a channel, or write its name." : "Paste the link of a channel.";
                ChatChannelCheck? check = await _Context.Client.Chat.CheckChannelAsync(connection.Id, channel.Value.Trim()).ConfigureAwait(false);
                if (check?.LinkId != null) return check.Message;
                // What is in the way is said once; a person who knows better submits again.
                if (check != null && !check.Ready && warned != channel.Value)
                {
                    warned = channel.Value;
                    return _Context.Loc.T(check.Message) + " " + _Context.Loc.T("Submit again to link it anyway.");
                }

                request.ChannelId = check?.ChannelId ?? channel.Value.Trim();
                if (check?.HasOutsidePeople == true) request.HasOutsidePeople = true;
                request.ConnectionId = connection.Id;
                request.Kind = Enum.Parse<ChatLinkKindEnum>(kind!.Value ?? nameof(ChatLinkKindEnum.Office));
                await _Context.Client.Chat.CreateLinkAsync(request).ConfigureAwait(false);
                return null;
            };
            bool open = true;
            _Context.Modals.Show(modal, result =>
            {
                open = false;
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                changed?.Invoke();
            });
            ScreenOps.Quiet(_Context, () => Organization.PeerDialogs.EmployeesAsync(_Context.Client), everyone =>
            {
                if (!open) return;
                // Before the list arrives the stored employee is not a choice yet, so the field may have let it go.
                string? chosen = String.IsNullOrEmpty(employee.Value) ? now.EmployeeId : employee.Value;
                // The stored employee arriving is not an edit: the form opens without unsaved changes.
                modal.Form.Fill(() =>
                {
                    employee.Options = everyone.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, e.Name)).ToList();
                    employee.SetValue(chosen ?? "");
                });
            });
            ScreenOps.Quiet(_Context, () => ArmadaPaging.ReadWholeAsync(new PagedQuery(), _Context.Client.Users.ListAsync), page =>
            {
                if (!open || page == null) return;
                List<string> chosen = people.Values.ToList();
                modal.Form.Fill(() =>
                {
                    people.Options = page.Objects.OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase).Select(u => new SelectOption<string>(u.Id, u.Email)).ToList();
                    people.SetValues(chosen, false);
                });
            });
            return modal;
        }

        /// <summary>
        /// Turn a link on or off.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="changed">Called when it is stored.</param>
        /// <exception cref="ArgumentNullException">Thrown when the link is null.</exception>
        public void Switch(ChatLink link, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(link);
            ScreenOps.Run(_Context, () => _Context.Client.Chat.UpdateLinkAsync(link.Id, new ChatLinkRequest { Enabled = !link.Enabled }), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                changed?.Invoke();
            }, "The change could not be saved.");
        }

        /// <summary>
        /// Remove a link after a question.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="removed">Called when it is gone.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the link is null.</exception>
        public ConfirmDialog Remove(ChatLink link, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(link);
            return Ask(_Context.Loc.T("Remove {{name}}?", LocalizationArgs.Of("name", ChatWords.Channel(_Context.Loc, link.ChannelId, link.ChannelName))), _Context.Loc.T("Armada stops reading and posting there. Conversations stay."), "Remove",
                () => _Context.Client.Chat.DeleteLinkAsync(link.Id), "{{name}} is not linked any more.", ChatWords.Channel(_Context.Loc, link.ChannelId, link.ChannelName), removed);
        }

        /// <summary>
        /// Post a test, and say whether it arrived once that is known.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="done">Called when the answer is known, or after a while.</param>
        /// <returns>A task that ends with the answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the link is null.</exception>
        public Task Test(ChatLink link, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(link);
            return ScreenOps.Run(_Context, async () =>
            {
                ChatPost? post = await _Context.Client.Chat.TestLinkAsync(link.Id).ConfigureAwait(false);
                for (int look = 0; post != null && look < _Looks && post.State != ChatPostStateEnum.Sent && post.State != ChatPostStateEnum.Undelivered; look++)
                {
                    await Task.Delay(LookEvery).ConfigureAwait(false);
                    string id = post.Id;
                    EnumerationResult<ChatPost>? page = await _Context.Client.Chat.EnumeratePostsAsync(new ChatPostEnumerateRequest { ConnectionId = link.ConnectionId, MaxResults = 100 }).ConfigureAwait(false);
                    post = page?.Objects.FirstOrDefault(p => p.Id == id) ?? post;
                }

                return post;
            }, post =>
            {
                if (post?.State == ChatPostStateEnum.Sent) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The test arrived in the channel.");
                else if (post?.State == ChatPostStateEnum.Undelivered) _Context.Notifications.Toast(NotificationSeverityEnum.Error, _Context.Loc.T("Not delivered") + ": " + _Context.Loc.T(post.Error ?? ""));
                else ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The test still waits. It is posted as soon as the connection works.");
                done?.Invoke();
            }, "The test could not be sent.");
        }

        /// <summary>
        /// Show the person a code that links their own chat account.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="closed">Called when the person closes it.</param>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public void LinkAccount(ChatConnection connection, Action? closed = null)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ScreenOps.Run(_Context, () => _Context.Client.Chat.CreateLinkCodeAsync(connection.Id), code =>
            {
                if (code == null) return;
                string line = ChatPeopleService.LinkWord + " " + code.Code;
                string text = _Context.Loc.T("Send this to the app in {{service}}, as a direct message:", LocalizationArgs.Of("service", ChatWords.Provider(connection.Provider))) + "\n\n" + line
                    + "\n\n" + _Context.Loc.T("It works once, until {{time}}.", LocalizationArgs.Of("time", _Context.Loc.FormatDateTime(code.ExpiresUtc)))
                    + "\n\n" + _Context.Loc.T("Only linked people are heard, with the rights they have in Armada. Writing yes in a channel approves nothing.");
                if (connection.State != ChatConnectionStateEnum.Connected) text += "\n\n" + _Context.Loc.T("This works once the connection does.");
                ViewerModal viewer = new ViewerModal("Link your chat account", new JsonOrTextViewer(text), _Context.Loc, _Context.Theme.Current);
                viewer.CopyRequested += (s, e) => _Context.Clipboard.Copy(line, "Code");
                _Context.Modals.Show(viewer, _ => closed?.Invoke());
            }, "That did not work.");
        }

        /// <summary>
        /// Unlink an account after a question.
        /// </summary>
        /// <param name="person">Account.</param>
        /// <param name="removed">Called when it is unlinked.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the account is null.</exception>
        public ConfirmDialog Unlink(ChatPerson person, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(person);
            return Ask(_Context.Loc.T("Unlink {{name}}?", LocalizationArgs.Of("name", person.AccountName ?? person.AccountId)), _Context.Loc.T("What this account writes counts as text from a stranger at once."), "Unlink",
                () => _Context.Client.Chat.UnlinkAccountAsync(person.Id), "{{name}} is not linked any more.", person.AccountName ?? person.AccountId, removed);
        }

        #endregion

        #region Private-Methods

        private static async Task<List<ChatConnection>> ConnectionsAsync(TuiContext context)
        {
            return (await ArmadaPaging.ReadAllAsync(new ChatConnectionEnumerateRequest(), (q, ct) => context.Client.Chat.EnumerateConnectionsAsync(q, ct), 20, default).ConfigureAwait(false)).ToList();
        }

        private static async Task<List<ChatLink>> LinksAsync(TuiContext context)
        {
            return (await ArmadaPaging.ReadAllAsync(new ChatLinkEnumerateRequest(), (q, ct) => context.Client.Chat.EnumerateLinksAsync(q, ct), 20, default).ConfigureAwait(false)).ToList();
        }

        private static InputField Masked(InputField field)
        {
            field.Masked = true;
            return field;
        }

        // The value itself is not repeated.
        private static string? WrongToken(string? value, string start, bool required)
        {
            string given = (value ?? "").Trim();
            if (given.Length == 0) return !required ? null : start == "xapp-" ? "Enter the app-level token." : "Enter the bot token.";
            if (given.StartsWith(start, StringComparison.Ordinal)) return null;
            if (start == "xapp-") return given.StartsWith("xoxb-", StringComparison.Ordinal) ? "This is the bot token. The app-level token starts with xapp-." : "An app-level token starts with xapp-.";
            return given.StartsWith("xapp-", StringComparison.Ordinal) ? "This is the app-level token. The bot token starts with xoxb-." : "A bot token starts with xoxb-.";
        }

        private ConfirmDialog Ask(string title, string text, string act, Func<Task> work, string done, string name, Action? after)
        {
            ConfirmDialog confirm = _Context.Confirm(title, text, () => ScreenOps.RunVoid(_Context, work, () =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, done, LocalizationArgs.Of("name", name));
                after?.Invoke();
            }, "The change could not be saved."), act);
            confirm.Destructive = true;
            return confirm;
        }

        // Says how a connection that was just changed stands once that is known.
        private void Changed(ChatConnection stored, Action<ChatConnection>? changed)
        {
            changed?.Invoke(stored);
            if (stored.State != ChatConnectionStateEnum.Connecting)
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                return;
            }

            ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Connecting...");
            ScreenOps.Quiet(_Context, async () =>
            {
                ChatConnection current = stored;
                for (int look = 0; look < _Looks && current.State == ChatConnectionStateEnum.Connecting; look++)
                {
                    await Task.Delay(LookEvery).ConfigureAwait(false);
                    current = await _Context.Client.Chat.GetConnectionAsync(stored.Id).ConfigureAwait(false) ?? current;
                }

                return current;
            }, current =>
            {
                string? reason = ChatWords.Reason(_Context.Loc, current, _Context.Clock.UtcNow);
                string text = ChatWords.State(_Context.Loc, current, out StatusSeverityEnum severity) + (reason == null ? "" : ". " + reason);
                _Context.Notifications.Toast(severity == StatusSeverityEnum.Success ? NotificationSeverityEnum.Success : severity == StatusSeverityEnum.Error ? NotificationSeverityEnum.Error : NotificationSeverityEnum.Warning, text);
                changed?.Invoke(current);
            });
        }

        #endregion
    }
}
