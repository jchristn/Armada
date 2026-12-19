from ..enums import OpenStrEnum


class BudgetScopeEnum(OpenStrEnum):
    EMPLOYEE = "Employee"
    LINEAGE = "Lineage"
    SUBTREE = "Subtree"
    TENANT = "Tenant"
