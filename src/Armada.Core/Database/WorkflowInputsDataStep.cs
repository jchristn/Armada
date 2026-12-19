namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 279 (AG-8.6): the inputs of every workflow profile, written as objects. 1.x stored each as a
    /// string: <c>env:NAME</c>, <c>file:path</c>, <c>dir:path</c>, <c>json:{...}</c>, or a bare name that meant a variable. A list
    /// that cannot be read is left as it is and reported. A second run changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class WorkflowInputsDataStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name => "write workflow profile inputs as objects";

        /// <inheritdoc />
        public int Revision => 1;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<KeyValuePair<string, string>> rows = await context.QueryAsync("SELECT id, " + WorkflowInputsSchema.Column + " FROM " + WorkflowInputsSchema.Table + " WHERE " + WorkflowInputsSchema.Column + " IS NOT NULL",
                reader => new KeyValuePair<string, string>(reader.GetString(0), reader.GetString(1)), token).ConfigureAwait(false);
            foreach (KeyValuePair<string, string> row in rows)
            {
                string? converted = Convert(row.Value);
                if (converted == null || converted == row.Value) continue;
                await context.ExecuteAsync("UPDATE " + WorkflowInputsSchema.Table + " SET " + WorkflowInputsSchema.Column + " = @inputs WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@inputs", converted);
                    SchemaStepContext.Add(command, "@id", row.Key);
                }, token).ConfigureAwait(false);
            }
        }

        #endregion

        #region Internal-Methods

        // The list as objects, or null when it is no list of strings (it was converted before, or cannot be read).
        internal static string? Convert(string stored)
        {
            List<string>? entries;
            try
            {
                entries = String.IsNullOrWhiteSpace(stored) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(stored, _Json);
            }
            catch (JsonException)
            {
                return null;
            }

            List<WorkflowInputReference> inputs = new List<WorkflowInputReference>();
            foreach (string entry in entries ?? new List<string>())
            {
                if (!String.IsNullOrWhiteSpace(entry)) inputs.Add(Parse(entry.Trim()));
            }

            return JsonSerializer.Serialize(inputs, _Json);
        }

        #endregion

        #region Private-Methods

        private static WorkflowInputReference Parse(string text)
        {
            if (text.StartsWith("json:", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    WorkflowInputReference? reference = JsonSerializer.Deserialize<WorkflowInputReference>(text.Substring(5), _Json);
                    if (reference != null && !String.IsNullOrWhiteSpace(reference.Key)) return reference;
                }
                catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
                {
                    // 1.x read it as the name of a variable, so it stays one.
                }
            }

            int separator = text.IndexOf(':');
            string key = separator > 0 ? text.Substring(separator + 1).Trim() : "";
            if (key.Length > 0)
            {
                switch (text.Substring(0, separator).Trim().ToLowerInvariant())
                {
                    case "env":
                    case "environment":
                    case "environmentvariable": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.EnvironmentVariable, Key = key };
                    case "file":
                    case "filepath": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.FilePath, Key = key };
                    case "dir":
                    case "directory":
                    case "directorypath": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.DirectoryPath, Key = key };
                }
            }

            return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.EnvironmentVariable, Key = text };
        }

        #endregion
    }
}
