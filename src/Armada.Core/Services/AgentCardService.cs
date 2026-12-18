namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Agent Cards (AG-3.10). A card is generated from the employee as it is now: its name, its description, the number of
    /// its active revision, a skill per duty and per skill it has, and the overrides a person or its manager wrote. Because
    /// it is generated when it is read, it changes with every revision and with the name or the title, and every employee
    /// has one from the day it is created. Thread safe.
    /// </summary>
    public sealed class AgentCardService : IAgentCardWithdrawal
    {
        #region Public-Members

        /// <summary>
        /// The largest card the lint passes, in bytes of JSON.
        /// </summary>
        public const int MaxCardBytes = 32768;

        /// <summary>
        /// Version of A2A the card speaks.
        /// </summary>
        public const string ProtocolVersion = "1.0";

        /// <summary>
        /// Media types a card names when no override does.
        /// </summary>
        public static readonly IReadOnlyList<string> DefaultModes = new List<string> { "text/plain", "application/json" }.AsReadOnly();

        /// <summary>
        /// The address the card's interfaces start from, without a trailing slash. Phase 4 sets it from a2a.publicBaseUrl.
        /// </summary>
        public string BaseUrl
        {
            get => _BaseUrl;
            set => _BaseUrl = String.IsNullOrWhiteSpace(value) ? throw new ArgumentNullException(nameof(BaseUrl)) : value.Trim().TrimEnd('/');
        }

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static readonly Regex _SkillKey = new Regex("^[a-z0-9](?:[a-z0-9_-]{0,63})$", RegexOptions.CultureInvariant);
        private static readonly Regex _MediaType = new Regex("^[a-z0-9][a-z0-9!#$&^_.+-]*/[a-z0-9*][a-z0-9!#$&^_.+*-]*$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private readonly DatabaseDriver _Database;
        private readonly EmployeeSkillService _Skills;
        private string _BaseUrl;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings, for the Admiral's address; null uses http://localhost:7890.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public AgentCardService(DatabaseDriver database, ArmadaSettings? settings = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Skills = new EmployeeSkillService(database);
            _BaseUrl = settings == null ? "http://localhost:7890" : "http://" + ArmadaMcpConfigBuilder.ClientHostFor(settings.Rest?.Hostname) + ":" + settings.AdmiralPort;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The card of an employee the caller may see. A person and a run of the same tenant read any card they may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee ID, or its handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card with its overrides and lint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such employee, or it is retired.</exception>
        public async Task<AgentCardDetail> ReadAsync(AuthContext caller, string employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Employee employee = await RequireVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee.Status == EmployeeStatusEnum.Retired) throw new KeyNotFoundException(employee.Name + " is retired, and its Agent Card is withdrawn. Restore the employee to bring the card back.");
            return await GenerateAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Withdraw the card of a retired employee. A card is generated from the employee as it is, so a retired employee's
        /// card is no longer served (<see cref="ReadAsync"/> answers not found); what was written over it stays, so that a
        /// restore brings the same card back.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId or employeeId is null.</exception>
        public Task WithdrawAsync(string tenantId, string employeeId, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(employeeId);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Replace what is written over an employee's card. A person who may edit the employee does it, and so does its
        /// manager or any employee above it; nobody writes over their own card, and a mission's run writes none.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee ID, or its handle.</param>
        /// <param name="overrides">The new overrides; the empty set restores the generated card.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card after the change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or overrides is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such employee.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change the card.</exception>
        /// <exception cref="ArgumentException">Thrown when an override is not valid.</exception>
        public async Task<AgentCardDetail> UpdateAsync(AuthContext caller, string employeeId, AgentCardOverrides overrides, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(overrides);
            CollectionBounds.Validate(overrides);
            Employee employee = await RequireVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot change an Agent Card.");
            if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired.");
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                if (!await OrganizationLines.IsBelowAsync(_Database, employee.TenantId!, employee.Id, caller.EmployeeId, token).ConfigureAwait(false))
                    throw new UnauthorizedAccessException("You change the Agent Cards of employees below you only. " + employee.Name + " is not one.");
            }
            else if (!ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId))
            {
                throw new UnauthorizedAccessException("You may only change the cards of your own employees; a tenant-wide employee requires a tenant admin.");
            }

            AgentCardOverrides clean = Normalize(overrides);
            await _Database.AgentCardOverrides.WriteAsync(employee.TenantId!, employee.Id, clean, caller.UserId, caller.EmployeeId, token).ConfigureAwait(false);
            return await GenerateAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Generate the card of an employee as it is now.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card with its overrides and lint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public Task<AgentCardDetail> GenerateAsync(Employee employee, CancellationToken token = default)
        {
            return GenerateAsync(employee, false, token);
        }

        /// <summary>
        /// Generate the card of an employee as it is now, optionally with the skills its overrides hide: the extended card
        /// an authenticated caller of the employee's own tenant reads over A2A (AG-4.5).
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="includeHidden">True to keep the skills the overrides hide.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card with its overrides and lint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<AgentCardDetail> GenerateAsync(Employee employee, bool includeHidden, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            AgentCardOverrides overrides = await _Database.AgentCardOverrides.ReadAsync(employee.Id, token).ConfigureAwait(false);
            EmployeeRevision? revision = String.IsNullOrEmpty(employee.CurrentRevisionId) ? null : await _Database.EmployeeRevisions.ReadAsync(tenantId, employee.CurrentRevisionId, token).ConfigureAwait(false);
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false);
            List<Skill> skills = await _Skills.EffectiveAsync(employee, token).ConfigureAwait(false);
            string handle = employee.Handle ?? EmployeeHandles.FromName(employee.Name);

            bool generatedDescription = String.IsNullOrWhiteSpace(overrides.Description) && String.IsNullOrWhiteSpace(employee.Description);
            string address = _BaseUrl + "/a2a/" + Uri.EscapeDataString(tenantId) + "/" + handle;
            AgentCard card = new AgentCard
            {
                Name = employee.Name,
                Description = !String.IsNullOrWhiteSpace(overrides.Description) ? overrides.Description.Trim()
                    : !String.IsNullOrWhiteSpace(employee.Description) ? employee.Description.Trim()
                    : GeneratedDescription(employee),
                Version = (revision?.Number ?? 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                DocumentationUrl = overrides.DocumentationUrl,
                IconUrl = overrides.IconUrl,
                Provider = new AgentCardProvider
                {
                    Organization = overrides.ProviderOrganization ?? (String.IsNullOrWhiteSpace(tenant?.Name) ? "Armada" : tenant!.Name),
                    Url = overrides.ProviderUrl ?? _BaseUrl
                },
                DefaultInputModes = overrides.DefaultInputModes ?? DefaultModes.ToList(),
                DefaultOutputModes = overrides.DefaultOutputModes ?? DefaultModes.ToList()
            };
            card.SupportedInterfaces.Add(new AgentCardInterface { Url = address, ProtocolBinding = "JSONRPC", ProtocolVersion = ProtocolVersion });
            card.SupportedInterfaces.Add(new AgentCardInterface { Url = address, ProtocolBinding = "HTTP+JSON", ProtocolVersion = ProtocolVersion });

            List<AgentCardSkill> generated = new List<AgentCardSkill>();
            foreach (DutyEnum duty in employee.Duties.Distinct())
            {
                string? example = AgentCardDutyText.Example(duty);
                generated.Add(new AgentCardSkill
                {
                    Id = "duty-" + duty.ToString().ToLowerInvariant(),
                    Name = AgentCardDutyText.Name(duty),
                    Description = AgentCardDutyText.Description(duty),
                    Tags = new List<string> { "duty", duty.ToString().ToLowerInvariant() },
                    Examples = example == null ? null : new List<string> { example }
                });
            }

            foreach (Skill skill in skills)
            {
                List<string> tags = new List<string> { "skill" };
                if (!String.IsNullOrWhiteSpace(skill.Category)) tags.Add(skill.Category.Trim().ToLowerInvariant());
                generated.Add(new AgentCardSkill
                {
                    Id = "skill-" + skill.Id,
                    Name = skill.Name,
                    Description = !String.IsNullOrWhiteSpace(skill.Description) ? skill.Description.Trim() : FirstLine(skill.Content) ?? skill.Name,
                    Tags = tags
                });
            }

            card.Skills = ApplySkillOverrides(generated, overrides.Skills, includeHidden);
            AgentCardDetail detail = new AgentCardDetail
            {
                EmployeeId = employee.Id,
                Handle = handle,
                Exposure = employee.Exposure,
                RevisionNumber = revision?.Number,
                Card = card,
                Overrides = overrides
            };
            detail.Lint = Lint(card, generatedDescription);
            return detail;
        }

        /// <summary>
        /// Check a card: a missing description, a skill with no example, no skill at all, and a card over the size limit.
        /// </summary>
        /// <param name="card">Card.</param>
        /// <param name="generatedDescription">Whether the description was made up because nobody wrote one.</param>
        /// <returns>What was found.</returns>
        /// <exception cref="ArgumentNullException">Thrown when card is null.</exception>
        public static AgentCardLint Lint(AgentCard card, bool generatedDescription)
        {
            ArgumentNullException.ThrowIfNull(card);
            AgentCardLint lint = new AgentCardLint { LimitBytes = MaxCardBytes, SizeBytes = SizeOf(card) };
            if (generatedDescription || String.IsNullOrWhiteSpace(card.Description))
                lint.Findings.Add(new AgentCardLintFinding { Code = AgentCardLintCodeEnum.MissingDescription, Field = "description", Message = "Nobody wrote what this employee does, so the card says it in a generated sentence. Give the employee a description, or override the card's." });
            if (card.Skills.Count == 0)
                lint.Findings.Add(new AgentCardLintFinding { Code = AgentCardLintCodeEnum.NoSkills, Field = "skills", Message = "The card lists no skill. Give the employee a duty or a skill, or add one in the overrides." });
            foreach (AgentCardSkill skill in card.Skills.Where(s => s.Examples == null || s.Examples.Count == 0))
                lint.Findings.Add(new AgentCardLintFinding { Code = AgentCardLintCodeEnum.SkillWithoutExample, Field = skill.Id, Message = "The skill " + skill.Name + " has no example. Add one in the overrides, as a caller would ask for it." });
            if (lint.SizeBytes > MaxCardBytes)
                lint.Findings.Add(new AgentCardLintFinding { Code = AgentCardLintCodeEnum.OverSizeLimit, Message = "The card is " + lint.SizeBytes + " bytes, over the limit of " + MaxCardBytes + ". Shorten the descriptions or hide skills." });
            lint.Passed = lint.Findings.Count == 0;
            return lint;
        }

        /// <summary>
        /// The card's JSON as an A2A client reads it: camel-case names, unset fields left out.
        /// </summary>
        /// <param name="card">Card.</param>
        /// <returns>JSON.</returns>
        /// <exception cref="ArgumentNullException">Thrown when card is null.</exception>
        public static string ToJson(AgentCard card)
        {
            ArgumentNullException.ThrowIfNull(card);
            return JsonSerializer.Serialize(card, _Json);
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> RequireVisibleAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            string wanted = (employeeId ?? "").Trim();
            Employee? employee = wanted.Length == 0 ? null : await _Database.Employees.ReadAsync(wanted, token).ConfigureAwait(false);
            if (employee == null && EmployeeHandles.IsValid(wanted))
            {
                string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
                employee = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false))
                    .FirstOrDefault(e => String.Equals(e.Handle, wanted, StringComparison.Ordinal));
            }

            if (employee == null || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new KeyNotFoundException("Employee not found: " + employeeId + ". Search the directory to find one.");
            return employee;
        }

        private static string GeneratedDescription(Employee employee)
        {
            List<string> duties = employee.Duties.Distinct().Select(d => AgentCardDutyText.Name(d).ToLowerInvariant()).ToList();
            string what = duties.Count == 0 ? "general work" : String.Join(", ", duties);
            return (String.IsNullOrWhiteSpace(employee.Title) ? employee.Name : employee.Name + ", " + employee.Title.Trim()) + ". An Armada employee for " + what + ".";
        }

        private static string? FirstLine(string? content)
        {
            if (String.IsNullOrWhiteSpace(content)) return null;
            string line = content.Split('\n').Select(l => l.Trim().TrimStart('#').Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
            return line.Length == 0 ? null : line.Length > 200 ? line.Substring(0, 200) : line;
        }

        private static List<AgentCardSkill> ApplySkillOverrides(List<AgentCardSkill> generated, List<AgentCardSkillOverride> overrides, bool includeHidden)
        {
            Dictionary<string, AgentCardSkillOverride> byId = new Dictionary<string, AgentCardSkillOverride>(StringComparer.Ordinal);
            foreach (AgentCardSkillOverride skill in overrides) byId[skill.Id] = skill;
            List<AgentCardSkill> result = new List<AgentCardSkill>();
            foreach (AgentCardSkill skill in generated)
            {
                if (!byId.TryGetValue(skill.Id, out AgentCardSkillOverride? change))
                {
                    result.Add(skill);
                    continue;
                }

                if (change.Hidden && !includeHidden) continue;
                if (!String.IsNullOrWhiteSpace(change.Name)) skill.Name = change.Name.Trim();
                if (!String.IsNullOrWhiteSpace(change.Description)) skill.Description = change.Description.Trim();
                if (change.Tags != null) skill.Tags = change.Tags.ToList();
                if (change.Examples != null) skill.Examples = change.Examples.Count == 0 ? null : change.Examples.ToList();
                result.Add(skill);
            }

            HashSet<string> known = new HashSet<string>(generated.Select(s => s.Id), StringComparer.Ordinal);
            foreach (AgentCardSkillOverride added in overrides.Where(o => !known.Contains(o.Id) && (includeHidden || !o.Hidden) && !String.IsNullOrWhiteSpace(o.Name) && !String.IsNullOrWhiteSpace(o.Description)))
            {
                result.Add(new AgentCardSkill
                {
                    Id = added.Id,
                    Name = added.Name!.Trim(),
                    Description = added.Description!.Trim(),
                    Tags = added.Tags?.ToList() ?? new List<string>(),
                    Examples = added.Examples == null || added.Examples.Count == 0 ? null : added.Examples.ToList()
                });
            }

            return result;
        }

        private static AgentCardOverrides Normalize(AgentCardOverrides overrides)
        {
            AgentCardOverrides clean = new AgentCardOverrides
            {
                Description = Text(overrides.Description, 2000, "Description"),
                DocumentationUrl = Url(overrides.DocumentationUrl, "DocumentationUrl"),
                IconUrl = Url(overrides.IconUrl, "IconUrl"),
                ProviderOrganization = Text(overrides.ProviderOrganization, 200, "ProviderOrganization"),
                ProviderUrl = Url(overrides.ProviderUrl, "ProviderUrl"),
                DefaultInputModes = Modes(overrides.DefaultInputModes, "DefaultInputModes"),
                DefaultOutputModes = Modes(overrides.DefaultOutputModes, "DefaultOutputModes")
            };

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (AgentCardSkillOverride skill in overrides.Skills ?? new List<AgentCardSkillOverride>())
            {
                string id = (skill.Id ?? "").Trim();
                if (!_SkillKey.IsMatch(id) && !id.StartsWith("skill-" + Constants.SkillIdPrefix, StringComparison.Ordinal))
                    throw new ArgumentException("A skill override's Id is the Id of a generated skill (duty-build, skill-skl_...) or a key of lowercase letters, digits, hyphens and underscores: " + id);
                if (!seen.Add(id)) throw new ArgumentException("The skill " + id + " is overridden twice.");
                clean.Skills.Add(new AgentCardSkillOverride
                {
                    Id = id,
                    Name = Text(skill.Name, 200, "Skills.Name"),
                    Description = Text(skill.Description, 2000, "Skills.Description"),
                    Tags = skill.Tags?.Select(t => (t ?? "").Trim()).Where(t => t.Length > 0).Select(t => Text(t, 64, "Skills.Tags")!).Distinct(StringComparer.Ordinal).ToList(),
                    Examples = skill.Examples?.Select(e => (e ?? "").Trim()).Where(e => e.Length > 0).Select(e => Text(e, 500, "Skills.Examples")!).ToList(),
                    Hidden = skill.Hidden
                });
            }

            return clean;
        }

        private static string? Text(string? value, int max, string field)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string text = value.Trim();
            if (text.Length > max) throw new ArgumentException(field + " is longer than " + max + " characters.");
            return text;
        }

        private static string? Url(string? value, string field)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string text = value.Trim();
            if (text.Length > 2000 || !Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException(field + " must be an absolute http or https URL.");
            return text;
        }

        private static List<string>? Modes(List<string>? values, string field)
        {
            if (values == null) return null;
            List<string> modes = values.Select(v => (v ?? "").Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            foreach (string mode in modes)
            {
                if (mode.Length > 100 || !_MediaType.IsMatch(mode)) throw new ArgumentException(field + " holds media types such as text/plain: " + mode);
            }

            if (modes.Count == 0) throw new ArgumentException(field + " needs at least one media type, or null for the default.");
            return modes;
        }

        private static int SizeOf(AgentCard card)
        {
            return Encoding.UTF8.GetByteCount(ToJson(card));
        }

        #endregion
    }
}
