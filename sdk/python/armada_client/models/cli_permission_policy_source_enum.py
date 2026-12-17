from ..enums import OpenStrEnum


class CliPermissionPolicySourceEnum(OpenStrEnum):
    ASK_THREAD = "AskThread"
    CAPTAIN = "Captain"
    CAPTAIN_AUTO_APPROVE = "CaptainAutoApprove"
    RUN_APPROVAL = "RunApproval"
    SERVER_DEFAULT = "ServerDefault"
    VESSEL_AUTO_APPROVE = "VesselAutoApprove"
