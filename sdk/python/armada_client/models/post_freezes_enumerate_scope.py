from ..enums import OpenStrEnum


class PostFreezesEnumerateScope(OpenStrEnum):
    EMPLOYEE = "Employee"
    LINEAGE = "Lineage"
    SERVER = "Server"
    SUBTREE = "Subtree"
    TENANT = "Tenant"
