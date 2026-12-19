from ..enums import OpenStrEnum


class MissionStatusEnum(OpenStrEnum):
    ASSIGNED = "Assigned"
    AWAITING_AMENDMENT = "AwaitingAmendment"
    AWAITING_ANSWER = "AwaitingAnswer"
    BLOCKED = "Blocked"
    CANCELLED = "Cancelled"
    COMPLETE = "Complete"
    FAILED = "Failed"
    IN_PROGRESS = "InProgress"
    LANDING_FAILED = "LandingFailed"
    PENDING = "Pending"
    PULL_REQUEST_OPEN = "PullRequestOpen"
    REVIEW = "Review"
    TESTING = "Testing"
    VERIFYING = "Verifying"
    WAITING_FOR_APPROVAL = "WaitingForApproval"
    WORK_PRODUCED = "WorkProduced"
