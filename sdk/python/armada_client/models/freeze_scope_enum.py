from ..enums import OpenStrEnum


class FreezeScopeEnum(OpenStrEnum):
    EMPLOYEE = "Employee"
    LINEAGE = "Lineage"
    SERVER = "Server"
    SUBTREE = "Subtree"
    TENANT = "Tenant"
