from ..enums import OpenStrEnum


class PostEnvironmentsEnumerateKind(OpenStrEnum):
    CUSTOM = "Custom"
    CUSTOMERHOSTED = "CustomerHosted"
    DEVELOPMENT = "Development"
    PRODUCTION = "Production"
    STAGING = "Staging"
    TEST = "Test"
