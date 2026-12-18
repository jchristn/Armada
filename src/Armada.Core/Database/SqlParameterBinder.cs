namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using Armada.Core.Database.BlackBox;

    /// <summary>
    /// Binds the parameters of a built query, dates in the form of the provider.
    /// </summary>
    internal static class SqlParameterBinder
    {
        internal static void Bind(BlackBoxSqlDialect sql, DbCommand command, List<QueryParameter> parameters)
        {
            foreach (QueryParameter parameter in parameters)
            {
                if (parameter.Value is DateTime date) sql.AddDate(command, parameter.Name, date);
                else sql.Add(command, parameter.Name, parameter.Value);
            }
        }
    }
}
