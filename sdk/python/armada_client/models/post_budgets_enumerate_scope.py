from ..enums import OpenStrEnum


class PostBudgetsEnumerateScope(OpenStrEnum):
    EMPLOYEE = "Employee"
    LINEAGE = "Lineage"
    SUBTREE = "Subtree"
    TENANT = "Tenant"
