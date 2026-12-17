from ..enums import OpenStrEnum


class VesselImportCandidateStatusEnum(OpenStrEnum):
    ACCESS_DENIED = "AccessDenied"
    ALREADY_ONBOARDED = "AlreadyOnboarded"
    ARMADA_MANAGED = "ArmadaManaged"
    NEW = "New"
    NOT_FOUND = "NotFound"
    NOT_GIT = "NotGit"
    WORKTREE = "Worktree"
