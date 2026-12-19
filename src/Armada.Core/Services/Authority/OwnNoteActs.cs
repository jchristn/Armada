namespace Armada.Core.Services.Authority
{
    using System;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Tells the writing of an employee's own note, which needs nobody's approval, from the writing of a memory of the tenant.
    /// A note that a person wrote for the employee is the person's word, so changing it is asked for. The note service keeps a run
    /// to its own notes and to a shared conversation.
    /// </summary>
    internal static class OwnNoteActs
    {
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Whether an act writes a note of the employee that asks.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="actor">Who asks.</param>
        /// <param name="act">The act.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for its own note.</returns>
        internal static async Task<bool> IsAsync(DatabaseDriver database, AuthorityActor actor, AuthorityAct act, CancellationToken token)
        {
            if (actor.Employee == null || act.Surface != PersonOnlySurfaceEnum.Tool || String.IsNullOrEmpty(act.Json)) return false;
            bool creates = act.Name == "create_memory";
            if (!creates && act.Name != "update_memory" && act.Name != "delete_memory") return false;
            OwnNoteArgs args;
            try { args = JsonSerializer.Deserialize<OwnNoteArgs>(act.Json, _Json) ?? new OwnNoteArgs(); }
            catch (JsonException) { return false; }
            if (creates)
            {
                if (!Enum.TryParse(args.MemoryScope, true, out MemoryScopeEnum scope) || !Enum.IsDefined(scope) || scope == MemoryScopeEnum.Tenant) return false;
                if (String.IsNullOrWhiteSpace(args.Key)) return true;
                Memory? replaced = await EmployeeMemoryService.FindByKeyAsync(database, actor.Employee, scope, args.Key, token).ConfigureAwait(false);
                return replaced == null || replaced.WrittenByUserId == null;
            }

            if (String.IsNullOrEmpty(args.MemoryId)) return false;
            Memory? memory = await database.Memories.ReadAsync(args.MemoryId, token).ConfigureAwait(false);
            return memory != null && memory.MemoryScope != MemoryScopeEnum.Tenant && memory.TenantId == actor.TenantId && memory.EmployeeId == actor.Employee.Id && memory.WrittenByUserId == null;
        }
    }
}
