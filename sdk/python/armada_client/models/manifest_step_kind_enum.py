from ..enums import OpenStrEnum


class ManifestStepKindEnum(OpenStrEnum):
    CHANGE = "Change"
    CHANGE_TEMPLATE = "ChangeTemplate"
    CONNECT_TEAMS = "ConnectTeams"
    CREATE = "Create"
    CREATE_TEMPLATE = "CreateTemplate"
    GRANT_AUTHORITY = "GrantAuthority"
    MOVE = "Move"
    RETIRE = "Retire"
    SET_CARD = "SetCard"
    SET_SKILLS = "SetSkills"
