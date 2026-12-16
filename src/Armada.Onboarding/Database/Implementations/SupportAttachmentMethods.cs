namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Support attachments on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SupportAttachmentMethods : ISupportAttachmentMethods
    {
        private const string _Table = "support_attachments";
        private const string _Columns = "id, case_id, file_name, content_type, size_bytes, uploaded_by, data, created_utc";
        private const string _InsertSql = "INSERT INTO support_attachments (id, case_id, file_name, content_type, size_bytes, uploaded_by, data, created_utc) VALUES (@id, @case_id, @file_name, @content_type, @size_bytes, @uploaded_by, @data, @created_utc)";
        private const string _UpdateSql = "UPDATE support_attachments SET case_id = @case_id, file_name = @file_name, content_type = @content_type, size_bytes = @size_bytes, uploaded_by = @uploaded_by, data = @data, created_utc = @created_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SupportAttachmentMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<SupportAttachment> CreateAsync(SupportAttachment attachment, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            await _Runner.ExecuteAsync(_InsertSql, Params(attachment), token).ConfigureAwait(false);
            return attachment;
        }

        /// <inheritdoc />
        public Task<SupportAttachment?> ReadAsync(string caseId, string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE case_id = @case AND id = @id", new Dictionary<string, object?> { { "case", caseId }, { "id", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<List<SupportAttachment>> ListByCaseAsync(string caseId, CancellationToken token = default)
        {
            string sql = "SELECT id, case_id, file_name, content_type, size_bytes, uploaded_by, created_utc FROM " + _Table + " WHERE case_id = @case ORDER BY created_utc";
            return _Runner.QueryAsync(sql, new Dictionary<string, object?> { { "case", caseId } }, r => new SupportAttachment
            {
                Id = Row.Text(r, "id"),
                CaseId = Row.Text(r, "case_id"),
                FileName = Row.Text(r, "file_name"),
                ContentType = Row.Text(r, "content_type"),
                SizeBytes = Row.Long(r, "size_bytes"),
                UploadedBy = Row.TextOrNull(r, "uploaded_by"),
                CreatedUtc = Row.Time(r, "created_utc")
            }, token);
        }

        private static SupportAttachment Map(DbDataReader r)
        {
            return new SupportAttachment
            {
                Id = Row.Text(r, "id"),
                CaseId = Row.Text(r, "case_id"),
                FileName = Row.Text(r, "file_name"),
                ContentType = Row.Text(r, "content_type"),
                SizeBytes = Row.Long(r, "size_bytes"),
                UploadedBy = Row.TextOrNull(r, "uploaded_by"),
                Data = Row.Bytes(r, "data"),
                CreatedUtc = Row.Time(r, "created_utc")
            };
        }

        private static Dictionary<string, object?> Params(SupportAttachment x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "case_id", x.CaseId },
                { "file_name", x.FileName },
                { "content_type", x.ContentType },
                { "size_bytes", x.SizeBytes },
                { "uploaded_by", x.UploadedBy },
                { "data", x.Data },
                { "created_utc", x.CreatedUtc }
            };
        }
    }
}
