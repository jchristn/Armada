from ..enums import OpenStrEnum


class EmployeeRevisionStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    DRAFT = "Draft"
    ROLLED_BACK = "RolledBack"
    SUPERSEDED = "Superseded"
    TRIAL = "Trial"
