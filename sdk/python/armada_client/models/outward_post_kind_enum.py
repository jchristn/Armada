from ..enums import OpenStrEnum


class OutwardPostKindEnum(OpenStrEnum):
    DISCUSSION_REPLY = "DiscussionReply"
    ISSUE_COMMENT = "IssueComment"
    PULL_REQUEST_COMMENT = "PullRequestComment"
    RELEASE_NOTES = "ReleaseNotes"
