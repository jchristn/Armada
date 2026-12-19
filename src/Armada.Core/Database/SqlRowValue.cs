namespace Armada.Core.Database
{
    /// <summary>
    /// One column of a <see cref="SqlRow"/>.
    /// </summary>
    internal sealed class SqlRowValue
    {
        internal SqlRowValue(string column, object? value, bool isDate)
        {
            Column = column;
            Value = value;
            IsDate = isDate;
        }

        internal string Column { get; }

        internal object? Value { get; }

        internal bool IsDate { get; }
    }
}
