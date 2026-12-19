from ..enums import OpenStrEnum


class GuardLimitScopeEnum(OpenStrEnum):
    LINEAGE = "Lineage"
    SERVER = "Server"
    SUBTREE = "Subtree"
    TENANT = "Tenant"
