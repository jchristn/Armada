from ..enums import OpenStrEnum


class VoyageBlockerActionEnum(OpenStrEnum):
    CHOOSE_CAPTAIN = "ChooseCaptain"
    EDIT_VESSEL = "EditVessel"
    EXTEND_BUDGET = "ExtendBudget"
    RELEASE_HOLD = "ReleaseHold"
    RESTART_STAGE = "RestartStage"
    RETRY_LANDING = "RetryLanding"
