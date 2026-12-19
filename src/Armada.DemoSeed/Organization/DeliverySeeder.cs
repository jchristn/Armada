namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Seeds what connects the organization to the world: the Vault, registries and releases, tool servers, files, and the agents of
    /// other companies. Every name, address and value is made up.
    /// </summary>
    public sealed class DeliverySeeder
    {
        private readonly DatabaseDriver _Db;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly string _DataDirectory;
        private readonly List<string> _Artifacts = new List<string>();
        private string _Registry = "";
        private string _Grant = "";

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="dataDirectory">Data directory.</param>
        public DeliverySeeder(DatabaseDriver db, ArmadaSettings settings, LoggingModule logging, string dataDirectory)
        {
            _Db = db ?? throw new ArgumentNullException(nameof(db));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _DataDirectory = dataDirectory ?? throw new ArgumentNullException(nameof(dataDirectory));
        }

        /// <summary>
        /// Set up what has a service of its own. Runs before the rows, which lock the database.
        /// </summary>
        /// <param name="story">Story. The secrets are added to it.</param>
        /// <param name="protector">Encrypts the values with the key of this data directory.</param>
        /// <returns>Task.</returns>
        public async Task PrepareAsync(DemoStory story, SecretProtector protector)
        {
            ArgumentNullException.ThrowIfNull(story);
            AuthContext person = story.People.Administrator();
            SecretStore store = new SecretStore(_Db, protector);
            async Task Secret(string name, SecretKindEnum kind, string about, int? days)
            {
                string value = "made-up-" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
                story.Secrets[name] = await store.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = name, Kind = kind, Description = about, ExpiresUtc = days == null ? null : story.Now.AddDays(days.Value) }, value, story.People.AdministratorId).ConfigureAwait(false);
            }

            await Secret("payments-sandbox", SecretKindEnum.Token, "Test account of the payment provider. No real money.", 24).ConfigureAwait(false);
            await Secret("design-kit-feed", SecretKindEnum.RegistryKey, "Pushes the design kit to the package feed.", 5).ConfigureAwait(false);
            await Secret("github-webhook", SecretKindEnum.WebhookSecret, "Signs what GitHub sends to the trigger storefront issues.", null).ConfigureAwait(false);
            await Secret("northlight-peer", SecretKindEnum.PeerCredential, "How the agents of Northlight Logistics sign in.", 80).ConfigureAwait(false);

            AuthorityService authority = new AuthorityService(_Db);
            AuthorityResult<SecretGrant> grant = await new SecretGrantService(_Db, authority, new SecretDeliveryPlanner(_Db)).GrantAsync(person, new SecretGrantRequest
            {
                Secret = story.Secrets["payments-sandbox"].Id, Employee = story.IdOf("Senior Engineer"), DeliveryMode = SecretDeliveryModeEnum.EnvironmentVariable, VariableName = "PAYMENTS_SANDBOX_KEY", KeyReach = "The test account only", ExpiresUtc = story.Now.AddDays(20),
                Scopes = new List<SecretGrantScope> { new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Vessel, Value = story.Vessels["checkout-api"].Id } }
            }).ConfigureAwait(false);
            _Grant = grant.Value?.Id ?? throw new InvalidOperationException("The grant was refused: " + JsonSerializer.Serialize(grant));

            await RegistryAsync(story, person, authority).ConfigureAwait(false);
            await ToolServersAsync(story).ConfigureAwait(false);
            await FilesAsync(person).ConfigureAwait(false);
            await PartnerAsync(story).ConfigureAwait(false);
        }

        /// <summary>
        /// Seed what happened with it.
        /// </summary>
        /// <param name="story">Story.</param>
        /// <returns>Task.</returns>
        public async Task SeedAsync(DemoStory story)
        {
            ArgumentNullException.ThrowIfNull(story);
            await UsesAsync(story).ConfigureAwait(false);
            await ReleasesAsync(story).ConfigureAwait(false);
            await PeersAsync(story).ConfigureAwait(false);
            for (int i = 0; i < _Artifacts.Count; i++)
                await story.Rows.ExecuteAsync("UPDATE artifacts SET created_utc = @at, employee_id = @who, origin = 'Mission' WHERE id = @id", new Row { ["at"] = story.Ago(4 + (3 * i)), ["who"] = story.IdOf(i == 0 ? "Product Lead" : "QA Lead"), ["id"] = _Artifacts[i] }).ConfigureAwait(false);
            // What the Product Lead found belongs to the specification that it went into; the other two to the work of the QA Lead's team.
            await story.Rows.ExecuteAsync("UPDATE artifacts SET mission_id = (SELECT id FROM missions WHERE title = 'Specify partial refunds' LIMIT 1), lineage_id = (SELECT lineage_id FROM missions WHERE title = 'Specify partial refunds' LIMIT 1) WHERE id = @id", new Row { ["id"] = _Artifacts[0] }).ConfigureAwait(false);
            await story.Rows.AddAsync("notification_endpoints", new Row
            {
                ["id"] = story.Id("nep_"), ["name"] = "Team chat", ["url"] = "https://hooks.example.com/armada", ["min_severity"] = "Warning", ["cooldown_seconds"] = 300, ["active"] = false, ["created_by_user_id"] = story.People.OwnerId, ["created_utc"] = story.Ago(30)
            }).ConfigureAwait(false);
        }

        private async Task RegistryAsync(DemoStory story, AuthContext person, AuthorityService authority)
        {
            Vessel kit = story.Vessels["design-kit"];
            string feed = Path.Combine(_DataDirectory, "feed");
            Directory.CreateDirectory(feed);
            PackageRegistry registry = await _Db.Registries.CreateAsync(new PackageRegistry
            {
                TenantId = Constants.DefaultTenantId, Name = "Team feed", Kind = RegistryKindEnum.NuGet, Url = Path.Combine(_Settings.DataDirectory, "feed"), KeyReach = "A folder on this computer, so a release never leaves it", KeyState = RegistryKeyStateEnum.Good,
                Packages = new List<RegistryPackage> { new RegistryPackage { VesselId = kit.Id, Package = "Larkspur.DesignKit", ArtifactPattern = "*.nupkg" } }
            }).ConfigureAwait(false);
            _Registry = registry.Id;
            await _Db.WorkflowProfiles.CreateAsync(new WorkflowProfile
            {
                TenantId = Constants.DefaultTenantId, UserId = story.People.OwnerId, Name = "Design kit", Description = "Packs the design kit", Scope = WorkflowProfileScopeEnum.Vessel, VesselId = kit.Id, IsDefault = true, PackageCommand = "dotnet pack -c Release -o dist --nologo"
            }).ConfigureAwait(false);
            AuthorityResult<AuthorityItem> publish = await new AuthorityGrantService(_Db, authority).GrantAsync(person, story.IdOf("Release Engineer"), new AuthorityGrantRequest
            {
                Kind = AuthorityKindEnum.Publish, Reason = "Publishes the design kit to the feed of the team.", Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Registry, registry.Id), new AuthorityScope(AuthorityScopeKindEnum.Vessel, kit.Id) }
            }).ConfigureAwait(false);
            if (publish.Value == null) throw new InvalidOperationException("Publish authority was refused: " + JsonSerializer.Serialize(publish));
        }

        private async Task ToolServersAsync(DemoStory story)
        {
            await _Db.ToolServers.CreateAsync(new ToolServer
            {
                TenantId = Constants.DefaultTenantId, Name = "order-search", Description = "Finds test orders by customer, day or amount", Transport = ToolServerTransportEnum.Http, Url = "https://tools.example.com/orders/mcp", EffectClass = ToolServerEffectClassEnum.ReadOnly,
                Health = ToolServerHealthEnum.Healthy, ProbedTools = new List<string> { "find_orders", "read_order" }, LastProbeUtc = story.Ago(0, 5), CreatedByUserId = story.People.OwnerId, CreatedUtc = story.Ago(25)
            }).ConfigureAwait(false);
            await _Db.ToolServers.CreateAsync(new ToolServer
            {
                TenantId = Constants.DefaultTenantId, Name = "helpdesk", Description = "Reads tickets and writes drafts of answers", Transport = ToolServerTransportEnum.Http, Url = "https://tools.example.com/helpdesk/mcp", EffectClass = ToolServerEffectClassEnum.Writes,
                Health = ToolServerHealthEnum.NotProbed, CreatedByUserId = story.People.OwnerId, CreatedUtc = story.Ago(9)
            }).ConfigureAwait(false);
        }

        private async Task FilesAsync(AuthContext person)
        {
            ArtifactService artifacts = new ArtifactService(_Db, _Settings, _Logging);
            Dictionary<string, string> files = new Dictionary<string, string>
            {
                ["partial-refunds.md"] = "# Partial refunds: what other shops do\n\nLooked at twelve shops. **Nine** let support give back a part of an order.\n\n| What | Shops |\n|---|---|\n| Any amount | 6 |\n| Whole items only | 3 |\n| Not at all | 3 |\n\nNobody asks the customer for a reason. Everybody writes one down.\n",
                ["second-rounds.csv"] = "Week,Changes,Second rounds,Most common doubt\n1,9,4,Rounding\n2,11,5,Empty values\n3,8,2,Rounding\n4,14,2,Phone layout\n5,13,1,Rounding\n6,15,2,Old data\n",
                ["shop-map.json"] = "{\n  \"storefront\": [\"checkout-api\", \"design-kit\"],\n  \"help-center\": [\"design-kit\"]\n}\n"
            };
            foreach (KeyValuePair<string, string> file in files)
                _Artifacts.Add((await artifacts.PutAsync(person, new ArtifactPutRequest { Name = file.Key, Text = file.Value, MediaType = ArtifactService.GuessMediaType(file.Key) }).ConfigureAwait(false)).Id);
        }

        // An agent of another company that works here as an employee. Its address does not exist, so it was last reached some time ago.
        private async Task PartnerAsync(DemoStory story)
        {
            Employee translator = new Employee
            {
                TenantId = Constants.DefaultTenantId, UserId = story.People.OwnerId, Name = "Translator", Title = "Translator of Lingua Nova", Description = "Translates the pages of the help center. Runs at another company.", RuntimeKind = EmployeeRuntimeKindEnum.Remote,
                ParentEmployeeId = story.IdOf(DemoStory.Executive), Duties = new List<DutyEnum> { DutyEnum.Converse }, Scope = ScopeEnum.TenantWide
            };
            EmployeeWriteResult made = await new EmployeeService(_Db, new OrganizationTreeService(_Db)).CreateAsync(story.People.Administrator(), translator, new EmployeeChangeNote { Reason = "Customers in three countries ask for pages in their language." }).ConfigureAwait(false);
            Employee stored = made.Employee ?? throw new InvalidOperationException("The remote employee was refused: " + JsonSerializer.Serialize(made));
            story.Employees[stored.Name] = stored;
            string card = JsonSerializer.Serialize(new
            {
                name = "Lingua Nova translator", description = "Translates product pages and keeps the tone.", version = "3.2.0", supportedInterfaces = new[] { new { url = "https://agents.example.com/lingua/a2a", protocolBinding = "JSONRPC", protocolVersion = "1.0" } }, capabilities = new { streaming = true, pushNotifications = false },
                defaultInputModes = new[] { "text/markdown" }, defaultOutputModes = new[] { "text/markdown" },
                skills = new[] { new { id = "translate", name = "Translate a page", description = "English, German, French and Spanish", tags = new[] { "translation" } } }
            });
            await _Db.RemoteAgents.CreateAsync(new RemoteAgent
            {
                EmployeeId = stored.Id, TenantId = Constants.DefaultTenantId, Protocol = RemoteProtocolEnum.A2A, Endpoint = "https://agents.example.com/lingua/a2a", State = RemoteAgentStateEnum.Available, CardJson = card, CardFetchedUtc = story.Ago(0, 3), CardRefreshUtc = story.Now.AddDays(30), AcceptedUtc = story.Ago(19)
            }).ConfigureAwait(false);
        }

        private async Task UsesAsync(DemoStory story)
        {
            string? mission = await story.Rows.ReadAsync("SELECT id FROM missions WHERE title = 'Refund a part of an order'", new Row()).ConfigureAwait(false);
            Secret secret = story.Secrets["payments-sandbox"];
            for (int i = 0; i < 7; i++)
            {
                DateTime at = story.Ago(2.5 + (3 * i));
                await story.Rows.AddAsync("secret_uses", new Row
                {
                    ["id"] = story.Id("sus_"), ["grant_id"] = _Grant, ["secret_id"] = secret.Id, ["secret_name"] = secret.Name, ["run_kind"] = "Mission", ["run_id"] = mission, ["mission_id"] = mission, ["vessel_id"] = story.Vessels["checkout-api"].Id,
                    ["delivery_mode"] = SecretDeliveryModeEnum.EnvironmentVariable, ["variable_name"] = "PAYMENTS_SANDBOX_KEY", ["created_utc"] = at, ["ended_utc"] = at.AddMinutes(38)
                }, story.By("Senior Engineer", DutyEnum.Build, null)).ConfigureAwait(false);
            }

            await story.Rows.ExecuteAsync("UPDATE secret_grants SET last_used_utc = @used, created_utc = @made WHERE id = @id", new Row { ["used"] = story.Ago(2.5), ["made"] = story.Ago(27), ["id"] = _Grant }).ConfigureAwait(false);
            await story.Rows.ExecuteAsync("UPDATE secrets SET created_utc = @made, value_set_utc = @made", new Row { ["made"] = story.Ago(38) }).ConfigureAwait(false);
        }

        private async Task ReleasesAsync(DemoStory story)
        {
            string vessel = story.Vessels["design-kit"].Id;
            await story.Rows.AddAsync("vessel_release_settings", new Row { ["vessel_id"] = vessel, ["tag_pattern"] = "v{version}", ["changelog_path"] = "CHANGELOG.md", ["guard_versions"] = false }).ConfigureAwait(false);
            await story.Rows.AddAsync("version_locations", new Row { ["vessel_id"] = vessel, ["ordinal"] = 0, ["path"] = "Larkspur.DesignKit.csproj", ["pattern"] = "<Version>([^<]+)</Version>", ["description"] = "The version of the package" }).ConfigureAwait(false);

            string[] versions = { "2.1.0", "2.1.1", "2.2.0", "2.3.0" };
            string[] notes = { "- Form errors have their own color.", "- The color of form errors is dark enough to read.", "- A dialog can be wide.", "- A button can show that it is busy." };
            string release = "";
            for (int i = 0; i < versions.Length; i++)
            {
                DateTime at = story.Ago(32 - (9 * i));
                release = story.Id("rel_");
                string intent = story.Id("pin_");
                await story.Rows.AddAsync("releases", new Row
                {
                    ["id"] = release, ["user_id"] = story.People.OwnerId, ["vessel_id"] = vessel, ["title"] = "Design kit " + versions[i], ["version"] = versions[i], ["tag_name"] = "v" + versions[i], ["summary"] = notes[i].Substring(2), ["notes"] = "## " + versions[i] + "\n\n" + notes[i] + "\n",
                    ["status"] = ReleaseStatusEnum.Shipped, ["created_utc"] = at, ["published_utc"] = at.AddMinutes(95)
                }).ConfigureAwait(false);
                await story.Rows.AddAsync("release_runs", new Row
                {
                    ["release_id"] = release, ["user_id"] = story.People.OwnerId, ["vessel_id"] = vessel, ["employee_id"] = story.IdOf("Release Engineer"), ["verifier_employee_id"] = story.IdOf("Quality Judge"), ["stage"] = ReleaseStageEnum.Finished, ["state"] = ReleaseRunStateEnum.Completed, ["dry_run"] = false,
                    ["previous_version"] = i == 0 ? "2.0.0" : versions[i - 1], ["proposed_version"] = versions[i], ["approved_version"] = versions[i], ["approved_by_user_id"] = story.People.OwnerId, ["proposal_reason"] = i == 1 ? "Only a correction." : "A new feature, and nothing that breaks who uses it.",
                    ["publish_registry_id"] = _Registry, ["publish_attempts"] = 1, ["publish_consent"] = false, ["confirm_attempts"] = 1, ["message"] = "Published.", ["created_utc"] = at, ["stage_entered_utc"] = at.AddMinutes(95), ["tag_pushed_utc"] = at.AddMinutes(94), ["completed_utc"] = at.AddMinutes(95)
                }).ConfigureAwait(false);
                await story.Rows.AddAsync("publish_intents", new Row
                {
                    ["id"] = intent, ["registry_id"] = _Registry, ["vessel_id"] = vessel, ["package"] = "Larkspur.DesignKit", ["version"] = versions[i], ["claim_key"] = intent, ["release_id"] = release, ["employee_id"] = story.IdOf("Release Engineer"), ["state"] = PublishIntentStateEnum.Confirmed,
                    ["already_published"] = false, ["push_started_utc"] = at.AddMinutes(80), ["pushed_utc"] = at.AddMinutes(81), ["confirmed_utc"] = at.AddMinutes(84), ["attempts"] = 1, ["created_utc"] = at.AddMinutes(78)
                }).ConfigureAwait(false);
                await story.Rows.AddAsync("release_packages", new Row
                {
                    ["release_id"] = release, ["ordinal"] = 0, ["registry_id"] = _Registry, ["package"] = "Larkspur.DesignKit", ["file_name"] = "Larkspur.DesignKit." + versions[i] + ".nupkg",
                    ["sha256"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(versions[i]))).ToLowerInvariant(), ["size_bytes"] = 6120 + (210 * i), ["publish_intent_id"] = intent, ["verified"] = true
                }).ConfigureAwait(false);
            }

            string propagation = story.Id("pgn_");
            string lineage = story.Id("lin_");
            await story.Rows.AddAsync("propagations", new Row
            {
                ["id"] = propagation, ["release_id"] = release, ["source_vessel_id"] = vessel, ["source_vessel_name"] = "design-kit", ["version"] = "2.3.0", ["state"] = PropagationStateEnum.Completed, ["cause_lineage_id"] = lineage, ["root_lineage_id"] = lineage, ["hop"] = 0, ["depth"] = 0, ["batch_width"] = 3,
                ["target_count"] = 2, ["left_for_person_count"] = 0, ["created_utc"] = story.Ago(4.9), ["completed_utc"] = story.Ago(4.7)
            }).ConfigureAwait(false);
            int position = 0;
            foreach (string name in new[] { "storefront", "help-center" })
                await story.Rows.AddAsync("propagation_targets", new Row
                {
                    ["propagation_id"] = propagation, ["vessel_id"] = story.Vessels[name].Id, ["vessel_name"] = name, ["position"] = position++, ["batch"] = 0, ["state"] = PropagationTargetStateEnum.Updated, ["uses"] = "Larkspur.DesignKit 2.2.0", ["created_utc"] = story.Ago(4.9), ["completed_utc"] = story.Ago(4.7)
                }).ConfigureAwait(false);

            string[] posts = { "Thank you for the report. Escape closes the menu again from today on.\n\nWritten by an AI agent.", "The message of a refused voucher says now why it was refused.\n\nWritten by an AI agent." };
            for (int i = 0; i < posts.Length; i++)
                await story.Rows.AddAsync("outward_posts", new Row
                {
                    ["id"] = story.Id("owp_"), ["kind"] = OutwardPostKindEnum.IssueComment, ["channel"] = "github:example/storefront/issues", ["target"] = "#" + (i + 1), ["vessel_id"] = story.Vessels["storefront"].Id, ["post_text"] = posts[i], ["text_hash"] = "history-" + i, ["redacted"] = false,
                    ["state"] = OutwardPostStateEnum.Posted, ["url"] = "https://github.com/example/storefront/issues/" + (i + 1), ["after_untrusted"] = true, ["created_utc"] = story.Ago(22 - (5 * i)), ["completed_utc"] = story.Ago(22 - (5 * i))
                }, story.By(DemoStory.Executive, DutyEnum.Manage, null)).ConfigureAwait(false);
        }

        private async Task PeersAsync(DemoStory story)
        {
            string peer = story.Id("apr_");
            await story.Rows.AddAsync("a2a_peers", new Row
            {
                ["id"] = peer, ["name"] = "Northlight Logistics", ["description"] = "Their agents ask when a parcel leaves our warehouse.", ["state"] = A2APeerStateEnum.Active, ["secret_id"] = story.Secrets["northlight-peer"].Id, ["credential_preview"] = story.Secrets["northlight-peer"].ValuePreview, ["tasks_per_hour"] = 20, ["tasks_at_once"] = 2, ["tasks_per_day"] = 100,
                ["created_by_user_id"] = story.People.OwnerId, ["last_seen_utc"] = story.Ago(0, 8), ["created_utc"] = story.Ago(33)
            }).ConfigureAwait(false);
            await story.Rows.AddAsync("a2a_peer_scopes", new Row { ["id"] = story.Id("aps_"), ["peer_id"] = peer, ["kind"] = "Employee", ["value"] = story.IdOf("Product Lead") }).ConfigureAwait(false);
            // The service that adds a remote employee asks for its card first, and this one does not exist.
            await story.Rows.ExecuteAsync("UPDATE employees SET runtime_kind = 'Remote' WHERE id = @id", new Row { ["id"] = story.IdOf("Translator") }).ConfigureAwait(false);
            await story.Rows.ExecuteAsync("UPDATE employees SET exposure = 'Tenant' WHERE id = @id", new Row { ["id"] = story.IdOf("Product Lead") }).ConfigureAwait(false);

            string[] questions = { "When does a parcel leave after the order?", "Do you send on Saturdays?", "Which size may a parcel have?", "Will the address format change this year?" };
            string[] answers = { "Within two working days.", "No. Orders of Friday afternoon leave on Monday.", "Up to 60 x 40 x 40 cm.", "Nothing is planned. You will hear from us first." };
            for (int i = 0; i < questions.Length; i++)
                await story.Rows.AddAsync("agent_tasks", new Row
                {
                    ["id"] = story.Id("tsk_"), ["kind"] = AgentTaskKindEnum.Question, ["state"] = AgentTaskStateEnum.Completed, ["caller_kind"] = AgentTaskCallerKindEnum.Peer, ["caller_peer_id"] = peer, ["title"] = questions[i], ["instructions"] = questions[i], ["result_text"] = answers[i], ["hop"] = 0, ["depth"] = 0,
                    ["created_utc"] = story.Ago(29 - (8 * i), 8), ["completed_utc"] = story.Ago(29 - (8 * i), 8, -3)
                }, story.By("Product Lead", DutyEnum.Converse, null, WorkTriggerKindEnum.RemoteTask)).ConfigureAwait(false);
            string[] pages = { "Translate the page about returns to German", "Translate the page about gift cards to French" };
            for (int i = 0; i < pages.Length; i++)
                await story.Rows.AddAsync("agent_tasks", new Row
                {
                    ["id"] = story.Id("tsk_"), ["kind"] = AgentTaskKindEnum.Question, ["state"] = AgentTaskStateEnum.Completed, ["caller_kind"] = AgentTaskCallerKindEnum.Employee, ["caller_employee_id"] = story.IdOf("Technical Writer"), ["title"] = pages[i], ["instructions"] = pages[i] + ". Keep the tone.",
                    ["result_text"] = "Translated, 340 words.", ["remote_task_id"] = "lingua-" + (4411 + i), ["hop"] = 1, ["depth"] = 1, ["created_utc"] = story.Ago(17 - (6 * i)), ["completed_utc"] = story.Ago(17 - (6 * i), 0, -14)
                }, story.By("Translator", DutyEnum.Converse, null, WorkTriggerKindEnum.Employee)).ConfigureAwait(false);
        }
    }
}
