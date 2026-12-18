from ..enums import OpenStrEnum


class GuardEnum(OpenStrEnum):
    DELEGATION_DEPTH = "DelegationDepth"
    LINEAGE_AGE = "LineageAge"
    LINEAGE_WORK = "LineageWork"
    ROOTS_OPENED = "RootsOpened"
    RUNS_PER_DAY = "RunsPerDay"
