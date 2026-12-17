from ..enums import OpenStrEnum


class EnvironmentKindEnum(OpenStrEnum):
    CUSTOM = "Custom"
    CUSTOMER_HOSTED = "CustomerHosted"
    DEVELOPMENT = "Development"
    PRODUCTION = "Production"
    STAGING = "Staging"
    TEST = "Test"
