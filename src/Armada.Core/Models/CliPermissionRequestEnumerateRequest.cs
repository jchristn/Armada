namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Enumeration query for CLI permission requests (POST /api/v1/cli-permissions/requests/enumerate, MCP enumerate
    /// with entityType cli_permission_requests): paging plus Status (Pending, Allowed, Denied, Expired, or Cancelled),
    /// MissionId, CaptainId, VesselId, and ConversationId.
    /// </summary>
    public class CliPermissionRequestEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Conversation filter (ath_ prefix).
        /// </summary>
        public string? ConversationId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CliPermissionRequestEnumerateRequest()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The request filters and paging as a <see cref="CliPermissionRequestQuery"/>.
        /// </summary>
        /// <returns>The filters and paging.</returns>
        /// <exception cref="ArgumentException">Status is not a CliPermissionRequestStatusEnum name.</exception>
        public CliPermissionRequestQuery ToFilter()
        {
            CliPermissionRequestQuery filter = new CliPermissionRequestQuery
            {
                MissionId = Blank(MissionId),
                CaptainId = Blank(CaptainId),
                VesselId = Blank(VesselId),
                ConversationId = Blank(ConversationId)
            };

            filter.CopyPagingFrom(this);
            string? status = Blank(Status);
            if (status != null)
            {
                if (Int32.TryParse(status, out int _) || !Enum.TryParse<CliPermissionRequestStatusEnum>(status, true, out CliPermissionRequestStatusEnum parsed))
                    throw new ArgumentException("Invalid status: " + status);
                filter.Status = parsed;
            }

            return filter;
        }

        #endregion

        #region Private-Methods

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
