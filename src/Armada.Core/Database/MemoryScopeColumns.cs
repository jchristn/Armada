namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The columns migration 230 added to memories (AG-5.1), bound and read the same way on both providers.
    /// </summary>
    internal static class MemoryScopeColumns
    {
        internal const string Columns = ", memory_scope, employee_id, pinned, from_untrusted, written_by_employee_id, written_by_user_id, lineage_id, requested_by_user_id";

        internal const string Values = ", @memory_scope, @employee_id, @pinned, @from_untrusted, @written_by_employee_id, @written_by_user_id, @lineage_id, @requested_by_user_id";

        internal const string Assignments = ", memory_scope = @memory_scope, employee_id = @employee_id, pinned = @pinned, from_untrusted = @from_untrusted, written_by_employee_id = @written_by_employee_id, written_by_user_id = @written_by_user_id, lineage_id = @lineage_id, requested_by_user_id = @requested_by_user_id";

        internal static void AddParameters(DbCommand command, Memory memory)
        {
            Add(command, "@memory_scope", memory.MemoryScope.ToString());
            Add(command, "@employee_id", memory.EmployeeId);
            Add(command, "@pinned", memory.Pinned ? 1 : 0);
            Add(command, "@from_untrusted", memory.FromUntrusted ? 1 : 0);
            Add(command, "@written_by_employee_id", memory.WrittenByEmployeeId);
            Add(command, "@written_by_user_id", memory.WrittenByUserId);
            Add(command, "@lineage_id", memory.LineageId);
            Add(command, "@requested_by_user_id", memory.RequestedByUserId);
        }

        internal static void Read(DbDataReader reader, Memory memory)
        {
            object scope = reader["memory_scope"];
            memory.MemoryScope = scope != DBNull.Value && Enum.TryParse(Convert.ToString(scope, CultureInfo.InvariantCulture), true, out MemoryScopeEnum parsed) ? parsed : MemoryScopeEnum.Tenant;
            memory.EmployeeId = Text(reader["employee_id"]);
            memory.Pinned = Flag(reader["pinned"]);
            memory.FromUntrusted = Flag(reader["from_untrusted"]);
            memory.WrittenByEmployeeId = Text(reader["written_by_employee_id"]);
            memory.WrittenByUserId = Text(reader["written_by_user_id"]);
            memory.LineageId = Text(reader["lineage_id"]);
            memory.RequestedByUserId = Text(reader["requested_by_user_id"]);
        }

        private static void Add(DbCommand command, string name, object? value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        private static string? Text(object value)
        {
            return value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static bool Flag(object value)
        {
            return value != null && value != DBNull.Value && Convert.ToInt64(value, CultureInfo.InvariantCulture) != 0;
        }
    }
}
