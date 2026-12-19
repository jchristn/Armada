from ..enums import OpenStrEnum


class AuthorityKindEnum(OpenStrEnum):
    ACT_FOR_TEAM = "ActForTeam"
    CHOOSE_CAPTAIN = "ChooseCaptain"
    CHOOSE_PIPELINE = "ChoosePipeline"
    CONSULT_OUTSIDE = "ConsultOutside"
    CREATE_VESSEL = "CreateVessel"
    DISPATCH = "Dispatch"
    HIRE = "Hire"
    LAND = "Land"
    OPEN_PULL_REQUEST = "OpenPullRequest"
    POST_OUTWARD = "PostOutward"
    PUBLISH = "Publish"
    READ_ACROSS = "ReadAcross"
    RETIRE = "Retire"
    RETUNE = "Retune"
    SET_STANDING_ORDERS = "SetStandingOrders"
    USE_CHAT = "UseChat"
    USE_TOOL_SERVER = "UseToolServer"
