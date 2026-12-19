from ..enums import OpenStrEnum


class LineageOutcomeEnum(OpenStrEnum):
    FAILED = "Failed"
    FINISHED = "Finished"
    LANDED = "Landed"
    STOPPED = "Stopped"
    TALKED = "Talked"
