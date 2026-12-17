from ..enums import OpenStrEnum


class EmployeeRevisionOriginEnum(OpenStrEnum):
    MANIFEST = "Manifest"
    PERSON = "Person"
    PERSON_DIRECTED = "PersonDirected"
    SELF_INITIATED = "SelfInitiated"
    UPGRADE = "Upgrade"
