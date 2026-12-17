from ..enums import OpenStrEnum


class MissionBranchStrategyEnum(OpenStrEnum):
    CONTINUE_PARENT = "ContinueParent"
    FORK_FROM_PARENT = "ForkFromParent"
    NEW = "New"
