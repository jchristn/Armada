namespace Armada.Core.Services.Hiring
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Employee templates: the built-in ones, which come from the built-in employees and are not stored, and a tenant's own,
    /// added from the library, imported from a role file or written. Anyone signed in to the tenant reads them; a tenant admin
    /// adds, changes and removes them. Thread safe.
    /// </summary>
    public sealed class EmployeeTemplateService
    {
        #region Public-Members

        /// <summary>
        /// Most templates a tenant may store.
        /// </summary>
        public const int MaxTemplates = 500;

        /// <summary>
        /// Prefix of the id of a built-in template; the duty follows in lower case.
        /// </summary>
        public const string BuiltInIdPrefix = "etp_builtin_";

        /// <summary>
        /// Longest instructions a template holds.
        /// </summary>
        public const int MaxInstructionsLength = 100000;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public EmployeeTemplateService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The built-in templates, one for each built-in employee.
        /// </summary>
        /// <returns>New copies.</returns>
        public static List<EmployeeTemplate> BuiltIn()
        {
            return EmployeeSeedService.Staff.Select(member => new EmployeeTemplate
            {
                Id = BuiltInIdPrefix + member.Duty.ToString().ToLowerInvariant(),
                // The name requests and manifests give stays that of 1.x: "software-engineer" is a role of the library.
                Name = BuiltInTemplateName(member),
                Title = member.Name,
                Description = member.Description,
                Duties = new List<DutyEnum> { member.Duty },
                PromptTemplateName = member.PromptTemplateName,
                Source = EmployeeTemplateSourceEnum.BuiltIn,
                CreatedUtc = DateTime.MinValue,
                LastUpdateUtc = DateTime.MinValue
            }).ToList();
        }

        /// <summary>
        /// One page of the caller's templates: the built-in ones first, then the tenant's own, oldest first unless the query
        /// asks for the newest first.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<EmployeeTemplate>> EnumerateAsync(AuthContext caller, EmployeeTemplateEnumerateRequest query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(TenantOf(caller), query.Source, query.Duty);
            List<EmployeeTemplate> all = await ReadAllAsync(TenantOf(caller), query.Source, token).ConfigureAwait(false);
            if (query.Duty.HasValue) all = all.Where(t => t.Duties.Contains(query.Duty.Value)).ToList();
            if (query.CreatedAfter.HasValue) all = all.Where(t => t.CreatedUtc >= query.CreatedAfter.Value).ToList();
            if (query.CreatedBefore.HasValue) all = all.Where(t => t.CreatedUtc <= query.CreatedBefore.Value).ToList();
            if (query.Order == EnumerationOrderEnum.CreatedDescending) all = all.Where(t => t.Source == EmployeeTemplateSourceEnum.BuiltIn).Concat(all.Where(t => t.Source != EmployeeTemplateSourceEnum.BuiltIn).Reverse()).ToList();
            return EnumerationResult<EmployeeTemplate>.Create(query, all.Skip(query.Offset).Take(query.Limit).ToList(), all.Count);
        }

        /// <summary>
        /// Read a template of the caller's tenant, built-in ones included.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id (etp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<EmployeeTemplate?> ReadAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return FindAsync(_Database, TenantOf(caller), idOrName, token);
        }

        /// <summary>
        /// Find a template of a tenant, built-in ones included.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="idOrName">Id (etp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or tenantId is null.</exception>
        public static async Task<EmployeeTemplate?> FindAsync(DatabaseDriver database, string tenantId, string? idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            List<EmployeeTemplate> shipped = BuiltIn();
            EmployeeTemplate? builtIn = shipped.FirstOrDefault(t => String.Equals(t.Id, key, StringComparison.OrdinalIgnoreCase));
            if (builtIn != null) return builtIn;
            builtIn = shipped.FirstOrDefault(t => String.Equals(t.Name, key, StringComparison.OrdinalIgnoreCase));
            // A template the tenant had before a built-in one took its name keeps it.
            if (builtIn != null) return await database.EmployeeTemplates.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false) ?? builtIn;
            return key.StartsWith(Constants.EmployeeTemplateIdPrefix, StringComparison.Ordinal)
                ? await database.EmployeeTemplates.ReadAsync(tenantId, key, token).ConfigureAwait(false) ?? await database.EmployeeTemplates.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false)
                : await database.EmployeeTemplates.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store a template a person wrote.
        /// </summary>
        /// <param name="caller">A tenant admin.</param>
        /// <param name="request">The template. Name, Title and Duties are required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored template.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the template cannot be used, with what to change.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a tenant admin.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        public async Task<EmployeeTemplate> CreateAsync(AuthContext caller, EmployeeTemplateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireAdmin(caller);
            CollectionBounds.Validate(request);
            EmployeeTemplate template = new EmployeeTemplate { Source = EmployeeTemplateSourceEnum.Custom };
            Apply(template, request);
            if (template.Name.Length == 0) throw new ArgumentException("Name is required: letters, digits and dashes, for example security-reviewer.");
            if (template.Title.Length == 0) throw new ArgumentException("Title is required.");
            if (template.Duties.Count == 0) throw new ArgumentException("Duties needs at least one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".");
            return await StoreAsync(caller, template, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Change a template of the tenant. A built-in one cannot change. Employees hired from it keep what they were given.
        /// </summary>
        /// <param name="caller">A tenant admin.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="request">The fields to change; null ones stay.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the change cannot be used, or the template is built in.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a tenant admin.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the new name is taken in the tenant.</exception>
        public async Task<EmployeeTemplate?> UpdateAsync(AuthContext caller, string idOrName, EmployeeTemplateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireAdmin(caller);
            CollectionBounds.Validate(request);
            EmployeeTemplate? template = await ReadAsync(caller, idOrName, token).ConfigureAwait(false);
            if (template == null) return null;
            if (template.Source == EmployeeTemplateSourceEnum.BuiltIn) throw new ArgumentException("A built-in template cannot change. Create a template of your own from it.");
            if (request.Duties != null && request.Duties.Count == 0) throw new ArgumentException("Duties needs at least one duty.");
            if (request.Title != null && request.Title.Trim().Length == 0) throw new ArgumentException("Title cannot be empty.");
            Apply(template, request);
            if (template.Name.Length == 0) throw new ArgumentException("Name needs letters or digits.");
            template.LastUpdateUtc = DateTime.UtcNow;
            await _Database.EmployeeTemplates.UpdateAsync(template, token).ConfigureAwait(false);
            return template;
        }

        /// <summary>
        /// Remove a template of the tenant. A built-in one cannot be removed. Employees hired from it keep what they were given.
        /// </summary>
        /// <param name="caller">A tenant admin.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removed template, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the template is built in.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a tenant admin.</exception>
        public async Task<EmployeeTemplate?> DeleteAsync(AuthContext caller, string idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            RequireAdmin(caller);
            EmployeeTemplate? template = await ReadAsync(caller, idOrName, token).ConfigureAwait(false);
            if (template == null) return null;
            if (template.Source == EmployeeTemplateSourceEnum.BuiltIn) throw new ArgumentException("A built-in template cannot be removed.");
            await _Database.EmployeeTemplates.DeleteAsync(template.TenantId!, template.Id, token).ConfigureAwait(false);
            return template;
        }

        /// <summary>
        /// Add a template from a role file, or from the library by name.
        /// </summary>
        /// <param name="caller">A tenant admin.</param>
        /// <param name="request">The file or the library name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored template.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the file cannot be read, with the line, or the library has no such entry.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a tenant admin.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        public async Task<EmployeeTemplate> ImportAsync(AuthContext caller, EmployeeTemplateImportRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireAdmin(caller);
            EmployeeTemplate template;
            if (!String.IsNullOrWhiteSpace(request.Markdown))
            {
                template = EmployeeTemplateMarkdown.Parse(request.Markdown);
                template.Source = EmployeeTemplateSourceEnum.Imported;
            }
            else if (!String.IsNullOrWhiteSpace(request.LibraryName))
            {
                EmployeeTemplateLibraryEntry entry = EmployeeTemplateLibrary.Find(request.LibraryName)
                    ?? throw new ArgumentException("The library has no role '" + request.LibraryName.Trim() + "'. List the library to see the names.");
                template = EmployeeTemplateMarkdown.Parse(entry.Markdown);
                template.Source = EmployeeTemplateSourceEnum.Library;
                template.LibraryName = entry.Name;
            }
            else
            {
                throw new ArgumentException("Send Markdown, the text of a role file, or LibraryName, the name of a library role.");
            }

            if (!String.IsNullOrWhiteSpace(request.Name)) template.Name = EmployeeTemplateMarkdown.NameOf(request.Name);
            if (template.Name.Length == 0) throw new ArgumentException("Name needs letters or digits.");
            return await StoreAsync(caller, template, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of the library, in the order a whole company is hired in, each entry marked when the tenant has added it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<EmployeeTemplateLibraryEntry>> EnumerateLibraryAsync(AuthContext caller, PagedQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(TenantOf(caller));
            HashSet<string> added = await _Database.EmployeeTemplates.ReadLibraryNamesAsync(TenantOf(caller), token).ConfigureAwait(false);
            List<EmployeeTemplateLibraryEntry> entries = EmployeeTemplateLibrary.Entries.ToList();
            foreach (EmployeeTemplateLibraryEntry entry in entries) entry.Added = added.Contains(entry.Name);
            return EnumerationResult<EmployeeTemplateLibraryEntry>.Create(query, entries.Skip(query.Offset).Take(query.Limit).ToList(), entries.Count);
        }

        /// <summary>
        /// One library entry with its whole file.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="name">Library name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The entry, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<EmployeeTemplateLibraryEntry?> ReadLibraryAsync(AuthContext caller, string? name, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            EmployeeTemplateLibraryEntry? entry = EmployeeTemplateLibrary.Find(name);
            if (entry == null) return null;
            entry.Added = (await _Database.EmployeeTemplates.ReadLibraryNamesAsync(TenantOf(caller), token).ConfigureAwait(false)).Contains(entry.Name);
            return entry;
        }

        #endregion

        #region Private-Methods

        // An employee that had no name in 1.x can share its name with a role of the library, which keeps it.
        private static string BuiltInTemplateName(BuiltInEmployee member)
        {
            string? previous = DutyCatalog.For(member.Duty).PreviousBuiltInEmployeeName;
            string name = EmployeeTemplateMarkdown.NameOf(previous ?? member.Name);
            return previous == null && EmployeeTemplateLibrary.Find(name) != null ? name + "-built-in" : name;
        }

        private async Task<List<EmployeeTemplate>> ReadAllAsync(string tenantId, EmployeeTemplateSourceEnum? source, CancellationToken token)
        {
            List<EmployeeTemplate> all = source == null || source == EmployeeTemplateSourceEnum.BuiltIn ? BuiltIn() : new List<EmployeeTemplate>();
            if (source == EmployeeTemplateSourceEnum.BuiltIn) return all;
            all.AddRange(await _Database.EmployeeTemplates.EnumerateAsync(tenantId, 0, MaxTemplates, source, false, token).ConfigureAwait(false));
            return all;
        }

        private async Task<EmployeeTemplate> StoreAsync(AuthContext caller, EmployeeTemplate template, CancellationToken token)
        {
            string tenantId = TenantOf(caller);
            if (BuiltIn().Any(t => String.Equals(t.Name, template.Name, StringComparison.OrdinalIgnoreCase)))
                throw new DuplicateEntityException("EmployeeTemplate", "Name", template.Name, "A built-in template is named " + template.Name + ". Choose another name.");
            if (await _Database.EmployeeTemplates.CountAsync(tenantId, null, token).ConfigureAwait(false) >= MaxTemplates)
                throw new ArgumentException("The tenant has " + MaxTemplates + " templates, the most it may have. Remove one first.");
            if (template.Instructions != null && template.Instructions.Length > MaxInstructionsLength)
                throw new ArgumentException("Instructions are longer than " + MaxInstructionsLength + " characters.");
            template.TenantId = tenantId;
            template.CreatedByUserId = caller.UserId;
            template.CreatedUtc = DateTime.UtcNow;
            template.LastUpdateUtc = template.CreatedUtc;
            return await _Database.EmployeeTemplates.CreateAsync(template, token).ConfigureAwait(false);
        }

        private static void Apply(EmployeeTemplate template, EmployeeTemplateRequest request)
        {
            if (request.Name != null) template.Name = EmployeeTemplateMarkdown.NameOf(request.Name);
            if (request.Title != null) template.Title = request.Title.Trim();
            if (request.Description != null) template.Description = Blank(request.Description);
            if (request.Category != null) template.Category = Blank(request.Category);
            if (request.Duties != null)
            {
                if (request.Duties.Any(d => !Enum.IsDefined(d))) throw new ArgumentException("Duties holds an unknown duty.");
                template.Duties = request.Duties.Distinct().ToList();
            }

            if (request.Instructions != null)
            {
                if (request.Instructions.Length > MaxInstructionsLength) throw new ArgumentException("Instructions are longer than " + MaxInstructionsLength + " characters.");
                template.Instructions = Blank(request.Instructions);
            }

            if (request.PromptTemplateName != null) template.PromptTemplateName = Blank(request.PromptTemplateName);
            if (request.SuggestedSkills != null) template.SuggestedSkills = request.SuggestedSkills.Where(s => !String.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (request.SuggestedEnvelope != null) template.SuggestedEnvelope = Blank(request.SuggestedEnvelope);
            if (request.SuggestedRouting != null) template.SuggestedRouting = request.SuggestedRouting;
            if (request.ReportsTo != null) template.ReportsTo = Blank(EmployeeTemplateMarkdown.NameOf(request.ReportsTo));
        }

        private static string? Blank(string value)
        {
            string trimmed = value.Trim();
            return trimmed.Length == 0 ? null : trimmed;
        }

        private static void RequireAdmin(AuthContext caller)
        {
            if (!caller.IsAdmin && !caller.IsTenantAdmin) throw new UnauthorizedAccessException("Only a tenant admin adds, changes or removes employee templates.");
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
