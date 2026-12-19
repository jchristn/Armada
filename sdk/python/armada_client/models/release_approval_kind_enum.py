from ..enums import OpenStrEnum


class ReleaseApprovalKindEnum(OpenStrEnum):
    LOST_PUSH = "LostPush"
    VERSION = "Version"
    WITHDRAWAL = "Withdrawal"
