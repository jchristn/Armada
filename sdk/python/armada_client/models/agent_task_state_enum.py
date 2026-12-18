from ..enums import OpenStrEnum


class AgentTaskStateEnum(OpenStrEnum):
    AUTH_REQUIRED = "AuthRequired"
    CANCELED = "Canceled"
    COMPLETED = "Completed"
    FAILED = "Failed"
    INPUT_REQUIRED = "InputRequired"
    REJECTED = "Rejected"
    SUBMITTED = "Submitted"
    WORKING = "Working"
