from ..enums import OpenStrEnum


class ReleaseApprovalKindEnum(OpenStrEnum):
    VERSION = "Version"
    WITHDRAWAL = "Withdrawal"
    LOSTPUSH = "LostPush"
