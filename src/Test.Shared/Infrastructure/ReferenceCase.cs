namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A REST write and the fields of its body that name other records.
    /// </summary>
    public sealed class ReferenceCase
    {
        #region Public-Members

        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; }

        /// <summary>
        /// Route template without the version prefix.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Body that the route accepts. $n is unique text, $name the caller's own record of that name.
        /// </summary>
        public string Body { get; }

        /// <summary>
        /// Name of the seeded record by the path of its field. A number in a path is a place in a list.
        /// </summary>
        public Dictionary<string, string> Fields { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operation">Method and path.</param>
        /// <param name="body">Body.</param>
        /// <param name="fields">"Path=record" for every field, separated by spaces.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReferenceCase(string operation, string body, string fields)
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(fields);
            string[] parts = operation.Split(' ', 2);
            Method = parts[0];
            Path = parts[1];
            Body = body ?? throw new ArgumentNullException(nameof(body));
            foreach (string field in fields.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = field.Split('=', 2);
                Fields[pair[0]] = pair[1];
            }
        }

        #endregion
    }
}
